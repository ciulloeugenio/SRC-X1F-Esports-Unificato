# SRC-X1F ESPORTS Unificato

**Firmware, calibrazione e vibrazione per pedaliere sim racing · GUI 4.3.0 · firmware 1.0**

Una sola applicazione Windows per calibrare gas, freno e frizione, aggiornare i controller e configurare la vibrazione in tre configurazioni hardware.

[Installer Windows x64](https://github.com/ciulloeugenio/SRC-X1F-Esports-Unificato/releases/download/v4.3.0/SRC-X1F-ESPORTS-Unificato-4.3.0-Setup.exe) | [Versione portatile ZIP](https://github.com/ciulloeugenio/SRC-X1F-Esports-Unificato/releases/download/v4.3.0/SRC-X1F-4.3.0-Portatile.zip) | [Verifica delle COM](docs/VERIFICA_4.3.0.md) | [Manuale italiano 4.1 (PDF)](output/pdf/Manuale_SRC-X1F_Italiano_4.1.0.pdf)

**Aggiornamento dalla 4.1 con firmware 1.0**. Basta aggiornare la GUI. Per le differenze rispetto alla 4.0 e alla 4.1 consulta il [changelog](CHANGELOG.md).

| Scheda grigia | Nano + Leonardo | Leonardo + Leonardo |
| --- | --- | --- |
| ![Rilevamento V1 nella GUI](artifacts/tests/identity-v1.png) | ![Rilevamento V2 nella GUI](artifacts/tests/identity-v2.png) | ![Rilevamento V3 nella GUI](artifacts/tests/identity-v3.png) |

*Schermate della scheda Firmware ottenute durante i test software con risposte seriali simulate.*

## Installazione e primo utilizzo

1. Esegui il Setup oppure estrai lo ZIP portatile e avvia `GUI/SRC_X1F_ESPORTS.exe`. Entrambe le distribuzioni sono per Windows x64 e includono il runtime .NET necessario.
2. Chiudi le versioni precedenti della GUI e gli eventuali monitor seriali. Per il primo aggiornamento seleziona manualmente la famiglia della scheda nella GUI.
3. Nella pagina **Firmware**, premi **Cerca schede**, quindi seleziona e conferma la porta del controller HID. Per V2 e V3 aggiorna anche il controller motore dalla colonna dedicata. Usa le due USB distinte su V3. Con alcuni Nano serve l'opzione **vecchio bootloader**.
4. Ricollega i controller. I nuovi firmware comunicano famiglia, ruolo e versione alla GUI, che seleziona automaticamente la famiglia quando riconosce il controller HID. Un controller motore di un'altra famiglia viene rifiutato.
5. Calibra MIN e MAX dei tre pedali, verifica l'inversione e salva in EEPROM. Per le schede ADS1115 calibra separatamente INA333 e HX711. Le vecchie tarature della scheda grigia non vengono importate automaticamente.
6. Prova il motore dalla GUI prima di attivare gli effetti in gioco. Per SimHub segui la [guida al bridge](installer/src/guida-simhub-it.html). La GUI supporta anche iRacing diretto.

## Schede e firmware

| Famiglia | Gas e frizione | Freno | Controller vibrazione | Immagini HEX |
| --- | --- | --- | --- | --- |
| V1-1.0 · Grigia | A0/A1, ADC 10 bit | HX711, DT D2 e SCK D3 | Integrato nel 32U4, D10 | [GrayD10](Firmware/GrayD10.hex) |
| V2-1.0 · Nano + Leonardo | ADS1115 AIN0/AIN1 | INA333 su AIN2 oppure HX711 D4/D5 | Nano ATmega328P, D9/PB1 | [LeonardoNano](Firmware/LeonardoNano.hex) + [Nano](Firmware/Nano.hex) |
| V3-1.0 · Leonardo + Leonardo | ADS1115 AIN0/AIN1 | INA333 su AIN2 oppure HX711 D4/D5 | Secondo Leonardo, D9/PB5 | [LeonardoDual](Firmware/LeonardoDual.hex) + [MotorLeonardo](Firmware/MotorLeonardo.hex) |

Le tre famiglie espongono gli assi HID Rx/Ry/Rz nell'intervallo 0–32767. Usa le immagini HID specifiche per V2 e V3. Il Leonardo dedicato al motore comunica via seriale e non crea un secondo joystick. I comandi motore scadono automaticamente. I controller motore separati usano PWM a 20 kHz e watchdog, mentre la Grigia usa il PWM Arduino su D10. La GUI salva una copia della taratura letta prima dell'aggiornamento e AVRDUDE verifica la flash dopo la scrittura.

### Schemi e verifiche dei collegamenti

[![Schema dei collegamenti della scheda grigia](hardware/audit_pcb_grigia/PCB_grigia_collegamenti.png)](hardware/audit_pcb_grigia/PCB_grigia_collegamenti.png)

Il [rapporto sulla Grigia](docs/VERIFICA_PCB_GRIGIA.md) documenta la verifica di piazzole e piste per A0, A1, HX711 e MOSFET D10. Lo schema grigio precedente non corrisponde a questa PCB. Per tutte e tre le schede consulta l'[analisi hardware](docs/ANALISI_PCB_3_SCHEDE.md) e la [revisione degli schematici](docs/REVISIONE_SCHEMATICI_3_PCB.md).

## Sorgenti e ricompilazione

| Cartella | Contenuto |
| --- | --- |
| [SRC_Pedaliera](SRC_Pedaliera), [MotorController](MotorController), [shared](shared) | Sorgenti Arduino per pedali e motore e codice condiviso |
| [gui_csharp](gui_csharp), [simhub_bridge](simhub_bridge) | Applicazione WPF .NET 8 e sorgenti del bridge SimHub |
| [Firmware](Firmware), [hardware](hardware) | Cinque HEX con manifest SHA-256, JSON delle PCB, schemi e analisi |
| [installer](installer), [scripts](scripts) | Progetto Inno Setup, risorse, guide e script di build |
| [tests](tests), [artifacts/tests](artifacts/tests) | Test sorgente e schermate di validazione |
| [docs](docs), [third_party](third_party) | Documentazione tecnica e sorgenti e licenza di AVRDUDE |

Su Windows servono Arduino CLI con core `arduino:avr`, SDK .NET 8, strumenti C++ di Visual Studio per i test e Inno Setup 6 per il Setup.

```powershell
.\scripts\build.ps1 -Test -Publish
.\scripts\build-installer.ps1 -SkipApplicationBuild
```

La pubblicazione genera i file portatili in `GUI/` e il Setup in `bin/`. Per rigenerare il rapporto testuale dei collegamenti usa `python scripts/audit-schematics.py`. I [manifest dell'installer](bin/installer-manifest.json) riportano dimensioni e SHA-256 degli eseguibili, del bridge e delle immagini firmware.

## Verifiche precedenti della versione 4.1.0

Il [rapporto di validazione](docs/VALIDAZIONE_4.1.0.md) documenta 301 controlli software, di cui 136 sul firmware e 165 sull'integrazione e sul layout. La validazione usa risposte simulate per il riconoscimento delle tre famiglie. Il collaudo elettrico e funzionale sulle PCB fisiche resta da fare. Le modifiche delle varie versioni sono nel [changelog](CHANGELOG.md).

## Progetto OPEN

**SRC-X1F ESPORTS Unificato è un progetto OPEN firmato da Eugenio Ciullo.**

Do il mio consenso a chiunque voglia prendere spunto da questo progetto o migliorarne i sorgenti. Le licenze dei componenti di terze parti restano quelle indicate nei rispettivi avvisi.
