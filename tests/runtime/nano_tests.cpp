#include "Arduino.h"
#include <cstdio>
#include <cstdlib>
#include "../../MotorController/MotorController.ino"
int checks=0;
void check(bool ok,const char* name){if(!ok){std::fprintf(stderr,"FAIL %s\n",name);std::exit(1);}checks++;}
void run(const char* text){strcpy(line,text);command();}
int main(){
 useFakeMs=true;Serial.dtrValue=true;setup();check(!active&&!(TCCR1A&_BV(COM1A1)),"Nano boots with PWM disconnected");
 check(ICR1==799&&(WDTCSR&_BV(WDIE))&&!(WDTCSR&_BV(WDE)),"20kHz Timer1 and interrupt-only watchdog");
 run("SRC_NANO?");check(Serial.lastLine==MOTOR_IDENT,"controller identity handshake");
 check(MOTOR_BIT==EXPECTED_MOTOR_BIT,"physical PWM output bit for selected MCU");
 run("SRC_BOARD?");check(Serial.lastLine==MOTOR_BOARD_IDENT,"motor reports family role and version");
 run("MOTOR:255,160");check(active&&OCR1A==799,"full power command");
 fakeMs=159;loop();check(active,"lease remains active before deadline");
 fakeMs=160;loop();check(!active&&!(TCCR1A&_BV(COM1A1)),"motor turns off exactly at deadline");
 for(const char* invalid:{"MOTOR:256,100","MOTOR:200,2001","MOTOR:200,-1","MOTOR:,100","MOTOR:200,abc","MOTOR:200,100junk"}){run(invalid);check(!active,"malformed motor command rejected");}
 fakeMs=UINT32_MAX-20;run("MOTOR:180,50");fakeMs=10;loop();check(active,"lease survives millis rollover");
 fakeMs=29;loop();check(!active,"lease expires across rollover");
 run("MOTOR:180,1000");PORTB=255;WDT_vect();check(watchdogFault&&!(TCCR1A&_BV(COM1A1))&&!(PORTB&_BV(MOTOR_BIT)),"watchdog interrupt forces motor output low");
 run("MOTOR:255,100");check(!(TCCR1A&_BV(COM1A1))&&Serial.lastLine=="SRC_NANO:FAULT","watchdog fault latches until reset");
 std::printf("PASS: %d Nano command/timeout/PWM checks.\n",checks);
}
