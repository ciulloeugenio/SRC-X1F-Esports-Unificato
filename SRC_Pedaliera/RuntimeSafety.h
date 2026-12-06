#ifndef RUNTIME_SAFETY_H
#define RUNTIME_SAFETY_H
#include <Arduino.h>
inline bool sampleExpired(uint32_t now, uint32_t last, uint16_t timeout) {
  return (uint32_t)(now - last) > timeout;
}
inline bool deadlineReached(uint32_t now, uint32_t deadline) {
  return (int32_t)(now - deadline) >= 0;
}
#endif
