> AGGIORNAMENTO GRIGIA: è stato ricevuto il PCB corretto. Le osservazioni G1–G6 qui sotto riguardano lo schematico errato e non descrivono quella PCB. Il riferimento aggiornato è [Verifica PCB grigia](VERIFICA_PCB_GRIGIA.md): A0/A1, HX711 D2/D3, MOSFET D10. Le osservazioni sulle due PCB ADS1115 restano separate.

# Revisione completa dei tre schematici

Questa revisione sostituisce le precedenti tabelle e i rapporti sintetici. I JSON originali non sono stati modificati. Firmware e installer non sono stati rigenerati: le incongruenze hardware devono essere risolte prima di dichiarare l'allineamento verificato.

## File effettivamente letti

- `SCH_Pedaliera_SchedaGrigia2026-10-26.json` — SHA256 `ef9749680b64cc524967829a7c3bb2a33ea0eae1e64a242e43f83b04dd0fcd6c`; 36 componenti, 138 pin, 22 giunzioni.
- `SCH_SRC_Pedaliera_con_Software_Nano+Leonardo_2026-10-26.json` — SHA256 `c5a00215608e48f80194916f996a1b09bc394e024a6ad54785445c798a6d8132`; 93 componenti, 382 pin, 75 giunzioni.
- `SCH_SRC_Pedaliera_con_Software_Dual_Leonardo_2026-10-26.json` — SHA256 `6a8f5f26150166eab1b36f9c09401f400fcb327353eda4d620379a3853a4e331`; 93 componenti, 357 pin, 74 giunzioni.

Sono i tre file nella cartella principale, non copie archiviate o vecchi file di hardware/. Le date locali dei file sono 26/10/2026 19:13:02 per la grigia, 19:09:40 per la dual e 19:09:52 per la Nano. Gli hash identificano esattamente la versione controllata.

## Correzioni al metodo precedente

1. Sono incluse le giunzioni J, anche quando si trovano all'incrocio di segmenti e non sui loro estremi.
2. I nomi delle reti sono confrontati senza distinzione tra maiuscole e minuscole, secondo EasyEDA: D5_32u4 e D5_32U4 sono la stessa rete. VCC e VCC5V sono invece nomi diversi.
3. Il numero elettrico del pin è estratto dal campo dedicato; non dal suo nome visualizzato. Nel simbolo GX16-8 molti nomi sono ripetuti, mentre i numeri elettrici sono 1..8. I precedenti elenchi di peer potevano per questo far sembrare collegati tra loro pin differenti.
4. Nessun ponte è ipotizzato sui connettori jumper. Le resistenze non sono trattate come cortocircuiti. Gli incroci senza giunzione né endpoint comune non vengono collegati.
5. Ricostruzione grafica delle primitive originali e controllo visivo delle zone critiche, oltre alla connettività. Non è un ERC nativo EasyEDA né una verifica dei footprint/PCB fisici.

Il nuovo estrattore supera sei test separati su incroci, giunzioni, nomi di rete e numero/coordinate del pin. I test software precedenti non dimostrano la correttezza elettrica degli schematici.

## PCB grigia

| ID | Evidenza nel JSON | Conseguenza / intervento richiesto |
|---|---|---|
| G1 | CPU pin 1, D9, gate Q1 pin 1, gate Q2 pin 1 e cursore R1 pin 2 sono sulla stessa rete D9. R1 ha gli altri terminali su VCC e GND. | D9 è contemporaneamente comando motore e cursore di un potenziometro. Il potenziometro può polarizzare il gate e contrastare l'uscita del microcontrollore. Separare le funzioni nel disegno prima di confermare il firmware motore D9. |
| G2 | CPU A0 pin 20 e A1 pin 19 terminano sulle sole porte A0/A1. I cursori disegnati sono R1→D9, R2→D6, R3→A2, R4→A3, R5→D8, VR1→D4. | La lettura gas/frizione A0/A1 è confermata dall'utente per la scheda reale, ma non è dimostrata da questo schema. Non sostituirla automaticamente con A2/A3: serve rappresentare la scheda effettiva. |
| G3 | CPU VCC pin 16 appartiene a VCC5V; HX711 VSUP/DVDD e potenziometri appartengono a VCC. Non c'è unione fra le due reti. | Nel disegno le periferiche non ricevono alimentazione dalla VCC5V del controller. Un collegamento esterno eventuale deve essere disegnato. |
| G4 | HX711 U1 pin 12 DOUT→DAT, pin 11 PD_SCK→SCK. CPU D2/D3 sono reti diverse e separate. | D2/D3 restano un'ipotesi ereditata dal vecchio firmware, non un collegamento verificato. |
| G5 | I quattro punti elettrici di JP1 si trovano a x=820; i fili arrivano dall'altro lato del corpo del simbolo. Tutti i pin di JP1 risultano isolati. | Il connettore HX711 sembra collegato graficamente ma i fili non terminano sui pin elettrici. Correggere orientamento del simbolo o fili. |
| G6 | ADS1115 U2 è effettivamente presente; AIN0→GAS e AIN1→CLK/JP3. SDA/SCL dell'ADS e D2/D3 della CPU sono reti separate. | Anche il blocco ADS non è collegato al controller. Non è solo una presenza innocua nel nome del file: è un blocco disegnato non coerente con la configurazione A0/A1 diretta. |

