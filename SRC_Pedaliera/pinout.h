#pragma once
// Gray profile verified against PCB_scheda_grigia.json: A0/A1, HX711 D2/D3, motor D10.
// ADS profiles use the separately audited Nano/dual Leonardo schematics.
#ifndef X1F_GRAY
#define X1F_GRAY 0
#endif
#ifndef X1F_MOTOR_PIN
#define X1F_MOTOR_PIN 10
#endif
#if X1F_GRAY
#define PIN_HX711_DT 2
#define PIN_HX711_SCK 3
#else
#define PIN_HX711_DT 4
#define PIN_HX711_SCK 5
#endif
#ifndef X1F_FAMILY
#if X1F_GRAY
#define X1F_FAMILY 1
#else
#define X1F_FAMILY 2
#endif
#endif
#if (X1F_GRAY && X1F_FAMILY != 1) || (!X1F_GRAY && X1F_FAMILY != 2 && X1F_FAMILY != 3)
#error Invalid X1F hardware family
#endif
#define ADS_ADDRESS 0x48
#define ADS_GAS 0
#define ADS_CLUTCH 1
#define ADS_BRAKE 2
// ADS profiles: motor on separate Nano D9/PB1 or Leonardo D9/PB5.
