#ifndef PEDAL_LOGIC_H
#define PEDAL_LOGIC_H

#include <Arduino.h>

enum CurveMode : uint8_t {
  CURVE_LINEAR = 0,
  CURVE_GAMMA = 1,
  CURVE_S_CURVE = 2,
  CURVE_INV_S_CURVE = 3,
  CURVE_CUSTOM_LUT = 4
};

struct __attribute__ ((packed)) PedalCalibration {
  int32_t rawMin;       // Valore grezzo al rilascio (0%)
  int32_t rawMax;       // Valore grezzo alla massima pressione (100%)
  uint16_t deadzoneMin; // Deadzone iniziale (0 - 32767)
  uint16_t deadzoneMax; // Deadzone finale (0 - 32767)
  uint8_t mode;         // CurveMode (0=Linear, 1=Gamma, 2=S-Curve, 3=Inv-S-Curve, 4=Custom LUT)
  float gamma;          // Esponente di risposta gamma
  uint16_t lut[11];     // 11 punti di interpolazione curva personalizzata
  uint8_t invert;       // 1 = Inverti escursione asse, 0 = Normale
  uint8_t emaEnabled;   // 1 = Filtro EMA attivo, 0 = Disattivato
  float emaAlpha;       // Coefficiente filtro EMA (0.01f - 1.0f)
};

bool validCalibration(const PedalCalibration &pc, uint8_t index);

class PedalLogic {
public:
  PedalLogic();
  void setCalibration(int32_t rMin, int32_t rMax, uint16_t dzMin = 0, uint16_t dzMax = 0, bool inv = false);
  uint16_t process(int32_t rawValue, bool applyEma = true);
  void rebuildCurve();
  uint16_t output();
  void resetFilter(float val) { _filteredValue = val; _initialized = true; }

  PedalCalibration calib;
  bool needsRebuild;

  float getFilteredValue() const { return _filteredValue; }

private:
  float _filteredValue;
  bool _initialized;
  uint16_t _workingLut[11];
  uint16_t interpolate(uint16_t input);
};

#endif // PEDAL_LOGIC_H
