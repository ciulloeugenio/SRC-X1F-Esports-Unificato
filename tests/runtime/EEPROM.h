#pragma once
#include "Arduino.h"
struct FakeEEPROM {template<class T>void get(int,T& value){memset(&value,255,sizeof(value));}};
inline FakeEEPROM EEPROM;
