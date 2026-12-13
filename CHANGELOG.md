# GUI 4.3.0 / firmware 1.0 invariato

- Riconoscimento dei due Leonardo con lo stesso VID/PID 2371:8067 tramite ruolo dichiarato dal firmware.
- Ricerca COM tramite DeviceID Windows e inventario Plug and Play, con aggiornamento degli elenchi e ordinamento numerico.
- Prove simulate di riavvio e scambio delle COM tra pedali e motore.

# GUI 4.2.0 / firmware 1.0 invariato

- Potenza del test manuale conservata al riavvio e recupero dei profili validi.
- Selezione della COM memorizzata e ricerca separata per HID e motore V3.
- Scrittura automatica in EEPROM dopo 1,5 secondi senza modifiche e conferma delle regolazioni.
- Procedura per il collaudo con hardware in docs/VERIFICA_4.2.0.md.

# GUI 4.1.0 / firmware V1-1.0, V2-1.0, V3-1.0

- Identità firmware esplicita con famiglia, ruolo HID/MOTOR, versione e pin motore.
- Riconoscimento automatico del controller HID e sincronizzazione della tendina.
- Identità/versione/porta distinte per pedali e vibrazione; rifiuto del controller motore di altra famiglia.
- Firmware HID V2 e V3 separati, con controllo famiglia/ruolo prima del caricamento.
- Conservata selezione manuale per primo caricamento e firmware precedenti.
- Collegamenti e acquisizione pedali invariati: grigia D10 e HX711 a 80 Hz.

# 4.0.1

- Verifica del PCB grigio corretto: gas A0, frizione A1, HX711 DT D2/SCK D3, MOSFET D10.
- Corretto firmware grigio, risorse GUI e caricamento: GrayD10.hex sostituisce GrayD9.hex.
- GUI rifiuta l'identità del vecchio firmware grigio D9.
- HX711 grigio a 80 campioni/s come confermato dall’utente; scadenza campione a 100 ms.
- Verificati 15 percorsi di rame del PCB; aggiornati documentazione e test.

# 4.0.0

- GUI unica e selettore persistente Grigia / Nano + Leonardo / Leonardo + Leonardo.
- Firmware pedali unico con due profili di acquisizione; motore grigia D9 e ADC A0/A1 a 10 bit.
- Firmware motore unico per Nano e Leonardo: correzione PB1/PB5 e identità seriale separata.
- Selezione e controlli di caricamento coerenti con MCU e ruolo; verifica modello prima della connessione HID.
- Arresto motore durante il cambio modello; riconnessione e memoria porte separate per modello.
- Test firmware e GUI estesi alle tre configurazioni; eseguibile autonomo e installer unificati.
- Conservate le limitazioni documentali del JSON grigio; nessuna prova hardware dichiarata.
