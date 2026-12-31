# Sicurezza

## Versioni supportate

Sono supportate le versioni `1.x` pubblicate nelle Release.

## Segnalare una vulnerabilità

Non aprire una issue pubblica per problemi di sicurezza. Usare la funzione **"Report a vulnerability"** (segnalazioni private) nella scheda *Security* del repository GitHub, indicando:

- versione di Lellox e di Windows;
- descrizione del problema e possibili conseguenze;
- passi per riprodurlo, se possibile.

## Nota sul funzionamento del programma

Uninstaller Lellox richiede privilegi di amministratore per alcune operazioni (disinstallazione di programmi di sistema, modifica di servizi, chiavi HKLM, attività pianificate) e modifica il sistema solo su azione esplicita dell'utente.

- La CLI è in sola lettura.
- I residui sono sempre proposti e mai eliminati automaticamente.
- Le eliminazioni richiedono una doppia conferma; i file vanno nel Cestino, le chiavi di Registro possono essere salvate in backup `.reg` prima della rimozione.
- Le operazioni rilevanti sono registrate in `data\lellox.log`.

Il software è fornito "così com'è", senza garanzie, secondo la licenza MIT. Fare sempre un backup dei dati importanti prima di operazioni di pulizia o disinstallazione.
