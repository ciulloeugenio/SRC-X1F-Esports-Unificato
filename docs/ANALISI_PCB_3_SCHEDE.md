# Analisi dei tre PCB effettivi

## Risultato

Non considero tutti e tre i circuiti completamente corretti. L'assegnazione dei segnali è coerente con il firmware unificato 4.0.1, ma rimangono problemi di progettazione dell'alimentazione e dell'analogica, confermati direttamente sul rame delle due PCB ADS1115. La grigia ha i collegamenti funzionali corretti, con verifiche ancora necessarie sullo stadio MOSFET.

Questa è un'analisi dei PCB ricevuti da Downloads, indipendente dai precedenti schematici. Non sono stati modificati JSON, firmware o GUI, né programmati dispositivi.

## File e dimensioni dell'analisi

| PCB | File | Pad | Tracce rame | Via | SHA256 |
|---|---|---:|---:|---:|---|
| grigia | PCB_scheda_grigia.json | 82 | 67 | 1 | `1de60ce4657a483cf23c7ce3d88fa94ada8b006a73e329832bdb61356b54295a` |
| nano | PCB_Nano+Leonardo.json | 390 | 566 | 76 | `9ad2bfdcc48337b2e664c8b6d6577222b3f0f63b890d591f2dccc494338a1bea` |
| dual | PCB_Leonardo+Leonardo.json | 365 | 584 | 54 | `c4fba57af245f5db97a743c3dddc162d91e7036832e0bb32c5b3c8d17bcf358f` |

I conteggi includono i pad duplicati presenti nel footprint USB-C. Le tracce conteggiate sono sui layer rame, incluse quelle interne ai footprint; non includono serigrafia o contorno.

Sono stati ricostruiti piazzole, piste, via e riempimenti GND salvati nei file. Per tutte e tre le PCB non emergono contatti geometrici tra reti con nomi diversi, reti nominali spezzate tra più gruppi di pad o candidati di distanza inferiore alle regole salvate oltre la tolleranza numerica di 0,02 unità EasyEDA (circa 0,005 mm). Questo è uno screening geometrico: non sostituisce DRC nativo, rifacimento dei piani, verifica footprint e collaudo.

**Importante:** un collegamento elettricamente sbagliato può essere intenzionalmente assegnato allo stesso nome di rete. In quel caso il routing può essere continuo e privo di corti accidentali, ma il circuito resta da correggere. È il caso delle alimentazioni segnalate sotto.

## 1. Grigia

### Collegamenti confermati nel rame

| Segnale | Collegamento |
|---|---|
| Gas | GAS.2 → CPU.20 = A0 |
| Frizione | CLUTCH.2 → CPU.19 = A1 |
| HX711 DT | LOADCELL_AMPLIFIER.9 → CPU.8 = D2 |
| HX711 SCK | LOADCELL_AMPLIFIER.8 → CPU.7 = D3 |
| Gate Q1/Q2 | Q1.1 / Q2.1 → CPU.24 = D10 |
| D9 | CPU.1 → cursore R1.2, separato dai gate |
| Sensori | GAS/CLUTCH pin 3 → VCC; pin 1/4 → GND |
| Cella | BRAKE.2 E+, .3 E−, .4 A−, .5 A+ → modulo HX711 |
| Motore | BRAKE.7 positivo 12 V; BRAKE.8 ritorno commutato dai MOSFET |

Il modulo HX711 lavora a 80 Hz come confermato dall'utente. RATE non è una connessione esterna del footprint; il PCB non consente di vedere la configurazione interna del modulo.

### Punti da verificare/correggere

- **G1 — Gate senza stato di riposo imposto:** D10 è collegato direttamente ai due gate, senza una resistenza gate-source che li mantenga bassi durante reset, bootloader o USB assente. La gestione firmware dopo l'avvio non sostituisce il pull-down hardware.
- **G2 — Comando a 5 V di IRF3205PBF:** la bassa RDS(on) del componente è garantita a VGS=10 V, non a 5 V. Non significa che il motore non possa funzionare; significa che conduzione, riscaldamento e tempi di commutazione vanno verificati al carico reale. Una revisione dovrebbe prevedere MOSFET specificati per il pilotaggio disponibile o un driver appropriato, oltre alla gestione del gate.
- **G3 — Protezione induttiva non presente nel PCB:** non sono presenti diodo di ricircolo o clamp dedicato tra ritorno motore e +12 V. Va verificato se la protezione è già nel motore/cablaggio; altrimenti va aggiunta e dimensionata per quel motore.

Non ci sono nel PCB i conflitti D9/R1/gate o i collegamenti A0/A1 incompleti dello schematico errato. Non attribuisco tali errori a questa scheda.

**Valutazione grigia:** assegnazione pin e continuità corrette; stadio di potenza non validabile completamente senza corrente motore, protezioni esterne e prova termica/oscilloscopio.

