# SRC-X1F 4.2.0 | Verifica sul PC della pedaliera

Chiudi la versione precedente anche dall'area di notifica. Usa il setup oppure estrai lo ZIP e avvia SRC_X1F_ESPORTS.exe. I firmware 1.0 della 4.1 sono invariati. Prima di modificare la taratura, esporta il profilo attuale.

1. In ABS e Bloccaggio ruote imposta il test manuale al 40%, ABS al 44% e bloccaggio al 58%. Esci completamente e riapri lo stesso gioco. Verifica tutti e tre i valori. Il test manuale è comune ai giochi.
2. Sulle schede doppie lascia attiva la connessione automatica. Se necessario connetti il motore una volta. Riapri la GUI e verifica porta e identità MOTOR senza premere Connetti. Sul Nano attendi almeno 10 secondi. Il pulsante Disconnetti disattiva la riconnessione. Ripeti dopo aver scollegato e ricollegato la USB.
3. Con la sorgente freno corretta modifica una zona morta e attendi la conferma EEPROM prima di togliere alimentazione. Dopo il riavvio della scheda verifica MIN, MAX, curve e zona morta. Ripristina la zona morta originale e attendi la conferma. INA333 e HX711 hanno tarature distinte.

Le impostazioni e le porte sono locali all'utente Windows. La taratura confermata risiede sulla pedaliera. Anche il caricamento di un profilo sulla scheda connessa comporta il salvataggio automatico.
