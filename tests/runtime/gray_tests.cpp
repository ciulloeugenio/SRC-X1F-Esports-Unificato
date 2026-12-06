#define X1F_GRAY 1
#define X1F_MOTOR_PIN 10
#include "Arduino.h"
#include <cstdio>
#include <cstdlib>
#define HID_CONFIG_H
#define HX711_DRIVER_H
struct GamepadReport_t {uint16_t rx=0,ry=0,rz=0;};
struct HID3AxisJoystick {int sent=0;void send(const GamepadReport_t&){sent++;}};
struct HX711_Driver {bool fresh=false;void begin(int,int){}bool update(){bool x=fresh;fresh=false;return x;}int32_t getLatestValue(){return 100000;}};
#include "../../SRC_Pedaliera/SRC_Pedaliera.ino"
int checks=0;
void check(bool ok,const char* name){if(!ok){std::fprintf(stderr,"FAIL %s\n",name);std::exit(1);}checks++;}
int main(){
 useFakeMs=true;setup();check(brakeSource==1&&pedalGas.calib.rawMax==1023,"gray defaults use HX711 and 10-bit pedals");
 loop();check(rawGas==500&&rawClutch==800&&gasHealthy&&clutchHealthy,"A0 and A1 acquired independently");
 check(lastAnalogPin==10&&lastAnalogPower==0,"D10 motor off on startup");
 uint8_t source=0;executeCommand(0x0C,&source,1);check(brakeSource==1,"INA source cannot be enabled on gray");
 uint8_t m[]={190,160,0};txCount=0;executeCommand(CMD_HAPTIC_TRIGGER,m,3);check(motorActive&&lastAnalogPin==10&&lastAnalogPower==190,"motor binary command routes to D10");
 Serial.dtrValue=true;fakeMs=159;loop();check(motorActive,"motor lease active");fakeMs=160;loop();check(!motorActive&&lastAnalogPower==0,"lease expiry turns motor off");
 fakeMs=UINT32_MAX-10;txCount=0;executeCommand(CMD_HAPTIC_TRIGGER,m,3);fakeMs=150;loop();check(!motorActive,"motor lease handles clock rollover");
 txCount=0;executeCommand(CMD_HAPTIC_TRIGGER,m,3);Serial.dtrValue=false;loop();check(!motorActive&&lastAnalogPower==0,"DTR loss stops motor");
 uint8_t invalid[]={200,209,7};txCount=0;executeCommand(CMD_HAPTIC_TRIGGER,invalid,3);check(!motorActive,"duration above 2000 ms rejected");
 uint8_t bad[46]={};PedalCalibration pc=defaults(0);pc.rawMax=2000;memcpy(bad+1,&pc,sizeof(pc));txCount=0;executeCommand(CMD_SET_CALIBRATION,bad,46);check(pedalGas.calib.rawMax==1023,"ADS calibration rejected on gray ADC");
 fakeMs=0;hx711.fresh=true;loop();hx711.fresh=true;loop();
 fakeMs=99;loop();check(brakeHealthy,"gray 80 SPS sample remains valid within 100 ms fault timeout");
 fakeMs=101;loop();check(!brakeHealthy&&currentReport.ry==0,"gray 80 SPS stale sample becomes neutral after 100 ms");
 txCount=0;executeCommand(0x0D,nullptr,0);check(txCount==1&&txQueue[txHead].data[2]==10,"gray reports D10 to GUI hardware handshake");
 txCount=0;executeCommand(0x0E,nullptr,0);
 check(txCount==1&&std::string((char*)txQueue[txHead].data,txQueue[txHead].len)=="SRC_BOARD:V1-1.0,HID,D10,0","V1 identity includes HID role and D10");
 std::printf("PASS: %d gray firmware routing/timeout checks.\n",checks);
}