## 2. Nano + Leonardo

### Collegamenti funzionali confermati

Gas GAS1.3→R20→ADS1115 U6 AIN0; frizione CLUTCH1.3→R19→AIN1; INA333 U7.6→AIN2; I2C Leonardo D2/D3; HX711 DT D4 e SCK D5; Nano D9/PB1→TC4420 INPUT. RATE HX711 è sul +5 V. UART FT232/Nano passa attraverso R5/R6; DTR passa da C36 al reset.

### Problemi e condizioni di funzionamento

| ID | Evidenza direttamente sul PCB | Valutazione e intervento |
|---|---|---|
| N1 | U2 AMS1117 VOUT pad 2/4 e U5 FT232RL 3V3OUT pad 17 sono continui sulla rete V3.3. | Due uscite di regolatori in parallelo: separare l'uscita interna FT232 dalla sorgente 3,3 V esterna secondo il datasheet. 3V3OUT non è un ingresso. |
| N2 | VBUS pad 2/11 di USB_32U4 e USB_328P sono sulla stessa rete VCC5V e collegati dal rame. | Le due porte possono alimentarsi reciprocamente. Prevedere una sola sorgente oppure isolamento/power-OR; non dichiarare corretto il doppio ingresso USB senza questa scelta progettuale. |
| N3 | J4R.1 è continuo con U7.8; J4R.2 con U7.1. | Se J4R è chiuso, cortocircuita RG dell'INA333, escludendo R13/R33. Non è un bypass per guadagno 1: va evitata o riprogettata questa configurazione. |
| N4 | R13=500 ohm e R33=10 ohm costituiscono RG regolabile circa 10..510 ohm. | Il guadagno teorico può andare da circa 197 a 10001, oltre il massimo specificato 1000. Definire un intervallo compatibile con la cella e limitare la resistenza minima. La posizione del trimmer montato non è nota dal JSON. |
| N5 | Cella e INA333/HX711 sono separati da J1I e J2H; la selezione nella GUI non li collega fisicamente. | Occorre un montaggio dei ponticelli documentato. Chiudere J2H 5-6 insieme a J1I 5-6 o J1SA 3-4 collega AVDD HX711 al +5 V. Non montare indiscriminatamente tutti i ponti. |
| N6 | TC4420 INPUT è sulla sola rete Nano D9/MOTORE, senza pull-down a GND. | Il comando può restare flottante prima dell'avvio del firmware. R9 da 200k è sui gate dei MOSFET e non risolve il flottamento dell'ingresso del driver. |
| N7 | Non è presente un diodo fra MOTORGND e DC12V; D2 è il diodo sul reset del Leonardo. | Verificare/aggiungere protezione per il motore induttivo se non già presente fuori dalla PCB. |

I jumper consentono modalità alternative, ma dal file PCB non si può sapere quali siano effettivamente chiusi sulla scheda montata.

**Valutazione Nano + Leonardo:** non la considero una revisione completamente corretta prima di risolvere N1/N2 e definire analogica, jumper e protezioni.

## 3. Leonardo + Leonardo

### Collegamenti funzionali confermati

Stessi ingressi gas/frizione/HX711 del controller HID. INA333→ADS1115 U5 AIN2. Il controller motore U3 usa PB5/D9→R22 470 ohm→TC4420 INPUT, con R25 1k a GND. Il +5 V di USB_HID è separato da quello di USB_MOTOR; la massa è comune. D3 1N5822 collega anodo a MOTORGND e catodo a DC12V: la topologia del ricircolo è presente. La sua adeguatezza in corrente richiede i dati del motore.

### Problemi e condizioni di funzionamento

| ID | Evidenza direttamente sul PCB | Valutazione e intervento |
|---|---|---|
| L1 | Q4.2 emettitore, Q4.3 collettore e U10.3 AVDD sono continui sul +5 V; Q4.1 resta su BASE e R31/R32 restano su VFB. | La regolazione analogica HX711 è bypassata, ma il controllo di regolazione è ancora collegato. Il chip può utilizzare un'alimentazione analogica esterna, però il circuito deve seguire quella configurazione: BASE non collegato e VFB ad AGND, oppure ripristinare una vera alimentazione regolata separata. Non è un cortocircuito 5 V–GND, ma un circuito da rendere coerente. |
| L2 | ADS1115 U5.7 AIN3, BRAKE1.4 A− e INA333 U7.2 VIN− sono sullo stesso nodo. | AIN3 non è disponibile come ingresso indipendente per un sensore aggiuntivo: un altro segnale su quel nodo interferisce con il negativo della cella. Se questo collegamento è intenzionale, documentarlo; altrimenti separarlo. |
| L3 | Stessi R13=500 ohm e R33=10 ohm della Nano. | Anche qui è possibile regolare un guadagno oltre il massimo specificato dell'INA333. Non c'è il jumper J4R, ma resta il problema del limite minimo di RG. |

