#include "Arduino.h"
#include <cstdio>
#include <cstdlib>
// Hardware shims only. The actual .ino command handling and sensor scheduler execute below.
#define HID_CONFIG_H
#define HX711_DRIVER_H
struct GamepadReport_t {uint16_t rx=0,ry=0,rz=0;};
struct HID3AxisJoystick {int sent=0;void send(const GamepadReport_t&){sent++;}};
struct HX711_Driver {
 bool fresh=false;int32_t value=100000;
 void begin(int,int){}bool update(){bool result=fresh;fresh=false;return result;}
 int32_t getLatestValue(){return value;}
};
#include "../../SRC_Pedaliera/SRC_Pedaliera.ino"
static int checks;
void check(bool ok,const char* name){if(!ok){std::fprintf(stderr,"FAIL %s\n",name);std::exit(1);}checks++;}
void step(uint32_t us=1500){fakeUs+=us;loop();}
void changeSource(uint8_t source){txCount=0;executeCommand(0x0C,&source,1);}
int main(){
 setup();check(brakeSource==0&&!brakeHealthy,"invalid EEPROM gives INA defaults without healthy samples");
 step();check(adcActive,"ADC starts without waiting for conversion");
 step();check(gasHealthy&&rawGas==10000,"fresh ADC sample accepted");
 step();check(brakeHealthy,"INA brake sample accepted");
 Wire.fail=true;step();check(!adcActive&&!gasHealthy&&!clutchHealthy&&!brakeHealthy,"I2C transfer fault invalidates ADC axes");
 check(currentReport.rx==0&&currentReport.ry==0&&currentReport.rz==0,"I2C fault outputs neutral HID");
 Wire.fail=false;step(100000);check(!adcActive,"recovery retries are rate limited");
 step(410000);check(adcActive,"ADC is restarted after recovery delay");
 step();check(gasHealthy,"ADC hot reconnect recovers samples");
 eepromSaving=false;pedalBrake.calib.rawMin=123;pedalBrake.calib.rawMax=30000;
 changeSource(1);check(brakeSource==1&&!brakeHealthy,"source switch invalidates old brake output");
 check(pedalBrake.calib.rawMax==4500000,"HX has independent calibration units");
 check(eepromSaving&&config.brakeSource==1&&config.crc==configCrc(config),"source and both banks saved in one CRC snapshot");
 PedalCalibration proposal=pedalGas.calib;proposal.rawMax=12345;uint8_t command[46]={0};memcpy(command+1,&proposal,45);
 executeCommand(CMD_SET_CALIBRATION,command,46);
 check(pedalGas.calib.rawMax!=12345,"mutations rejected while EEPROM snapshot is being written");
 eepromSaving=false;pedalBrake.calib.rawMin=-500000;pedalBrake.calib.rawMax=2000000;
 changeSource(0);check(pedalBrake.calib.rawMin==123&&pedalBrake.calib.rawMax==30000,"INA limits restored after HX");
 eepromSaving=false;changeSource(1);check(pedalBrake.calib.rawMin==-500000&&pedalBrake.calib.rawMax==2000000,"HX limits restored after INA");
 eepromSaving=false;changeSource(2);check(brakeSource==1,"unknown source rejected");
 hx711.fresh=true;hx711.value=2000000;step();check(!brakeHealthy&&currentReport.ry==0,"latched HX sample before source switch is discarded");
 hx711.fresh=true;step();check(brakeHealthy&&currentReport.ry==32767,"fresh HX endpoint emits full HID output");
 step(101000);check(!brakeHealthy&&currentReport.ry==0,"expired HX becomes zero, no silent INA fallback");
 check(joystick.sent>0,"HID continues while sensors fail");
 Serial.dtrValue=true;Serial.space=0;txCount=0;uint8_t response=1;sendPacket(CMD_PING,&response,1);serviceTx();
 check(txCount==1,"full USB endpoint defers serial responses");
 int sent=joystick.sent;step();check(joystick.sent>sent,"full CDC endpoint does not block HID");
 Serial.dtrValue=false;Wire.fail=false;Wire.perChannel=true;Wire.transferDelayUs=0;
 fakeUs=2000000;adcActive=false;adcRetry=0;brakeSource=1;gasHealthy=clutchHealthy=false;
 step();Wire.transferDelayUs=1000;step();
 check(gasHealthy&&currentReport.rx>0,"I2C crossing a millis tick must not expire the fresh gas sample");
 step();check(clutchHealthy&&currentReport.rz>0,"I2C crossing a millis tick must not expire the fresh clutch sample");
 check(rawGas==2500&&rawClutch==3100,"ADS channels 0 and 1 remain isolated with distinct samples");
 bool stable=true;for(int i=0;i<500;i++){step();stable &= gasHealthy&&clutchHealthy&&currentReport.rx>0&&currentReport.rz>0&&rawGas==2500&&rawClutch==3100;}
 check(stable,"500 HX-mode cycles with fixed AIN0/AIN1 never pulse to zero across I2C millisecond boundaries");
 eepromSaving=false;changeSource(0);for(int i=0;i<8;i++)step();
 stable=true;for(int i=0;i<500;i++){step();stable &= gasHealthy&&clutchHealthy&&currentReport.rx>0&&currentReport.rz>0&&rawGas==2500&&rawClutch==3100;}
 check(stable&&rawBrake==20000,"500 INA-mode cycles keep AIN0 AIN1 AIN2 separated and fresh");
 txCount=0;executeCommand(0x0E,nullptr,0);
 const char* identity=X1F_FAMILY==3?"SRC_BOARD:V3-1.0,HID,D0,0":"SRC_BOARD:V2-1.0,HID,D0,0";
 check(txCount==1&&std::string((char*)txQueue[txHead].data,txQueue[txHead].len)==identity,"ADC HID reports actual family and version");
 std::printf("PASS: %d firmware runtime fault/source checks.\n",checks);
}
