// SRC-X1F ESPORTS Nano 3.0.0 — ATmega328P 5 V / 16 MHz.
// Schematic: PB1/OC1A (Arduino D9) -> Motore -> TC4420 -> Q3/Q5 gates.
#include <Arduino.h>
#include <avr/wdt.h>
#include <stdlib.h>
#include <string.h>
#include "MotorLogic.h"

uint8_t resetFlags __attribute__((section(".noinit")));
void earlyWatchdogOff() __attribute__((naked, section(".init3")));
void earlyWatchdogOff() { resetFlags=MCUSR; MCUSR=0; wdt_disable(); }
#if defined(__AVR_ATmega32U4__)
#define MOTOR_BOARD_IDENT "SRC_BOARD:V3-1.0,MOTOR,D9,20000"
#define MOTOR_BIT PB5
#define MOTOR_IDENT "SRC_MOTOR:3.0.0,D9,20000"
#else
#define MOTOR_BOARD_IDENT "SRC_BOARD:V2-1.0,MOTOR,D9,20000"
#define MOTOR_BIT PB1
#define MOTOR_IDENT "SRC_NANO:3.0.0,D9,20000"
#endif
char line[48];uint8_t used=0;bool overflow=false;
uint32_t until=0,lastByte=0;bool active=false;
volatile bool watchdogFault=false;
ISR(WDT_vect) {
  // Interrupt-only watchdog also works with Nano old bootloaders: no reset loop.
  TCCR1A&=~_BV(COM1A1);PORTB&=~_BV(MOTOR_BIT);watchdogFault=true;
}
void motor(uint8_t power,uint16_t duration) {
  if(!power || !duration) {TCCR1A&=~_BV(COM1A1);PORTB&=~_BV(MOTOR_BIT);active=false;return;}
  OCR1A=motorCompare(power);
  TCCR1A|=_BV(COM1A1);until=millis()+duration;active=true;
}
void command() {
  if(watchdogFault){Serial.println(F("SRC_NANO:FAULT"));return;}
  if(!strcmp(line,"SRC_BOARD?")){Serial.println(F(MOTOR_BOARD_IDENT));return;}
  if(!strcmp(line,"SRC_NANO?") || !strcmp(line,"SRC_MOTOR?")) {Serial.println(F(MOTOR_IDENT));return;}
  if(!strncmp(line,"MOTOR:",6)) {
    char *end;unsigned long power=strtoul(line+6,&end,10);
    if(end==line+6 || *end!=',' || power>255)return;
    char *start=end+1;unsigned long duration=strtoul(start,&end,10);
    if(end==start || *end || duration>2000)return;
    motor((uint8_t)power,(uint16_t)duration);
  }
}
void setup() {
  digitalWrite(9,LOW);pinMode(9,OUTPUT);
  // Timer1 fast PWM 20 kHz. Timer0 (millis) and serial UART are unchanged.
  TCCR1A=_BV(WGM11);TCCR1B=_BV(WGM13)|_BV(WGM12)|_BV(CS10);ICR1=799;OCR1A=0;
  motor(0,0);Serial.begin(115200);
  uint8_t saved=SREG;cli();wdt_reset();MCUSR&=~_BV(WDRF);
  WDTCSR=_BV(WDCE)|_BV(WDE);WDTCSR=_BV(WDIE)|_BV(WDP2)|_BV(WDP0);SREG=saved;
}
void loop() {
#if defined(__AVR_ATmega32U4__)
  if(!Serial.dtr())motor(0,0);
#endif
  wdt_reset();uint32_t now=millis();
  if(active && (int32_t)(now-until)>=0)motor(0,0);
  if((used||overflow) && (uint32_t)(now-lastByte)>100){used=0;overflow=false;}
  uint8_t budget=32;
  while(budget-- && Serial.available()) {
    char c=Serial.read();lastByte=now;
    if(c=='\n') {if(!overflow){line[used]=0;command();}used=0;overflow=false;}
    else if(c!='\r') {if(used<sizeof(line)-1)line[used++]=c;else overflow=true;}
  }
}
