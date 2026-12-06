#pragma once
#include <cstdint>
inline bool eeprom_is_ready(){return true;}
inline uint8_t eeprom_read_byte(uint8_t*){return 255;}
