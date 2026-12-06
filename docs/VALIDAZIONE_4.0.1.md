# Validazione 4.0.1

Correzione grigia D10 verificata nel PCB corretto. Quattro firmware compilati (GrayD10, Leonardo ADS, Nano motore e Leonardo motore), GUI WPF .NET 8 e bridge SimHub. I firmware motore restano compatibili con il protocollo 3.0.

Test previsti per questa release: 29 logica pedali, 27 acquisizione ADS/cambio sorgente, 17 Nano, 17 Leonardo motore, 14 grigia (inclusi D10 e scadenza HX711), 137 integrazione/layout GUI (incluso rifiuto del vecchio firmware D9). Totale 241. Risultato finale registrato in release-verification-4.0.1.json dopo l'esecuzione.

Verifica PCB separata: 15 percorsi di rame continui da piste, piazzole e via. Non è un DRC completo né una prova fisica. HX711 grigio a 80 campioni/s, configurazione confermata dall’utente; scadenza campione a 100 ms.

Nessun dispositivo è stato caricato o acceso durante i test. Le osservazioni hardware sulle altre due PCB restano documentate nel rapporto separato.
