# AVRDUDE incorporato

Versione binaria: 8.0-arduino.1, distribuzione Arduino per Windows a 32 bit, eseguibile statico utilizzabile anche su Windows x64. Non occorre installare Arduino IDE per caricare il firmware dalla GUI.

Licenza: GNU GPL versione 2 o successiva; testo completo in LICENSE.txt. Copyright e autori sono indicati nei sorgenti.

Sorgenti corrispondenti inclusi:

- avrdude-v8.0-source.zip: upstream https://github.com/avrdudes/avrdude/tree/v8.0
- arduino-packing-8.0-arduino.1-source.zip: pipeline e patch Arduino, https://github.com/arduino/avrdude-packing/tree/8.0-arduino.1

La pipeline Arduino .github/workflows/release.yml usa il tag upstream v8.0 e applica patches/*.patch. Include i parametri della compilazione statica Windows.

Le raccolte di sorgenti e questo avviso sono incorporati nello standalone. Il pulsante Licenza e sorgenti strumento nella scheda Firmware li estrae nell'area locale dell'utente. Vengono estratti anche durante il caricamento. Conservare licenza e sorgenti con le distribuzioni del programma.

Binari originali: https://github.com/arduino/avrdude-packing/releases/tag/8.0-arduino.1
