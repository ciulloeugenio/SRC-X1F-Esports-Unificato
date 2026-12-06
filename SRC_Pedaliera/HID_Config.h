#ifndef HID_CONFIG_H
#define HID_CONFIG_H

#include <Arduino.h>
#include <HID.h>

#define REPORT_ID_JOYSTICK 1

// Struttura report HID: SOLO 3 assi a 16-bit (Rx, Ry, Rz)
struct __attribute__ ((packed)) GamepadReport_t {
  uint16_t rx; // Asse Rx: Acceleratore (Gas)
  uint16_t ry; // Asse Ry: Freno (Brake)
  uint16_t rz; // Asse Rz: Frizione (Clutch)
};

// Descrittore HID Standard per periferica di gioco con ESCLUSIVAMENTE 3 assi (Rx, Ry, Rz)
static const uint8_t desc_hid_report[] PROGMEM = {
  0x05, 0x01,                    // Usage Page (Generic Desktop Ctrls)
  0x09, 0x04,                    // Usage (Joystick)
  0xA1, 0x01,                    // Collection (Application)
  0x85, REPORT_ID_JOYSTICK,      //   Report ID (1)

  // Configurazione assi 15-bit (0 - 32767)
  0x16, 0x00, 0x00,              //   Logical Minimum (0)
  0x26, 0xFF, 0x7F,              //   Logical Maximum (32767, 15-bit)
  0x36, 0x00, 0x00,              //   Physical Minimum (0)
  0x46, 0xFF, 0x7F,              //   Physical Maximum (32767)
  0x75, 0x10,                    //   Report Size (16 bit per asse)
  0x95, 0x03,                    //   Report Count (3 canali)

  0x09, 0x33,                    //   Usage (Rx) -> Acceleratore
  0x09, 0x34,                    //   Usage (Ry) -> Freno
  0x09, 0x35,                    //   Usage (Rz) -> Frizione
  0x81, 0x02,                    //   Input (Data, Variable, Absolute)

  0xC0                           // End Collection
};

// Own HID module exposes its assigned endpoint without modifying the Arduino core.
class PedalHID : public HID_ {
public:
  bool trySend(const GamepadReport_t &report) {
    uint8_t oldSreg = SREG;
    cli();
    bool sent = false;
    if (USBDevice.configured() && USB_SendSpace(pluggedEndpoint) >= sizeof(report) + 1) {
      uint8_t packet[1 + sizeof(report)];
      packet[0] = REPORT_ID_JOYSTICK;
      memcpy(packet + 1, &report, sizeof(report));
      sent = USB_Send(pluggedEndpoint | TRANSFER_RELEASE, packet, sizeof(packet)) == sizeof(packet);
    }
    SREG = oldSreg;
    return sent;
  }
};

class HID3AxisJoystick {
public:
  HID3AxisJoystick() {
    static HIDSubDescriptor node(desc_hid_report, sizeof(desc_hid_report));
    module().AppendDescriptor(&node);
  }

  static PedalHID &module() { static PedalHID hid; return hid; }

  inline void send(const GamepadReport_t &report) {
    module().trySend(report);
  }
};

#endif // HID_CONFIG_H
