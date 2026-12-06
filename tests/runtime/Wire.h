#pragma once
#include "Arduino.h"
struct FakeWire {
 bool fail=false,timeout=false;uint8_t reg=0,first=0;uint16_t result=0;int writes=0,reads=0;
 uint32_t transferDelayUs=0;bool perChannel=false;uint8_t channel=0;uint16_t configValue=0;
 uint16_t samples[4]={2500,3100,20000,0};
 void begin(){} void setClock(int){} void setWireTimeout(int,bool){}
 void clearWireTimeoutFlag(){timeout=false;}bool getWireTimeoutFlag(){return timeout;}
 void beginTransmission(uint8_t){writes=0;}
 void write(uint8_t value){if(writes==0)reg=value;else if(writes==1)configValue=(uint16_t)value<<8;else configValue|=value;writes++;}
 int endTransmission(bool stop=true){if(!fail&&reg==1&&writes==3)channel=((configValue>>12)&7)-4;return fail?4:0;}
 uint8_t requestFrom(uint8_t,uint8_t n){fakeUs+=transferDelayUs;reads=0;result=reg==1?0x8000:perChannel?samples[channel]:10000;return fail?0:n;}
 int read(){return reads++==0?result>>8:result&255;}
};
inline FakeWire Wire;
