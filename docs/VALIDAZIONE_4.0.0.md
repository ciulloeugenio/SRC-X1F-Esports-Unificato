> RELEASE SUPERATA: la grigia D9 è stata sostituita da D10 in 4.0.1 sulla base del PCB corretto. Fare riferimento a VALIDAZIONE_4.0.1.md e VERIFICA_PCB_GRIGIA.md.

# Validazione SRC-X1F 4.0.0

Sono stati compilati i quattro firmware: Leonardo HID ADS1115, grigia D9, Nano motore e Leonardo motore. GUI WPF .NET 8 e bridge SimHub compilati senza avvisi. Eseguibile autonomo per Windows x64.

Test automatici: 29 logica pedali, 27 acquisizione ADS e cambio sorgente, 17 Nano motore, 17 Leonardo motore, 11 grigia, 135 integrazione e disposizione GUI. Totale 236 controlli. Sono prodotte 32 immagini di verifica a 1366x720 e 1920x1040 in artifacts/tests. Le prove eseguono il codice firmware tramite simulazioni delle periferiche: non misurano tempi reali, rumore o risposta elettrica.

Nessuna scheda è stata caricata o provata fisicamente. Verificare su banco calibrazione, identità USB, riconnessione bootloader, frequenza PWM, arresto motore, interruzione USB e sensori scollegati per ciascuna PCB prima di usarla.

Le immagini HEX sono incluse nella GUI; manifest.json contiene SHA256. Il caricamento richiede scelta e conferma della porta, identifica il bootloader 32U4 sulla medesima posizione USB e richiede verifica flash di avrdude. Non modifica fuse o bootloader.

La connessione ai pedali richiede il firmware unificato e verifica modello e pin motore: con vecchi firmware usare prima la scheda Firmware. I firmware motore mantengono il protocollo 3.0 compatibile; il Leonardo motore usa una identità diversa dal Nano.
