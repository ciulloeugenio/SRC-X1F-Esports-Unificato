// SRC-X1F ESPORTS 3.0.2 — Leonardo only. Nonblocking sensor acquisition.
#include <Arduino.h>
#include <Wire.h>
#include <EEPROM.h>
#include <avr/eeprom.h>
#include <avr/wdt.h>
#include "pinout.h"
#include "HID_Config.h"
#include "HX711_Driver.h"
#include "PedalLogic.h"
#include "Protocol.h"
#include "ConfigStorage.h"

HID3AxisJoystick joystick;
HX711_Driver hx711;
PedalLogic pedalGas, pedalBrake, pedalClutch;
GamepadReport_t currentReport;
TelemetryReport_t telemetry;
Config_t config;
PedalCalibration inaCal, hxCal;
uint8_t brakeSource=X1F_GRAY?1:0;
uint32_t motorUntil=0;bool motorActive=false;
void motorOff(){
#if X1F_GRAY
 analogWrite(X1F_MOTOR_PIN,0);digitalWrite(X1F_MOTOR_PIN,LOW);
#endif
 motorActive=false;
}
bool hxDiscard=true;
int32_t rawGas=0,rawBrake=0,rawClutch=0;
uint16_t outGas=0,outBrake=0,outClutch=0;
bool gasHealthy=false,clutchHealthy=false,brakeHealthy=false;
uint32_t gasAt=0,clutchAt=0,brakeAt=0,lastHIDMicros=0,lastTelemetryTime=0;
bool guiConnected=false;
uint32_t lastGuiHeartbeat=0;
const uint32_t GUI_WATCHDOG_MS=1000;
uint8_t rxState=0,rxCmd=0,rxLen=0,rxBuffer[64],rxIdx=0,rxChecksum=0;
uint32_t lastRxByte=0;
struct PendingPacket {uint8_t cmd,len,data[46];};
PendingPacket txQueue[4];
uint8_t txHead=0,txCount=0;
bool eepromSaving=false,resetAfterSave=false;
uint16_t eepromIndex=0;

bool writePacket(uint8_t cmd, const uint8_t* payload, uint8_t len) {
  // ANTI-DEADLOCK:
  // 1. Verifica che la GUI abbia DTR attivo (su ATmega32U4 NON usare mai 'if(Serial)' che fa delay(10)!)
  if (!Serial.dtr()) {
    guiConnected = false;
    return false;
  }

  // 2. Dimensione totale pacchetto: 4 header + len payload + 1 checksum
  uint8_t totalLen = 5 + len;
  if (totalLen > 64) return false;

  if (Serial.availableForWrite() < totalLen) return false;

  // 4. Assemblaggio atomico ed emissione singola
  uint8_t packet[64];
  packet[0] = 0xAA;
  packet[1] = 0x55;
  packet[2] = cmd;
  packet[3] = len;
  uint8_t checksum = cmd ^ len;
  for (uint8_t i = 0; i < len; i++) {
    packet[4 + i] = payload[i];
    checksum ^= payload[i];
  }
  packet[4 + len] = checksum;

  // Keep the endpoint-space check and the write in the same USB interrupt epoch.
  uint8_t oldSreg = SREG; cli();
  bool sent = Serial.dtr() && Serial.availableForWrite() >= totalLen && Serial.write(packet, totalLen) == totalLen;
  SREG = oldSreg;
  return sent;
}
void sendPacket(uint8_t cmd, const uint8_t* payload, uint8_t len) {
  if (cmd == CMD_TELEMETRY) {
    if (txCount == 0) writePacket(cmd, payload, len);
    return;
  }
  if (len > 46 || txCount >= 4) return;
  PendingPacket &packet = txQueue[(txHead + txCount) % 4];
  packet.cmd = cmd; packet.len = len;
  memcpy(packet.data, payload, len);
  txCount++;
}
void serviceTx() {
  if (!Serial.dtr()) { txCount = 0; return; }
  if (!txCount) return;
  PendingPacket &packet = txQueue[txHead];
  if (Serial.availableForWrite() < packet.len + 5) return;
  if (!writePacket(packet.cmd, packet.data, packet.len)) return;
  txHead = (txHead + 1) % 4; txCount--;
}
void sendPedalConfig(uint8_t idx) {
  uint8_t buf[1 + sizeof(PedalCalibration)]; // 1 + 45 = 46 byte (pacchetto totale 51 byte < 64)
  buf[0] = idx;
  if (idx == 0) {
    memcpy(buf + 1, &pedalGas.calib, sizeof(PedalCalibration));
  } else if (idx == 1) {
    memcpy(buf + 1, &pedalBrake.calib, sizeof(PedalCalibration));
  } else if (idx == 2) {
    memcpy(buf + 1, &pedalClutch.calib, sizeof(PedalCalibration));
  } else {
    return;
  }
  sendPacket(CMD_GET_CONFIG, buf, sizeof(buf));
}

