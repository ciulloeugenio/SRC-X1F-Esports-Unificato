#ifndef CONFIG_STORAGE_H
#define CONFIG_STORAGE_H
#include "Protocol.h"
#include <stddef.h>
inline uint16_t configCrc(const Config_t &value) {
  uint16_t crc = 0xFFFF;
  const uint8_t *bytes = (const uint8_t*)&value;
  for (uint16_t i = 0; i < offsetof(Config_t, crc); ++i) {
    crc ^= (uint16_t)bytes[i] << 8;
    for (uint8_t bit = 0; bit < 8; ++bit) crc = (crc & 0x8000) ? (crc << 1) ^ 0x1021 : crc << 1;
  }
  return crc;
}
#endif
