> SUPERATO: questo rapporto contiene conclusioni incomplete. Fare riferimento a [Revisione completa dei tre schematici](REVISIONE_SCHEMATICI_3_PCB.md).

# Verifica dei JSON forniti il 26 ottobre 2026

Esaminati `Scheda Grigia.json`, `NANO+Leonardo.json`, `Leonardo+Leonardo.json`, prendendoli direttamente dalle tre cartelle originali dopo la sostituzione segnalata dall'utente. Confronto strutturale JSON: contenuto identico ai corrispondenti schematici precedenti, compresi rispettivamente 303, 782 e 776 elementi grafici. I nomi sono cambiati, i collegamenti non sono cambiati.

## Collegamenti verificati

| Configurazione | Evidenza nel JSON | Software |
| --- | --- | --- |
| Grigia | Pro Micro 5 V, D9 collegato ai gate Q1/Q2 IRF3205 | Firmware 32U4, motore su D9, livello LOW spento |
| Nano + Leonardo | ADS1115 U6: AIN0 GAS, AIN1 CLK/frizione, AIN2 uscita INA333 U7 | Multiplexer 0/1/2, scelta INA333 o HX711 |
| Nano + Leonardo | HX711 U10: DOUT rete D4-A6_32U4, PD_SCK rete D5_32U4 | DT D4, SCK D5 |
| Nano + Leonardo | ATmega328P U3 PB1/OC1A, D9, rete Motore verso TC4420 | Firmware ATmega328P, Timer1 OC1A su PB1 |
| Due Leonardo | ADS1115 U5: AIN0 GAS, AIN1 CLK/frizione, AIN2 INA333 | Stesso firmware HID ADS1115 |
| Due Leonardo | HX711 U10: DOUT D4-A6_32U4, PD_SCK D5_32U4 | DT D4, SCK D5 |
| Due Leonardo | ATmega32U4 U3 PB5/OC1A, D9, Motore, R22 470 ohm verso MotorToTC/TC4420 | Firmware ATmega32U4, Timer1 OC1A su PB5 |

ADS1115 ADDR è portato a massa attraverso resistenza nei due circuiti: indirizzo 0x48. RATE HX711 è alto negli schematici: impostazione nominale 80 campioni/s. Sono collegamenti e impostazioni nominali, non misure sulla scheda.

## Grigia: distinzione necessaria

L'utente ha confermato esplicitamente gas/frizione su A0/A1 diretti, anche dopo la rilettura dei JSON. Questa conferma prevale sulla parte ADS1115 presente nel file. Lo schema contiene ancora ADS1115 U2 e connettori GAS/CLK su AIN0/AIN1; le reti A0/A1 del Pro Micro non risultano unite a quei connettori.

Anche le reti HX711 DAT/SCK e quelle Pro Micro D2/D3 risultano distinte nella connettività ricostruita: DT D2 e SCK D3 sono ereditati dal firmware originale e richiedono controllo del cablaggio. Non è corretto presentarli come dimostrati da questo JSON. Il disegno usa un simbolo Pro Micro 5 V, non una scheda Leonardo completa; il caricamento presuppone un bootloader 32U4 compatibile e lo verifica prima della scrittura.

Non sono stati modificati i JSON originali né ricostruiti collegamenti mancanti inventandoli.

## Metodo e limiti

Ricostruzione dei collegamenti da pin, fili, etichette e porte EasyEDA. Il dettaglio è in `hardware/net-audit.txt`; le copie dei tre JSON sono verificate tramite SHA256 in `hardware/manifest.json`. Non è un ERC dell'editor né una verifica del PCB, delle saldature, del guadagno analogico o delle alimentazioni. Per la grigia resta da verificare la continuità DT/D2 e SCK/D3 sulla scheda fisica.

Riferimenti per la mappatura dei pin e l'ADC: [pinout ufficiale Arduino Leonardo](https://docs.arduino.cc/resources/pinouts/A000057-full-pinout.pdf), [core AVR Arduino](https://github.com/arduino/ArduinoCore-avr/blob/master/variants/leonardo/pins_arduino.h), [datasheet TI ADS1115-Q1](https://www.ti.com/lit/ds/symlink/ads1115-q1.pdf).
