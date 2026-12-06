#pragma once
#include <cstdint>
#include <cmath>
#include <cstring>
#include <algorithm>
#include <string>
#define __attribute__(x)
#define F(x) x
#define INPUT_PULLUP 2
#define _BV(x) (1<<(x))
#define EEMPE 2
#define EEPE 1
inline uint32_t fakeUs=0;
inline uint32_t fakeMs=0;inline bool useFakeMs=false;
inline uint8_t SREG=0,EECR=0,EEDR=0;
inline uint16_t EEAR=0;
inline uint32_t micros(){return fakeUs;}
inline uint32_t millis(){return useFakeMs?fakeMs:fakeUs/1000;}
inline void cli(){}
inline void pinMode(int,int){}
inline void digitalWrite(int,int){}
#define LOW 0
#define OUTPUT 1
#define ISR(v) void v()
#define COM1A1 7
#define PB1 1
#define WGM11 1
#define WGM13 4
#define WGM12 3
#define CS10 0
#define WDRF 3
#define WDCE 4
#define WDE 3
#define WDIE 6
#define WDP2 2
#define WDP0 0
inline uint8_t TCCR1A=0,TCCR1B=0,PORTB=0,MCUSR=0,WDTCSR=0;
inline uint16_t OCR1A=0,ICR1=0;
struct FakeSerial {
 bool dtrValue=false;int space=64;
 void begin(int){} bool dtr(){return dtrValue;}
 std::string lastLine;void println(const char* s){lastLine=s;}
 int availableForWrite(){return space;}size_t write(const uint8_t*,size_t n){return n;}
 int available(){return 0;}int read(){return -1;}
};
inline FakeSerial Serial;

#define PB5 5
#define A0 18
#define A1 19
inline int lastAnalogPin=-1,lastAnalogPower=-1;
inline void analogWrite(int pin,int power){lastAnalogPin=pin;lastAnalogPower=power;}
inline int analogRead(int pin){return pin==A0?500:800;}