Il simbolo CPU è un Pro Micro 5 V. La corrispondenza firmware/bootloader Leonardo va verificata sul dispositivo, non dedotta dal solo ATmega32U4.

Immagini di riscontro: [controller e potenziometri](../hardware/audit_dettagliato/grigia-controller.png), [HX711 e JP1](../hardware/audit_dettagliato/grigia-hx711.png).

## PCB Nano + Leonardo

| ID | Evidenza nel JSON | Conseguenza / intervento richiesto |
|---|---|---|
| N1 | U5 FT232RL pin 17 3V3OUT e U2 AMS1117-3.3 pin 2/4 VOUT sono sulla stessa rete V3.3. | Sono due uscite di regolatori collegate direttamente. Separare l'uscita interna FT232 dalla 3,3 V esterna; non è un ingresso di alimentazione dell'FT232. |
| N2 | USB_32U4 pin 2/11 VBUS e USB_328P pin 2/11 VBUS sono sulla stessa rete VCC5v/VUSB senza componente di isolamento fra loro. | Le due alimentazioni USB sono in parallelo nel disegno. Valutare alimentazione da una sola porta o isolamento/power-OR appropriato; non confondere questa PCB con la dual, che le separa. |
| N3 | Gli ingressi cella HX711 arrivano a J2H; quelli INA333 arrivano a J1I. Senza ponticelli non esiste continuità dalla cella agli ingressi. | La scelta INA333/HX711 nella GUI seleziona la lettura, ma non sostituisce i ponticelli fisici. Documentare esattamente il loro montaggio. |
| N4 | J2H 5-6 unisce AVDD HX711 a E+Rosso. J1I 5-6 unisce VCC5v a E+Rosso; lo stesso può fare J1SA 3-4. | Chiudere contemporaneamente le alimentazioni della cella mette AVDD regolata in parallelo al +5 V. Le sorgenti di eccitazione vanno rese mutuamente esclusive. |
| N5 | J4R unisce direttamente INA333 U7 pin 1 e pin 8, scavalcando R13/R33. | Con jumper chiuso la resistenza di guadagno è cortocircuitata: non è una modalità di guadagno unitario. Va rimossa o riprogettata/documentata la funzione. |
| N6 | TC4420 U1 INPUT è collegato solo al Nano D9; manca una resistenza INPUT→GND. | Durante reset/bootloader il comando non ha uno stato LOW imposto esternamente. R9 da 200k è sui gate MOSFET e non risolve il flottamento dell'ingresso del driver. |
| N7 | Non è disegnato un diodo fra MotorGnd e DC12V. L'unico diodo D2 è sul RESET del Leonardo. | Verificare la protezione del carico induttivo; un'eventuale protezione nel motore esterno non è documentata. La dual include invece D3. |

### Ponticelli della Nano: continuità documentata, non istruzione di montaggio approvata

| Connettore | Coppia | Collegamento quando chiusa |
|---|---|---|
| J2H | 1-2 | A+ cella → R3 → HX711 INA+ |
| J2H | 3-4 | A− cella → R4 → HX711 INA− |
| J2H | 5-6 | AVDD HX711 → E+ cella |
| J1I | 1-2 | A− cella → INA333 VIN− |
| J1I | 3-4 | A+ cella → INA333 VIN+ |
| J1I | 5-6 | +5 V → E+ cella |
| J1SA | 1-2 | A− / Sensore_Aggiuntivo → ADS1115 AIN3 |
| J1SA | 3-4 | +5 V → E+ cella |
| J4R | 1-2 | Cortocircuito tra RG dell'INA333 |

I collegamenti digitali risultano invece coerenti: gas via R20→AIN0; frizione via R19→AIN1; INA333 VOUT→AIN2; I2C Leonardo D2/D3; HX711 DOUT→D4 e PD_SCK→D5; Nano D9/PB1→TC4420.

Immagini: [cella e jumper](../hardware/audit_dettagliato/nano_leonardo-cella.png), [motore e connettori](../hardware/audit_dettagliato/nano_leonardo-motore.png).

## PCB Leonardo + Leonardo

