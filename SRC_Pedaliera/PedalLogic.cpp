#include "PedalLogic.h"
#include <math.h>

bool validCalibration(const PedalCalibration &pc, uint8_t index) {
  int32_t lower = index == 1 ? -8388608L : 0;
  int32_t upper = index == 1 ? 8388607L : 32767;
  if (index > 2 || pc.rawMin < lower || pc.rawMax < lower || pc.rawMin > upper || pc.rawMax > upper || pc.rawMin == pc.rawMax) return false;
  if (pc.deadzoneMin > 6553 || pc.deadzoneMax > 6553 || pc.mode > 4 || pc.invert > 1 || pc.emaEnabled > 1) return false;
  if (!isfinite(pc.gamma) || pc.gamma < 0.1f || pc.gamma > 5.0f || !isfinite(pc.emaAlpha) || pc.emaAlpha < 0.01f || pc.emaAlpha > 1.0f) return false;
  for (uint8_t i = 0; i < 11; i++) if (pc.lut[i] > 32767) return false;
  return true;
}

PedalLogic::PedalLogic() {
  _filteredValue = 0;
  _initialized = false;
  needsRebuild = false;
  setCalibration(0, 1023, 200, 200, false);
}

void PedalLogic::setCalibration(int32_t rMin, int32_t rMax, uint16_t dzMin, uint16_t dzMax, bool inv) {
  calib.rawMin = rMin;
  calib.rawMax = rMax;
  calib.deadzoneMin = dzMin;
  calib.deadzoneMax = dzMax;
  calib.invert = inv ? 1 : 0;
  calib.mode = CURVE_LINEAR;
  calib.gamma = 1.0f;
  calib.emaEnabled = 1;
  calib.emaAlpha = 0.35f;
  _initialized = false;

  for (int i = 0; i < 11; i++) {
    calib.lut[i] = (uint16_t)((i * 32767UL) / 10UL);
  }
  rebuildCurve();
}

void PedalLogic::rebuildCurve() {
  needsRebuild = false;

  for (int i = 0; i < 11; i++) {
    float x = (float)i / 10.0f;
    float y = x;
    float g = calib.gamma;

    if (isnan(g) || isinf(g) || g < 0.01f) {
      g = 1.0f;
    }

    if (calib.mode == CURVE_CUSTOM_LUT) {
      y = (float)calib.lut[i] / 32767.0f;
    } else if (g == 1.0f || calib.mode == CURVE_LINEAR) {
      y = x;
    } else {
      switch (calib.mode) {
        case CURVE_GAMMA:
          y = powf(x, g);
          break;
        case CURVE_S_CURVE:
          if (x < 0.5f) {
            y = 0.5f * powf(2.0f * x, g);
          } else {
            y = 1.0f - 0.5f * powf(2.0f * (1.0f - x), g);
          }
          break;
        case CURVE_INV_S_CURVE:
          {
            float invG = 1.0f / g;
            if (x < 0.5f) {
              y = 0.5f * powf(2.0f * x, invG);
            } else {
              y = 1.0f - 0.5f * powf(2.0f * (1.0f - x), invG);
            }
          }
          break;
        default:
          y = x;
          break;
      }
    }

    if (isnan(y) || isinf(y)) y = x;
    if (y < 0.0f) y = 0.0f;
    if (y > 1.0f) y = 1.0f;

    _workingLut[i] = (uint16_t)(y * 32767.0f);
  }

  // Garantisce gli estremi esatti per evitare arrotondamenti float
  if (calib.mode != CURVE_CUSTOM_LUT) {
    _workingLut[0] = 0;
    _workingLut[10] = 32767;
  }
}

uint16_t PedalLogic::interpolate(uint16_t input) {
  // Punti limite assoluti garantiti al 100%
  if (input == 0) return _workingLut[0];
  if (input >= 32767) return _workingLut[10];

  // In modalità lineare: risposta 1:1 perfetta senza approssimazioni o divisioni intere
  if (calib.mode == CURVE_LINEAR) {
    return input;
  }

  uint32_t segment = ((uint32_t)input * 10UL) / 32767UL;
  if (segment > 9) segment = 9;

  uint16_t y0 = _workingLut[segment];
  uint16_t y1 = _workingLut[segment + 1];
  uint32_t x0 = (segment * 32767UL) / 10UL;
  uint32_t x1 = ((segment + 1) * 32767UL) / 10UL;

  if (x1 <= x0) return y0;
  if (input <= x0) return y0;
  if (input >= x1) return y1;

  uint32_t fraction = ((uint32_t)(input - x0) * 32767UL) / (x1 - x0);
  int32_t diff = (int32_t)y1 - (int32_t)y0;
  int32_t result = (int32_t)y0 + (int32_t)(((int64_t)diff * (int64_t)fraction) / 32767LL);

  if (result < 0) result = 0;
  if (result > 32767) result = 32767;
  return (uint16_t)result;
}

uint16_t PedalLogic::process(int32_t rawValue, bool applyEma) {
  if (!_initialized) {
    _filteredValue = (float)rawValue;
    _initialized = true;
  }

  if (applyEma && calib.emaEnabled) {
    float a = calib.emaAlpha;
    if (!isfinite(a)) a = 1.0f;
    if (a < 0.01f) a = 0.01f;
    if (a > 1.0f) a = 1.0f;
    _filteredValue = (a * (float)rawValue) + (1.0f - a) * _filteredValue;
  } else {
    _filteredValue = (float)rawValue;
  }

  return output();
}

uint16_t PedalLogic::output() {
  int32_t currentRaw = (int32_t)roundf(_filteredValue);
  int32_t minV = calib.rawMin;
  int32_t maxV = calib.rawMax;
  int32_t range = maxV - minV;
  int32_t mapped15 = 0;

  if (range != 0) {
    mapped15 = (int32_t)(((int64_t)(currentRaw - minV) * 32767LL) / (int64_t)range);
  }

  if (mapped15 < 0) mapped15 = 0;
  if (mapped15 > 32767) mapped15 = 32767;

  // Applicazione deadzones con limiti inclusivi (<= e >=)
  uint16_t dzMin = calib.deadzoneMin;
  uint16_t dzMax = calib.deadzoneMax;

  if (mapped15 <= dzMin) {
    mapped15 = 0;
  } else if (mapped15 >= (32767 - dzMax)) {
    mapped15 = 32767;
  } else {
    int32_t activeRange = 32767 - (int32_t)dzMin - (int32_t)dzMax;
    if (activeRange > 0) {
      mapped15 = (int32_t)(((int64_t)(mapped15 - dzMin) * 32767LL) / (int64_t)activeRange);
    }
  }

  if (calib.invert) {
    mapped15 = 32767 - mapped15;
  }

  if (mapped15 < 0) mapped15 = 0;
  if (mapped15 > 32767) mapped15 = 32767;

  return interpolate((uint16_t)mapped15);
}
