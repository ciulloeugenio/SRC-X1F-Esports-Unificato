#pragma once
#include <stdint.h>
inline uint16_t motorCompare(uint8_t power) {
  return power ? ((uint32_t)power*800)/255-1 : 0;
}