La differenza rispetto alla Nano è reale: qui i due VBUS sono separati e sono presenti pull-down dell'ingresso driver e diodo di ricircolo. Non ho esteso questi risultati alla Nano.

**Valutazione doppio Leonardo:** routing e separazione delle USB migliori, ma alimentazione HX711 e regolazione guadagno richiedono revisione; AIN3 va chiarito.

## Connettori: non scambiare le tre PCB

| Collegamento | Grigia | Nano + Leonardo | Leonardo + Leonardo |
|---|---|---|---|
| GAS/CLUTCH segnale | pin 2 | pin 3 | pin 3 |
| GAS/CLUTCH VCC | pin 3 | pin 2 | pin 2 |
| GAS/CLUTCH GND | pin 1 e 4 | pin 1 e 4 | pin 1 e 4 |
| BRAKE positivo motore | pin 7 | pin 7 | pin 7 |
| BRAKE ritorno motore | pin 8 | pin 6 | pin 6 |
| BRAKE E+ cella | pin 2 | pin 2, tramite jumper | pin 2, +5 V |
| BRAKE E− cella | pin 3 | pin 3 | pin 3 |
| BRAKE A− cella | pin 4 | pin 4 | pin 4 |
| BRAKE A+ cella | pin 5 | pin 5 | pin 5 |

Sono i numeri dei pad nei footprint, non un'indicazione di orientamento lato saldatura/fronte. Verificare il connettore e il cavo reali prima di interscambiarli. I pad aggiuntivi di massa BRAKE sono 1/6 sulla grigia e 1/8 sulle due ADS1115.

## Limiti, prove e dati mancanti

- Lo screening usa le geometrie e i piani GND salvati nel JSON, non ricalcola i piani nell'editor. Non sono stati verificati contorno/fori/keepout con DRC nativo, impedenza USB, stackup, spessore del rame e fabbricazione.
- Le piste motore sono larghe almeno 2,2 mm nella grigia e 1,2 mm nelle due altre PCB. La corrente ammissibile non è certificabile senza spessore rame, temperatura e corrente di avvio/stallo del motore.
- Valori e componenti sono quelli dichiarati nei footprint; montaggio effettivo, componenti non popolati, ponticelli e protezioni esterne non sono visibili nel file.
- I pad centrali 45 dei 32U4 sono isolati su reti dedicate nei file. Va verificata la destinazione del pad esposto con il package reale; non li ho classificati come guasto certo senza la verifica di package/assemblaggio.
- Le conclusioni sul guadagno sono conseguenze della formula del datasheet, non misure di saturazione su questa scheda.
- Non sono state eseguite accensioni, flash o misure elettriche.

## Evidenze ripetibili

Inventari con tutti i pad e net: `hardware/revisione_3_pcb/*-inventory.json`. Continuità geometrica e verifiche mirate: `*-copper.json`; riepilogo: `summary.json`. Ogni file contiene SHA256 del PCB sorgente. Le copie dei tre JSON sono salvate nella medesima cartella senza modifiche.

Viste ricostruite dalle geometrie:

- [Grigia](../hardware/revisione_3_pcb/grigia-full.png)
- [Nano + Leonardo](../hardware/revisione_3_pcb/nano-full.png) e [collegamento 3,3 V](../hardware/revisione_3_pcb/nano-3v3.png)
- [Leonardo + Leonardo](../hardware/revisione_3_pcb/dual-full.png) e [alimentazione HX711](../hardware/revisione_3_pcb/dual-hx711.png)

Le viste sono ricostruzioni semplificate per ispezione, non file di produzione o nuove versioni del PCB. I piani GND sono inclusi nel calcolo di continuità ma omessi nelle immagini per leggibilità.

## Datasheet e specifiche usati per interpretare i collegamenti

- [FTDI FT232R](https://ftdichip.com/wp-content/uploads/2020/08/DS_FT232R.pdf): 3V3OUT del package SSOP-28 è un'uscita del regolatore interno.
- [TI INA333](https://www.ti.com/product/INA333): guadagno specificato 1..1000 e formula G=1+100k/RG.
- [AVIA HX711](https://datasheet.lcsc.com/lcsc/Avia-Semicon-Xiamen-HX711_C43656.pdf): modalità con/senza regolatore analogico, BASE e VFB.
- [Infineon IRF3205](https://www.infineon.com/assets/row/public/documents/24/49/infineon-irf3205-datasheet-en.pdf): RDS(on) specificata a VGS=10 V; la tensione di soglia non equivale alla completa conduzione.
- [Formato PCB EasyEDA](https://docs.easyeda.com/en/DocumentFormat/3-EasyEDA-PCB-File-Format/): campi di pad, tracce, via e layer.
