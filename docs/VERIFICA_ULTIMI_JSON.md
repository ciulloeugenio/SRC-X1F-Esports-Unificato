> SUPERATO: questo rapporto contiene conclusioni incomplete. Fare riferimento a [Revisione completa dei tre schematici](REVISIONE_SCHEMATICI_3_PCB.md).

# Ricontrollo degli ultimi tre JSON

File esaminati direttamente dalla cartella principale dopo il nuovo invio:

- `SCH_Pedaliera_SchedaGrigia2026-10-26.json` — SHA256 `ef9749680b64cc524967829a7c3bb2a33ea0eae1e64a242e43f83b04dd0fcd6c`.
- `SCH_SRC_Pedaliera_con_Software_Nano+Leonardo_2026-10-26.json` — SHA256 `c5a00215608e48f80194916f996a1b09bc394e024a6ad54785445c798a6d8132`.
- `SCH_SRC_Pedaliera_con_Software_Dual_Leonardo_2026-10-26.json` — SHA256 `6a8f5f26150166eab1b36f9c09401f400fcb327353eda4d620379a3853a4e331`.

I file JSON differiscono dai precedenti. Il confronto separato della geometria dei fili, delle coordinate e dei nomi delle etichette/porte restituisce però uguaglianza in tutti e tre i casi. Non sono quindi emerse modifiche dei collegamenti che richiedano nuovi firmware.

## Nano + Leonardo

Confermati ADS1115 AIN0 gas, AIN1 frizione, AIN2 INA333; HX711 DOUT su D4 e PD_SCK su D5; motore Nano D9/PB1/OC1A verso TC4420. Coerente con il firmware unificato.

## Leonardo + Leonardo

Confermati gli stessi ingressi del controller HID; sul controller motore D9/PB5/OC1A verso R22 e TC4420. Coerente con il firmware unificato.

## Scheda grigia

Nel file nuovo restano Pro Micro 5 V, motore D9 verso Q1/Q2 e ADS1115 U2 con reti GAS/CLK su AIN0/AIN1. Le reti A0/A1 del Pro Micro non sono unite a quei connettori. HX711 DOUT appartiene a DAT e PD_SCK a SCK; queste reti non risultano unite a D2/D3.

La configurazione software A0/A1 diretti è quella confermata dall'utente; i pin HX711 D2/D3 sono ereditati dal firmware precedente. Questo nuovo JSON non consente ancora di certificarli come collegamenti effettivamente disegnati. Non è stata cambiata la configurazione software sulla base di dati contraddittori.

La ricostruzione completa delle reti degli ultimi file è in `hardware/net-audit-new.txt`. Il controllo riguarda i dati schematici e non costituisce verifica elettrica della PCB fisica.