PedalCalibration defaults(uint8_t index,bool hx=false) {
  PedalCalibration p={};
  p.rawMin=0;p.rawMax=hx?4500000L:(X1F_GRAY?1023L:26666L); // ADS1115 +/-6.144 V: ~26666 counts at 5 V.
  p.deadzoneMin=655;p.deadzoneMax=655;p.mode=CURVE_LINEAR;p.gamma=1;
  p.emaEnabled=0;p.emaAlpha=1; // Fastest response; user may enable EMA in GUI.
  p.invert=index==0?1:0;
  for(uint8_t i=0;i<11;i++)p.lut[i]=(uint32_t)i*32767/10;
  return p;
}
void snapshot() {
  config.magic=EEPROM_MAGIC;config.gas=pedalGas.calib;config.clutch=pedalClutch.calib;
  if(brakeSource==0)inaCal=pedalBrake.calib;else hxCal=pedalBrake.calib;
  config.brake=inaCal;config.brakeHx=hxCal;config.brakeSource=brakeSource;
  config.crc=configCrc(config);
}
void saveConfig() {snapshot();eepromIndex=0;eepromSaving=true;}
void loadConfig(bool force=false) {
  EEPROM.get(0,config);
  if(force || config.magic!=EEPROM_MAGIC || config.crc!=configCrc(config) || config.brakeSource>1 ||
    !validCalibration(config.gas,0)||!validCalibration(config.brake,1)||!validCalibration(config.brakeHx,1)||!validCalibration(config.clutch,2)) {
    config.gas=defaults(0);config.brake=defaults(1);config.brakeHx=defaults(1,true);
    config.clutch=defaults(2);config.brakeSource=X1F_GRAY?1:0;
  }
  if(X1F_GRAY)config.brakeSource=1;
  brakeSource=config.brakeSource;inaCal=config.brake;hxCal=config.brakeHx;
  hxDiscard=true;
  pedalGas.calib=config.gas;pedalClutch.calib=config.clutch;
  pedalBrake.calib=brakeSource?hxCal:inaCal;
  pedalGas.rebuildCurve();pedalClutch.rebuildCurve();pedalBrake.rebuildCurve();
  gasHealthy=clutchHealthy=brakeHealthy=false;
}
void serviceEeprom() {
  if (!eepromSaving || !eeprom_is_ready()) return;
  if (eepromIndex >= sizeof(Config_t)) {
    eepromSaving = false;
    uint8_t ok = 1;
    sendPacket(resetAfterSave ? CMD_RESET_DEFAULTS : CMD_SAVE_CONFIG, &ok, 1);
    resetAfterSave = false;
    return;
  }
  uint16_t address = eepromIndex++;
  uint8_t value = ((uint8_t*)&config)[address];
  if (eeprom_read_byte((uint8_t*)address) == value) return;
  EEAR = address; EEDR = value;
  uint8_t oldSreg = SREG; cli();
  EECR |= _BV(EEMPE); EECR |= _BV(EEPE);
  SREG = oldSreg;
}

