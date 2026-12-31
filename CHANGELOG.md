# Changelog

Tutte le modifiche importanti al progetto sono documentate in questo file.
Il formato segue [Keep a Changelog](https://keepachangelog.com/it/1.1.0/) e il progetto usa il [versionamento semantico](https://semver.org/lang/it/).

## [1.0.0] - 2026-12-31

Prima versione pubblica.

### Aggiunto

- **Programmi installati**: inventario da Registro (HKLM/HKCU, 32 e 64 bit) e app Microsoft Store (AppX); ricerca, filtri, ordinamento, dettagli, disinstallazione tramite disinstallatore ufficiale, backup `.reg` della chiave, esportazione CSV/JSON/HTML.
- **Residui di sistema**: scansione generica senza selezionare un programma (voci di disinstallazione orfane, collegamenti interrotti, cartelle dati e di programma rimaste senza programma, chiavi di configurazione orfane) con selezione, backup `.reg` ed eliminazione con doppia conferma.
- **Residui di un programma**: analisi dedicata con esclusione automatica dei programmi ancora installati e delle parole generiche; eliminazione con doppia conferma.
- **Avvio automatico**: voci `Run`/`RunOnce` e cartelle Startup, con disattivazione, riattivazione ed eliminazione.
- **Servizi**: elenco con stato e tipo di avvio, avvio/arresto/riavvio e modifica del tipo di avvio.
- **Attività pianificate**: elenco da `schtasks`, esecuzione, termine ed eliminazione.
- **Processi**: elenco con PID, memoria, sessione e percorso; terminazione con conferma e aggiornamento automatico.
- **Pulizia spazio**: file temporanei, Prefetch, cache Windows Update/Delivery Optimization, log, segnalazione errori, cache IE, cache font, file recenti, Cestino e log di grandi dimensioni; pulizia in background con riepilogo, file in uso saltati, Cestino svuotato tramite API di Windows.
- **Strumenti file**: ricerca file grandi, file duplicati (SHA-256) e cartelle vuote.
- **Snapshot e confronto**: salvataggio dell'inventario e confronto con snapshot precedenti.
- **Backup e ripristino**: gestione dei backup `.reg` con ripristino tramite `reg import`.
- **Impostazioni**: preferenze salvate in `data\settings.ini`.
- **Documentazione integrata**: guida completa in 16 sezioni accessibile dalla barra laterale.
- **CLI in sola lettura**: `list`, `startup`, `services`, `tasks`, `processes`, `junk`, `leftovers`, `snapshot`, `diff`, `version`, `help`.
- **Sito web** in `site/` (GitHub Pages) con sezione donazioni PayPal.
- **Licenza MIT**.
