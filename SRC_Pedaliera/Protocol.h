#ifndef PROTOCOL_H
#define PROTOCOL_H

#include <Arduino.h>
#include "PedalLogic.h"

#if X1F_GRAY
#define EEPROM_MAGIC 0x58314734
#else
#define EEPROM_MAGIC 0x58314633
#endif
// // "PED3" (Assi 15-bit 0-32767 con clamp 100% garantito)
#define FIRMWARE_VERSION_MAJOR 1
#define FIRMWARE_VERSION_MINOR 0
#define FIRMWARE_VERSION_PATCH 0

// Codici Comando Seriali
#define CMD_GET_CONFIG       0x01
#define CMD_SET_CALIBRATION  0x02
#define CMD_SAVE_CONFIG      0x03
#define CMD_TELEMETRY        0x04
#define CMD_RESET_DEFAULTS   0x05
#define CMD_HAPTIC_TRIGGER   0x06
#define CMD_PING             0x08
#define CMD_START_TELEMETRY  0x09
#define CMD_STOP_TELEMETRY   0x0A
#define CMD_DEVICE_INFO      0x0B

struct __attribute__ ((packed)) Config_t {
  uint32_t magic;
  PedalCalibration gas;
  PedalCalibration brake;
  PedalCalibration clutch;
  PedalCalibration brakeHx;
  uint8_t brakeSource; // 0 INA333/ADS1115, 1 HX711
  uint16_t crc;
};

struct __attribute__ ((packed)) TelemetryReport_t {
  int32_t rawGas;
  int32_t rawBrake;
  int32_t rawClutch;
  uint16_t processedGas;
  uint16_t processedBrake;
  uint16_t processedClutch;
  uint8_t sensorStatus; // bit 0: HX711 samples within timeout
};

static_assert(sizeof(PedalCalibration) == 45, "Calibration wire layout changed");
static_assert(sizeof(Config_t) == 187, "EEPROM layout changed");
static_assert(sizeof(TelemetryReport_t) == 19, "Telemetry wire layout changed");

#endif // PROTOCOL_H
