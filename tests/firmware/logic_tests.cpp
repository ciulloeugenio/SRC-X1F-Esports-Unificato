#include <cstdio>
#include <cstdlib>
#include "PedalLogic.h"
#include "RuntimeSafety.h"
#include "ConfigStorage.h"
#include "HapticOutput.h"
#include "../../MotorController/MotorLogic.h"

static int checks = 0;
static void check(bool success, const char *name) {
  if (!success) { std::fprintf(stderr, "FAIL: %s\n", name); std::exit(1); }
  ++checks;
}
int main() {
  check(sizeof(PedalCalibration) == 45, "wire size");
  PedalLogic pedal;
  pedal.setCalibration(0, 16368, 0, 0);
  pedal.calib.emaEnabled = 0;
  check(pedal.process(0) == 0, "minimum");
  check(pedal.process(16368) == 32767, "maximum");
  check(pedal.process(-100) == 0 && pedal.process(20000) == 32767, "clamps");
  pedal.setCalibration(16368, 0, 0, 0);
  pedal.calib.emaEnabled = 0;
  check(pedal.process(16368) == 0 && pedal.process(0) == 32767, "decreasing input");
  pedal.setCalibration(-500000, -100000, 0, 0);
  pedal.calib.emaEnabled = 0;
  check(pedal.process(-500000) == 0 && pedal.process(-100000) == 32767, "signed load cell");
  pedal.setCalibration(0, 16368, 0, 0);
  pedal.calib.emaAlpha = 0.5f;
  pedal.resetFilter(0);
  pedal.process(1000);
  float filtered = pedal.getFilteredValue();
  for (int i = 0; i < 100; i++) pedal.output();
  check(pedal.getFilteredValue() == filtered, "rendering does not advance filter");
  pedal.process(1000);
  check(pedal.getFilteredValue() > filtered, "identical fresh sample advances EMA");
  check(validCalibration(pedal.calib, 0), "valid config");
  pedal.calib.emaAlpha = NAN;
  check(!validCalibration(pedal.calib, 0), "NaN rejection");
  pedal.calib.emaAlpha = 0.5f;
  pedal.calib.rawMax = pedal.calib.rawMin;
  check(!validCalibration(pedal.calib, 0), "zero range rejection");
  check(!sampleExpired(350, 0, 350) && sampleExpired(351, 0, 350), "sensor timeout boundary");
  check(sampleExpired(200, UINT32_MAX - 200, 350), "sensor timeout across millis wrap");
  check(!deadlineReached(UINT32_MAX - 10, 20) && deadlineReached(20, 20), "haptic deadline across millis wrap");
  check(brakeMotorPwm(0) == 0, "original IRF3205 PCB motor off is LOW");
  check(brakeMotorPwm(255) == 255, "original PCB full intensity is HIGH");
  check(brakeMotorPwm(180) == 180, "manual test intensity is not inverted");
  bool monotonic = true;
  for (int intensity = 1; intensity <= 255; ++intensity)
    monotonic = monotonic && brakeMotorPwm(static_cast<uint8_t>(intensity)) == brakeMotorPwm(static_cast<uint8_t>(intensity - 1)) + 1;
  check(monotonic, "all 256 intensity levels preserve increasing motor power");
  Config_t stored{};
  stored.magic = EEPROM_MAGIC;
  stored.crc = configCrc(stored);
  check(stored.crc == configCrc(stored), "EEPROM CRC roundtrip");
  stored.gas.rawMax ^= 1;
  check(stored.crc != configCrc(stored), "EEPROM corruption detection");
  pedal.setCalibration(0, 32767, 0, 0);pedal.calib.emaEnabled=0;
  check(pedal.process(0)==0 && pedal.process(32767)==32767,"ADS full-range endpoints");
  bool increasing=true;uint16_t previous=0;
  for(int32_t raw=0;raw<=32767;raw++) {uint16_t value=pedal.process(raw);increasing &= value>=previous;previous=value;}
  check(increasing,"all 32768 ADS input codes monotonic");
  pedal.setCalibration(-8388608,8388607,0,0);pedal.calib.emaEnabled=0;
  check(pedal.process(-8388608)==0 && pedal.process(8388607)==32767,"HX signed 24-bit endpoints map to identical HID range");
  pedal.setCalibration(4500000,-100000,0,0);pedal.calib.emaEnabled=0;
  check(pedal.process(4500000)==0 && pedal.process(-100000)==32767,"HX decreasing signal endpoints");
  stored={};stored.brake.rawMax=26666;stored.brakeHx.rawMax=4500000;stored.crc=configCrc(stored);
  stored.brakeSource=1;check(stored.crc!=configCrc(stored),"CRC protects source selection");
  stored.crc=configCrc(stored);stored.brakeHx.rawMax--;check(stored.crc!=configCrc(stored),"CRC protects independent HX bank");
  check(sizeof(Config_t)==187,"two calibration banks EEPROM layout");
  check(motorCompare(1)>0 && motorCompare(255)==799,"Nano PWM endpoints");
  bool pwmMonotonic=true;for(int i=2;i<256;i++)pwmMonotonic &= motorCompare(i)>motorCompare(i-1);
  check(pwmMonotonic,"all Nano PWM levels monotonic");
  std::printf("PASS: %d firmware logic checks.\n", checks);
}