| ID | Evidenza nel JSON | Conseguenza / intervento richiesto |
|---|---|---|
| L1 | Q4 pin 2 E, Q4 pin 3 C, HX711 U10 pin 3 AVDD ed E+Rosso sono tutti sulla rete VCC5v. Restano BASE e partitore R31/R32 collegati come per un regolatore attivo. | Il transistor di regolazione è bypassato e AVDD è forzata al +5 V, mentre il controllo di feedback è ancora presente. Scegliere uno dei due circuiti previsti dal datasheet: regolazione tramite transistor oppure alimentazione analogica esterna con BASE/VFB configurati come prescritto. Non correggibile da firmware. |
| L2 | A− cella, INA333 VIN− e ADS1115 AIN3 sono direttamente sulla stessa rete, comprendente Sensore_Aggiuntivo e Sensore_Aggiuntivo_1. | AIN3 non è un ingresso indipendente per un secondo sensore: legge anche il negativo della cella. Un sensore aggiunto su quella rete interferirebbe con la cella. |
| L3 | R13=500 ohm e R33=10 ohm impostano RG tra circa 10 e 510 ohm. | La regolazione permette teoricamente un guadagno circa 197..10001, oltre il massimo specificato 1000 dell'INA333. Definire il guadagno in base a sensibilità e carico della cella; limitare il minimo RG. Lo stesso intervallo esiste sulla Nano, con il problema aggiuntivo di J4R. |
| L4 | Il testo vicino a RATE parla di un jumper 10/80 SPS, ma RATE è cablato direttamente a VCC5v e non compare quel jumper. | La nota è errata: il circuito disegnato imposta 80 SPS fissi. La stessa nota incongruente compare sugli altri HX711. |

I due +5 V USB sono separati (VCC5v e VCC5v_2), con GND comune. Il comando motore è U3 pin 29 PB5/D9→R22 470 ohm→TC4420 INPUT; R25 1k fornisce il pull-down. D3 1N5822 è disegnato con anodo su MotorGnd e catodo su DC12V. Non ho attribuito queste protezioni alla versione Nano, dove non ci sono.

Immagini: [HX711 e INA333](../hardware/audit_dettagliato/dual_leonardo-cella.png), [motore](../hardware/audit_dettagliato/dual_leonardo-motore.png).

## Connettore BRAKE1: numeri elettrici del simbolo

Valido per le due PCB con ADS1115. La corrispondenza con piazzole del footprint, vista frontale/saldatura e cavo reale non è stata verificata, perché questi sono file schematici.

| Numero pin nel JSON | Rete Nano + Leonardo | Rete dual Leonardo |
|---|---|---|
| 1 | GND | GND |
| 2 | E+ cella, selezionata tramite jumper | E+ cella, collegata a VCC5v |
| 3 | E− / GND | E− / GND |
| 4 | A− / Sensore_Aggiuntivo | A− / Sensore_Aggiuntivo / AIN3 |
| 5 | A+ | A+ |
| 6 | MotorGnd, ritorno commutato del motore | MotorGnd, ritorno commutato del motore |
| 7 | DC12V, positivo motore | DC12V, positivo motore |
| 8 | GND | GND |

MotorGnd non significa massa fissa: è il nodo dei drain, commutato dai MOSFET.

## Conclusioni operative

- Ritiro la precedente valutazione generica secondo cui le due PCB ADS1115 erano completamente coerenti. I pin digitali principali sono coerenti; alimentazione e percorsi analogici richiedono le correzioni descritte.
- Ritiro la precedente presentazione della grigia D9 come configurazione definitivamente allineata. Nel JSON D9 è condiviso con R1; A0/A1 e D2/D3 non sono dimostrati come cablati. Il firmware costruito usa assunzioni non risolte dal disegno.
- Non ho modificato i JSON, non ho acceso motori, non ho caricato firmware e non ho cambiato i binari. Prima del prossimo rilascio occorre scegliere/correggere i circuiti e verificarli contro il PCB reale.
- La ricostruzione completa pin-per-pin, con numeri elettrici e nomi distinti, è in hardware/audit_dettagliato/{grigia,nano_leonardo,dual_leonardo}.{json,md}. Le viste SVG/PNG sono ricostruite dai dati originali, non esportate dall'editor EasyEDA.

## Riferimenti tecnici primari

- [Formato schematico EasyEDA](https://docs.easyeda.com/en/DocumentFormat/2-EasyEDA-Schematic-File-Format/): fili, pin e giunzioni.
- [Convenzioni nomi EasyEDA](https://easyeda.com/forum/topic/Net_naming_conventions-uOHBvN5nh): confronto senza distinzione di maiuscole/minuscole.
- [Datasheet FTDI FT232R](https://ftdichip.com/wp-content/uploads/2020/08/DS_FT232R.pdf): pin 17 del package SSOP-28 è 3V3OUT, uscita del regolatore interno.
- [Datasheet AVIA HX711](https://datasheet.lcsc.com/lcsc/Avia-Semicon-Xiamen-HX711_C43656.pdf): alimentazione analogica, BASE/VFB e RATE.
- [TI INA333](https://www.ti.com/product/INA333) e [datasheet INA333](https://www.ti.com/lit/ds/symlink/ina333.pdf): RG fra pin 1/8, G=1+100k/RG, guadagno specificato fino a 1000.
