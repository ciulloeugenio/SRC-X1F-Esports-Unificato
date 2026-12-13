# SRC-X1F 4.3.0 | Verifica delle porte COM

Chiudi la GUI precedente anche dall'area di notifica. Installa la 4.3 oppure estrai lo ZIP e avvia SRC_X1F_ESPORTS.exe. Se usi i firmware 1.0 della 4.1 o 4.2 puoi mantenerli.

1. Collega entrambe le USB della scheda doppia e avvia la GUI con la connessione automatica attiva. Per la scheda grigia basta una USB.
2. Verifica nella pagina Firmware le porte identificate. Su V3 i due Leonardo possono avere lo stesso identificativo USB. In tal caso la GUI cerca prima i pedali HID, poi verifica il ruolo MOTOR sulla seconda porta. Sul Nano attendi almeno 10 secondi per la prima risposta.
3. Controlla che la COM del motore sia diversa da quella dei pedali e sia selezionata in Impostazioni. Chiudi completamente e riapri la GUI senza premere Connetti.
4. Scollega e ricollega il motore. Controlla che la porta torni disponibile e si riconnetta. Il pulsante Disconnetti disattiva la riconnessione automatica.
5. Se manca una porta, confronta le COM di Gestione dispositivi con quelle mostrate dalla GUI e annota modello, versione e ruolo indicati nella pagina Firmware. Chiudi eventuali monitor seriali che occupano la porta.

Verifiche di sviluppo eseguite offline, senza programmazione di schede.
