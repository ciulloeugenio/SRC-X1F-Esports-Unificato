# Validazione GUI 4.1.0 e firmware 1.0

Compilati cinque firmware per le tre famiglie e i due ruoli. Test C++ eseguono il codice reale dei tre profili HID e dei due controller motore con periferiche simulate. Test WPF verificano parsing, identità incorporate, rifiuto famiglie/ruoli errati, aggiornamento automatico della tendina da un thread di rilevamento, visualizzazione separata dei controller e impaginazione.

La prova di riconoscimento GUI usa risposte simulate e porte fittizie, senza aprire una COM. Le immagini in artifacts/tests/identity-v1.png, identity-v2.png, identity-v3.png documentano la GUI in queste prove.

Nessun firmware è stato caricato su hardware. Il conteggio finale e gli hash di rilascio sono registrati in release-verification-4.1.0.json e bin/installer-manifest.json al termine delle verifiche.
