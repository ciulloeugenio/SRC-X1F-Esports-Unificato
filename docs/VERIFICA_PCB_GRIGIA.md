# PCB grigia: collegamenti verificati e correzione 4.0.1

Il riferimento corretto per questa PCB è **PCB_scheda_grigia.json**, ricevuto dalla cartella Downloads dell'utente. Lo schematico grigio analizzato in precedenza non corrisponde a questo PCB e non deve essere usato per assegnare i pin.

SHA256 del PCB: `1de60ce4657a483cf23c7ce3d88fa94ada8b006a73e329832bdb61356b54295a`.

## Collegamenti effettivi

| Funzione | Connettore/piazzola PCB | Controller/modulo | Rete |
|---|---|---|---|
| Segnale gas | GAS pin 2 | CPU pad 20, A0 | A0 |
| Segnale frizione | CLUTCH pin 2 | CPU pad 19, A1 | A1 |
| Dati HX711 | LOADCELL_AMPLIFIER pad 9, DT | CPU pad 8, D2 | D2 |
| Clock HX711 | LOADCELL_AMPLIFIER pad 8, SCK | CPU pad 7, D3 | D3 |
| Comando MOSFET Q1 | Q1 pad 1, gate | CPU pad 24, D10 | D10 |
| Comando MOSFET Q2 | Q2 pad 1, gate | CPU pad 24, D10 | D10 |
| Alimentazione gas/frizione | GAS e CLUTCH pin 3 | CPU pad 16 VCC | VCC |
| Alimentazione modulo HX711 | LOADCELL_AMPLIFIER pad 7 | CPU pad 16 VCC | VCC |
| Massa gas/frizione | GAS/CLUTCH pin 1 e 4 | GND | GND |
| Massa modulo HX711 | LOADCELL_AMPLIFIER pad 10 | GND | GND |

CPU è il footprint Pro Micro 5 V presente nel file. D10 qui corrisponde al numero Arduino, mentre 24 è il numero della piazzola del footprint: non sono due pin alternativi.

D9 collega CPU pad 1 al cursore R1 pad 2: **non comanda i MOSFET**. I MOSFET non condividono il gate con R1 in questo PCB. Il problema era nello schematico precedente.

## Connettore BRAKE della grigia

| Pin nel footprint | Rete | Destinazione |
|---|---|---|
| 1 | GND | Massa |
| 2 | E+ | LOADCELL_AMPLIFIER pad 6, eccitazione positiva cella |
| 3 | E− | LOADCELL_AMPLIFIER pad 5, eccitazione negativa cella |
| 4 | A− | LOADCELL_AMPLIFIER pad 4, segnale negativo cella |
| 5 | A+ | LOADCELL_AMPLIFIER pad 3, segnale positivo cella |
| 6 | GND | Massa |
| 7 | MOTOR12VCC | DC_12V pin 2, positivo motore |
| 8 | MOTORGND | Q1/Q2 pad 2, drain/ritorno motore commutato |

DC_12V pin 1 è GND. MOTORGND non è una massa fissa: è il nodo commutato dai MOSFET. Questi numeri descrivono i pad del footprint nel PCB; l'orientamento del connettore/cavo va riferito alla sua vista meccanica, non dedotto invertendo una tabella.

## Cosa è stato verificato

Sono presenti 16 footprint. Le reti delle piazzole confermano A0/A1, D2/D3 e D10. È stata inoltre ricostruita la continuità geometrica da piste, piazzole e via sui due strati, includendo larghezza del rame e collegamento passante: **15 percorsi verificati**, tutti continui. Non risultano conflitti fra nomi delle reti nelle piste controllate.

Il dettaglio e la sequenza delle piste per ciascun collegamento sono in [continuity.json](../hardware/audit_pcb_grigia/continuity.json). La vista ricostruita delle piste è in [PCB_grigia_collegamenti.png](../hardware/audit_pcb_grigia/PCB_grigia_collegamenti.png).

Questo controllo non include un DRC completo di distanze, fori, termiche e riempimenti GND, né verifica la scheda fisica. Il footprint rappresenta un modulo HX711 esterno e non descrive RATE. L’utente ha confermato che il modulo è configurato a **80 campioni/s (80 Hz)**: questa è la configurazione adottata dal software.

## Modifiche software 4.0.1

- Profilo grigio e firmware incorporato passano da D9 a **D10**; immagine corretta `GrayD10.hex`.
- GUI, menu modello, descrizioni hardware e procedura di caricamento mostrano D10.
- Il controllo iniziale accetta l'identità della grigia D10 e rifiuta il vecchio firmware grigio D9.
- Gas e frizione restano letti da A0/A1; HX711 resta su DT D2/SCK D3.
- HX711 grigio considerato a 80 campioni/s su conferma dell’utente, con scadenza del campione a 100 ms. Non è un filtro o un ritardo aggiunto ai nuovi campioni; è il tempo massimo dopo il quale un campione non aggiornato viene invalidato.
- La precedente release 4.0.0 è conservata in `_OLD/releases/4.0.0`. L'immagine grigia D9 non viene inclusa nel nuovo pacchetto.
- Nessun firmware è stato caricato sulla scheda fisica.

Le osservazioni sulle altre due PCB nel rapporto dei tre schematici restano separate: questo PCB risolve le incongruenze della sola grigia.