// Checked I2C transfers: an ACK/read failure invalidates samples and schedules recovery.
bool adcActive=false;
uint8_t adcChannel=0,adcSlot=0;
uint32_t adcStarted=0,adcRetry=0;
bool writeReg(uint8_t reg,uint16_t value) {
  Wire.clearWireTimeoutFlag();
  Wire.beginTransmission(ADS_ADDRESS);Wire.write(reg);Wire.write(value>>8);Wire.write(value&255);
  return Wire.endTransmission()==0 && !Wire.getWireTimeoutFlag();
}
bool readReg(uint8_t reg,uint16_t &value) {
  Wire.clearWireTimeoutFlag();Wire.beginTransmission(ADS_ADDRESS);Wire.write(reg);
  if(Wire.endTransmission(false)!=0)return false;
  if(Wire.requestFrom((uint8_t)ADS_ADDRESS,(uint8_t)2)!=(uint8_t)2 || Wire.getWireTimeoutFlag())return false;
  // Stream reads must be sequenced; C++ does not order the operands of '|'.
  uint8_t high=Wire.read();uint8_t low=Wire.read();
  value=((uint16_t)high<<8)|low;return true;
}
void adcFault() {
  adcActive=false;adcRetry=millis()+500;
  gasHealthy=clutchHealthy=false;if(brakeSource==0)brakeHealthy=false;
}
bool startConversion() {
  // Single shot, single-ended, PGA +/-6.144V (no clipping of 5V sensors), 860 SPS.
  uint16_t cfg=0x8000|((uint16_t)(4+adcChannel)<<12)|0x0100|0x00E0|0x0003;
  if(!writeReg(1,cfg)){adcFault();return false;}
  adcStarted=micros();adcActive=true;return true;
}
void serviceAdc() {
#if X1F_GRAY
  uint32_t grayNow=millis();
  rawGas=analogRead(A0);rawClutch=analogRead(A1);
  if(!gasHealthy)pedalGas.resetFilter(rawGas);
  if(!clutchHealthy)pedalClutch.resetFilter(rawClutch);
  outGas=pedalGas.process(rawGas);outClutch=pedalClutch.process(rawClutch);
  gasHealthy=clutchHealthy=true;gasAt=clutchAt=grayNow;return;
#endif
  if(!adcActive) {
    if((int32_t)(millis()-adcRetry)<0)return;
    adcSlot=0;adcChannel=ADS_GAS;startConversion();return;
  }
  if((uint32_t)(micros()-adcStarted)<1250)return;
  uint16_t status;
  if(!readReg(1,status)){adcFault();return;}
  if(!(status&0x8000)) {if((uint32_t)(micros()-adcStarted)>4000)adcFault();return;}
  uint16_t bits;
  if(!readReg(0,bits)){adcFault();return;}
  int32_t raw=(int16_t)bits;if(raw<0)raw=0;
  uint32_t now=millis();
  if(adcChannel==ADS_GAS) {
    if(!gasHealthy)pedalGas.resetFilter(raw);
    rawGas=raw;outGas=pedalGas.process(raw);gasHealthy=true;gasAt=now;
  } else if(adcChannel==ADS_CLUTCH) {
    if(!clutchHealthy)pedalClutch.resetFilter(raw);
    rawClutch=raw;outClutch=pedalClutch.process(raw);clutchHealthy=true;clutchAt=now;
  } else if(brakeSource==0) {
    if(!brakeHealthy)pedalBrake.resetFilter(raw);
    rawBrake=raw;outBrake=pedalBrake.process(raw);brakeHealthy=true;brakeAt=now;
  }
  // INA: brake gets half the converter bandwidth. HX: alternate gas/clutch only.
  if(brakeSource) {adcSlot=(adcSlot+1)%2;adcChannel=adcSlot?ADS_CLUTCH:ADS_GAS;}
  else {const uint8_t channels[]={ADS_GAS,ADS_BRAKE,ADS_CLUTCH,ADS_BRAKE};adcSlot=(adcSlot+1)%4;adcChannel=channels[adcSlot];}
  startConversion();
}
void sourceResponse() {sendPacket(0x0C,&brakeSource,1);}
void executeCommand(uint8_t cmd,uint8_t* payload,uint8_t len) {
  bool lengthOk=(cmd==CMD_GET_CONFIG && len<=1)||(cmd==CMD_SET_CALIBRATION && len==46)||
    (cmd==0x0E && len==0)||(cmd==0x0D && len==0)||(cmd==0x0C && len<=1)||(X1F_GRAY && cmd==CMD_HAPTIC_TRIGGER && len==3)||((cmd==CMD_SAVE_CONFIG||cmd==CMD_RESET_DEFAULTS||cmd==CMD_PING||cmd==CMD_START_TELEMETRY||cmd==CMD_STOP_TELEMETRY||cmd==CMD_DEVICE_INFO)&&len==0);
  if(!lengthOk)return;
  lastGuiHeartbeat=millis();uint8_t ok=1,no=0;
  if(eepromSaving && (cmd==CMD_SET_CALIBRATION||cmd==CMD_SAVE_CONFIG||cmd==CMD_RESET_DEFAULTS||(cmd==0x0C&&len))) {if(cmd==0x0C)sourceResponse();else sendPacket(cmd,&no,1);return;}
  if(cmd==CMD_GET_CONFIG) {if(len)sendPedalConfig(payload[0]);else{sendPedalConfig(0);sendPedalConfig(1);sendPedalConfig(2);}}
  else if(cmd==CMD_SET_CALIBRATION) {
    uint8_t i=payload[0];PedalCalibration pc;memcpy(&pc,payload+1,sizeof(pc));
    if((X1F_GRAY && i!=1 && (pc.rawMin>1023 || pc.rawMax>1023)) || !validCalibration(pc,i) || (i==1 && brakeSource==0 && (pc.rawMin<0||pc.rawMax<0||pc.rawMin>32767||pc.rawMax>32767))) {sendPacket(cmd,&no,1);return;}
    PedalLogic* p=i==0?&pedalGas:i==1?&pedalBrake:&pedalClutch;
    p->calib=pc;p->rebuildCurve();p->resetFilter(i==0?rawGas:i==1?rawBrake:rawClutch);sendPacket(cmd,&ok,1);
  } else if(cmd==CMD_SAVE_CONFIG)saveConfig();
  else if(cmd==CMD_RESET_DEFAULTS){loadConfig(true);resetAfterSave=true;saveConfig();sourceResponse();}
  else if(cmd==0x0C) {
    if(!X1F_GRAY && len && payload[0]<=1 && payload[0]!=brakeSource) {
      if(brakeSource)hxCal=pedalBrake.calib;else inaCal=pedalBrake.calib;
      brakeSource=payload[0];pedalBrake.calib=brakeSource?hxCal:inaCal;pedalBrake.rebuildCurve();
      brakeHealthy=false;hxDiscard=true;rawBrake=0;saveConfig();
    }
    sourceResponse();
    if(len){sendPedalConfig(0);sendPedalConfig(1);sendPedalConfig(2);}
  } else if(cmd==CMD_HAPTIC_TRIGGER && X1F_GRAY) {
    uint16_t duration=payload[1]|((uint16_t)payload[2]<<8);
    if(duration>2000){sendPacket(cmd,&no,1);return;}
#if X1F_GRAY
    if(!payload[0]||!duration)motorOff();
    else {analogWrite(X1F_MOTOR_PIN,payload[0]);motorUntil=millis()+duration;motorActive=true;}
#endif
    sendPacket(cmd,&ok,1);
  } else if(cmd==CMD_PING){uint8_t id[]={0xAA,0x58};sendPacket(cmd,id,2);}
  else if(cmd==CMD_START_TELEMETRY){guiConnected=true;sendPacket(cmd,&ok,1);}
  else if(cmd==CMD_STOP_TELEMETRY)guiConnected=false;
  else if(cmd==0x0E){
#if X1F_FAMILY == 1
    const char identity[]="SRC_BOARD:V1-1.0,HID,D10,0";
#elif X1F_FAMILY == 2
    const char identity[]="SRC_BOARD:V2-1.0,HID,D0,0";
#else
    const char identity[]="SRC_BOARD:V3-1.0,HID,D0,0";
#endif
    sendPacket(cmd,(const uint8_t*)identity,sizeof(identity)-1);
  }
  else if(cmd==0x0D){uint8_t board[]={4,X1F_GRAY?1:2,X1F_GRAY?X1F_MOTOR_PIN:0};sendPacket(cmd,board,3);}
  else if(cmd==CMD_DEVICE_INFO){uint8_t info[]={FIRMWARE_VERSION_MAJOR,FIRMWARE_VERSION_MINOR,FIRMWARE_VERSION_PATCH,0,0,0,0,0};sendPacket(cmd,info,8);}
}
void processSerial() {
  if (txCount != 0) return;
  if (rxState && (uint32_t)(millis() - lastRxByte) > 100) rxState = 0;
  // Elabora massimo 32 byte per ciclo per non togliere tempo a HID
  uint8_t count = 0;
  while (Serial.available() > 0 && count < 32 && txCount == 0) {
    uint8_t b = Serial.read();
    lastRxByte = millis();
    count++;

    switch (rxState) {
      case 0:
        if (b == 0xAA) rxState = 1;
        break;
      case 1:
        if (b == 0x55) rxState = 2;
        else rxState = b == 0xAA ? 1 : 0;
        break;
      case 2:
        rxCmd = b;
        rxChecksum = b;
        rxState = 3;
        break;
      case 3:
        rxLen = b;
        rxChecksum ^= b;
        rxIdx = 0;
        if (rxLen == 0) rxState = 5;
        else if (rxLen > sizeof(rxBuffer)) rxState = 0; // Protezione buffer overflow
        else rxState = 4;
        break;
      case 4:
        rxBuffer[rxIdx++] = b;
        rxChecksum ^= b;
        if (rxIdx >= rxLen) rxState = 5;
        break;
      case 5:
        if (b == rxChecksum) {
          executeCommand(rxCmd, rxBuffer, rxLen);
        }
        rxState = 0;
        break;
    }
  }

  if (pedalGas.needsRebuild) pedalGas.rebuildCurve();
  if (pedalBrake.needsRebuild) pedalBrake.rebuildCurve();
  if (pedalClutch.needsRebuild) pedalClutch.rebuildCurve();
}

