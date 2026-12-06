#include "HX711_Driver.h"

HX711_Driver::HX711_Driver()
  : _pinDT(2), _pinSCK(3),
    _dtInPort(nullptr), _dtBitMask(0),
    _sckOutPort(nullptr), _sckBitMask(0),
    _latestValue(0), _lastSampleTime(0), _sampleInterval(100) {}

void HX711_Driver::begin(uint8_t pinDT, uint8_t pinSCK) {
  _pinDT = pinDT;
  _pinSCK = pinSCK;

  pinMode(_pinDT, INPUT);
  pinMode(_pinSCK, OUTPUT);
  digitalWrite(_pinSCK, LOW);

  // Mappatura registri hardware AVR a 8-bit per accesso diretto senza overhead
  _dtInPort = portInputRegister(digitalPinToPort(pinDT));
  _dtBitMask = digitalPinToBitMask(pinDT);

  _sckOutPort = portOutputRegister(digitalPinToPort(pinSCK));
  _sckBitMask = digitalPinToBitMask(pinSCK);

  _latestValue = 0;
  _lastSampleTime = millis();
  _sampleInterval = 100;
}

bool HX711_Driver::update() {
  if (!isReady()) {
    return false;
  }

  uint32_t raw = 0;

  // Disabilita interrupt temporaneamente: dura solo ~14 microsecondi!
  uint8_t sreg = SREG;
  cli();

  // Shift out 24 bit MSB first ad altissima velocità (clock ~250ns high / ~250ns low)
  for (uint8_t i = 0; i < 24; ++i) {
    *_sckOutPort |= _sckBitMask;
    __asm__ __volatile__ ("nop\n\tnop\n\tnop\n\tnop\n\t");
    raw = (raw << 1) | ((*_dtInPort & _dtBitMask) ? 1 : 0);
    *_sckOutPort &= ~_sckBitMask;
    __asm__ __volatile__ ("nop\n\tnop\n\tnop\n\tnop\n\t");
  }

  // 25esimo impulso di clock: fissa Ch A, Guadagno 128 per la conversione successiva
  *_sckOutPort |= _sckBitMask;
  __asm__ __volatile__ ("nop\n\tnop\n\tnop\n\tnop\n\t");
  *_sckOutPort &= ~_sckBitMask;
  __asm__ __volatile__ ("nop\n\tnop\n\tnop\n\tnop\n\t");

  SREG = sreg; // Ripristina interrupt all'istante (nessun blocco USB o timer)

  // Filtro scarto bus disconnesso/flottante (quando i cavi sono staccati HX711 satura)
  if (raw == 0x7FFFFFUL || raw == 0x800000UL) {
    return false;
  }

  // Estensione del segno per valore a 24-bit con segno in int32_t
  int32_t signedVal = (int32_t)raw;
  if (raw & 0x800000UL) {
    signedVal |= 0xFF000000L;
  }

  // Misura e aggiorna dinamicamente l'intervallo reale di campionamento (10Hz vs 80Hz)
  uint32_t now = millis();
  if (now != _lastSampleTime) {
    uint32_t dt = now - _lastSampleTime;
    if (dt >= 8 && dt <= 250) {
      _sampleInterval = (uint16_t)((_sampleInterval * 3 + dt) / 4);
    }
  }
  _lastSampleTime = now;
  _latestValue = signedVal;
  return true;
}

void HX711_Driver::powerDown() {
  if (_sckOutPort) {
    *_sckOutPort &= ~_sckBitMask;
    *_sckOutPort |= _sckBitMask;
  }
}

void HX711_Driver::powerUp() {
  if (_sckOutPort) {
    *_sckOutPort &= ~_sckBitMask;
  }
}
