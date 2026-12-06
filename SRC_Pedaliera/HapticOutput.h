#ifndef HAPTIC_OUTPUT_H
#define HAPTIC_OUTPUT_H

#include <Arduino.h>

// Original PCB: D10 directly drives IRF3205 gates, sources go to GND.
// N-channel low-side switches are active-HIGH: LOW is the OFF level.
constexpr uint8_t brakeMotorPwm(uint8_t intensity) {
  return intensity;
}

#endif