void setup() {
  wdt_disable();Serial.begin(115200);loadConfig();
  hx711.begin(PIN_HX711_DT,PIN_HX711_SCK);pinMode(PIN_HX711_DT,INPUT_PULLUP);
  #if X1F_GRAY
  digitalWrite(X1F_MOTOR_PIN,LOW);pinMode(X1F_MOTOR_PIN,OUTPUT);motorOff();
#else
  Wire.begin();Wire.setClock(400000);Wire.setWireTimeout(1000,true);
#endif
  wdt_enable(WDTO_1S);
}
void loop() {
  wdt_reset();
  if(motorActive && (!Serial.dtr() || (int32_t)(millis()-motorUntil)>=0))motorOff();
  serviceAdc();
  // Read HX only in HX mode. No wait-for-ready and no artificial interpolation latency.
  if(brakeSource && hx711.update()) {
    // The first ready register may date from before the source switch. Drain it.
    if(hxDiscard)hxDiscard=false;
    else {
      rawBrake=hx711.getLatestValue();if(!brakeHealthy)pedalBrake.resetFilter(rawBrake);
      outBrake=pedalBrake.process(rawBrake);brakeHealthy=true;brakeAt=millis();
    }
  }
  // Acquisition can advance millis(). Comparing its new timestamp to an older
  // loop-entry 'now' underflows and falsely neutralizes a perfectly fresh axis.
  uint32_t now=millis();
  if(gasHealthy && (uint32_t)(now-gasAt)>25)gasHealthy=false;
  if(clutchHealthy && (uint32_t)(now-clutchAt)>25)clutchHealthy=false;
  if(brakeHealthy && (uint32_t)(now-brakeAt)>(brakeSource?100UL:25UL))brakeHealthy=false;
  currentReport.rx=gasHealthy?outGas:0;
  currentReport.ry=brakeHealthy?outBrake:0;
  currentReport.rz=clutchHealthy?outClutch:0;
  uint32_t us=micros();
  if((uint32_t)(us-lastHIDMicros)>=1000){lastHIDMicros=us;joystick.send(currentReport);}
  if(!Serial.dtr()){guiConnected=false;rxState=0;txCount=0;}
  else if(guiConnected && (uint32_t)(now-lastGuiHeartbeat)>GUI_WATCHDOG_MS)guiConnected=false;
  if(guiConnected && (uint32_t)(now-lastTelemetryTime)>=20) {
    lastTelemetryTime=now;telemetry.rawGas=rawGas;telemetry.rawBrake=rawBrake;telemetry.rawClutch=rawClutch;
    telemetry.processedGas=currentReport.rx;telemetry.processedBrake=currentReport.ry;telemetry.processedClutch=currentReport.rz;
    telemetry.sensorStatus=brakeHealthy?1:0;sendPacket(CMD_TELEMETRY,(uint8_t*)&telemetry,sizeof(telemetry));
  }
  if(Serial.dtr())processSerial();serviceTx();serviceEeprom();
}
