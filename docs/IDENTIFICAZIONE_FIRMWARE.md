# Identificazione V1/V2/V3

La famiglia identifica la PCB; il numero dopo il trattino è la versione del firmware, indipendente dalla versione GUI 4.1.0.

| File | Risposta identità |
|---|---|
| GrayD10.hex | `SRC_BOARD:V1-1.0,HID,D10,0` |
| LeonardoNano.hex | `SRC_BOARD:V2-1.0,HID,D0,0` |
| Nano.hex | `SRC_BOARD:V2-1.0,MOTOR,D9,20000` |
| LeonardoDual.hex | `SRC_BOARD:V3-1.0,HID,D0,0` |
| MotorLeonardo.hex | `SRC_BOARD:V3-1.0,MOTOR,D9,20000` |

Per HID il comando binario 0x0E, senza payload, restituisce la stringa ASCII nel payload del protocollo esistente con checksum. Il controller motore risponde alla riga `SRC_BOARD?`. La risposta dichiara famiglia, versione, ruolo, pin motore integrato (0 se assente) e frequenza PWM del controller separato.

La GUI accetta un'identità HID valida prima di richiedere tarature e telemetria. Sospende l'uscita motore e, quando cambia famiglia, interrompe la vecchia sessione motore prima di applicare il profilo rilevato. Aggiorna tendina, controlli specifici della scheda e memoria di riconnessione. La pagina Firmware mostra separatamente identità e porta dei due controller. Non ricava una versione dalla sola scelta nella tendina.

Prima del caricamento il software verifica anche il marcatore famiglia/ruolo nell'immagine incorporata. Il firmware è una dichiarazione del controller: non può riconoscere da solo una PCB su cui sia stata caricata l'immagine della famiglia sbagliata. Per il primo caricamento resta quindi essenziale la scelta manuale corretta.

I firmware precedenti richiedono aggiornamento manuale dalla pagina Firmware. Restano disponibili i precedenti comandi di controllo/protocollo, ma il riconoscimento nuovo richiede l'identità V1/V2/V3. I vecchi messaggi motore sono decodificabili per compatibilità diagnostica; una nuova sessione motore richiede la nuova identità completa.

I test software non costituiscono collaudo USB/bootloader o verifica delle PCB fisiche. Le criticità hardware già documentate restano separate e non sono risolte da questa modifica.
