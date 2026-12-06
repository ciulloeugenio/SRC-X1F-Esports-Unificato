#ifndef HX711_DRIVER_H
#define HX711_DRIVER_H

#include <Arduino.h>

class HX711_Driver {
public:
  HX711_Driver();
  void begin(uint8_t pinDT, uint8_t pinSCK);

  // Lettura istantanea a 2 cicli di clock (125 ns) tramite registro di porta
  inline bool isReady() const {
    if (!_dtInPort) return false;
    return !(*_dtInPort & _dtBitMask);
  }

  bool update();
  int32_t getLatestValue() const { return _latestValue; }
  uint32_t getLastSampleTime() const { return _lastSampleTime; }
  uint16_t getSampleInterval() const { return _sampleInterval; }
  void powerDown();
  void powerUp();

private:
  uint8_t _pinDT;
  uint8_t _pinSCK;

  // Puntatori diretti ai registri hardware AVR (velocità 20x rispetto a digitalWrite)
  volatile uint8_t *_dtInPort;
  uint8_t _dtBitMask;
  volatile uint8_t *_sckOutPort;
  uint8_t _sckBitMask;

  int32_t _latestValue;
  uint32_t _lastSampleTime;
  uint16_t _sampleInterval;
};

#endif // HX711_DRIVER_H
