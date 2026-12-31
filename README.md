# Uninstaller Lellox V1.0

[![Sito ufficiale](https://img.shields.io/badge/sito-GitHub%20Pages-0078D6.svg)](https://paky76.github.io/lellox/)
[![Ultima versione](https://img.shields.io/github/v/release/Paky76/lellox)](https://github.com/Paky76/lellox/releases/latest)

[![Licenza: MIT](https://img.shields.io/badge/licenza-MIT-blue.svg)](LICENSE)
[![Piattaforma: Windows 10/11](https://img.shields.io/badge/piattaforma-Windows%2010%2F11-0078D6.svg)](#requisiti)
[![.NET Framework 4.x](https://img.shields.io/badge/.NET%20Framework-4.x-512BD4.svg)](#requisiti)

Applicazione Windows **originale e open source** (C# / .NET Framework 4.x, WinForms) per gestire programmi installati, avvio automatico, servizi, attività pianificate, processi, spazio su disco, backup del Registro e snapshot dell'inventario.

Il progetto nasce come alternativa indipendente e non riutilizza codice, risorse, driver, icone o marchi di terze parti.

- **Licenza:** [MIT](LICENSE) — gratuita, anche per uso commerciale, con obbligo di mantenere copyright e licenza.
- **Sito ufficiale:** [paky76.github.io/lellox](https://paky76.github.io/lellox/) — funzionalità, screenshot, FAQ e download.
- **Download:** [Release ufficiali](https://github.com/Paky76/lellox/releases/latest).
- **Sostieni il progetto:** [Dona con PayPal](https://www.paypal.com/qrcodes/p2pqrc/VGGGFLEXVA4U2) — le donazioni sono facoltative e il software resta gratuito e open source.

---

## Avvio rapido

- **Download:** scarica il pacchetto ZIP portable dalle [Release](https://github.com/Paky76/lellox/releases/latest), verifica l’hash SHA-256, estrailo e avvia l’eseguibile.
- **GUI:** `UninstallerLellox.exe` nel pacchetto portable (oppure `bin\UninstallerLellox.exe` dopo la compilazione).
- **CLI:** `UninstallerLellox.Cli.exe` (oppure `UninstallerLellox.exe --cli ...`)
- **Ricompilare:** eseguire `build.cmd` (usa `csc.exe` di .NET Framework 4.x, nessun SDK richiesto)

Per le funzioni che modificano il sistema (disinstallazione, servizi, chiavi HKLM, attività pianificate) avviare come **amministratore**. La barra laterale indica il livello di privilegi corrente.

---

## Anteprima

![Programmi installati](site/assets/screenshots/programmi.png)

| Residui di sistema | Pulizia spazio |
| --- | --- |
| ![Residui](site/assets/screenshots/residui.png) | ![Pulizia](site/assets/screenshots/pulizia.png) |

## Funzionalità

### Gestione
| Sezione | Cosa fa |
|---|---|
| **Programmi installati** | Inventario da Registro (HKLM/HKCU, 32/64-bit) e app Microsoft Store (AppX, opzionale). Ricerca, ordinamento (nome, dimensione, data, publisher), filtri per aggiornamenti e componenti di sistema. Dettagli completi, disinstallazione tramite `UninstallString`/MSI (`/I` → `/X`)/`Remove-AppxPackage`, backup della chiave `.reg`, analisi residui, esportazione CSV/JSON/HTML. |
| **Residui di sistema** | Scansione generica senza selezionare un programma: voci di disinstallazione orfane, collegamenti interrotti, cartelle dati/programma rimaste senza programma installato, chiavi di configurazione orfane. Selezione, backup `.reg`, eliminazione con doppia conferma. |
| **Residui** | Finestra dedicata per ogni programma: chiavi di Registro della software house e cartelle/file orfani. Selezione per tipo, backup `.reg` delle chiavi selezionate, eliminazione con doppia conferma (file nel Cestino, chiavi di Registro eliminate definitivamente). |
| **Avvio automatico** | Voci `Run`/`RunOnce` (HKCU, HKLM, Wow6432Node) e cartelle Startup utente/comune. Disattivazione (spostamento in `Run-Disabled` o rinomina `.disabled`), riattivazione, eliminazione, apertura percorso. |
| **Servizi** | Elenco servizi con stato, tipo di avvio, account e descrizione. Avvio, arresto, riavvio e modifica del tipo di avvio (Automatico/Manuale/Disabilitato). |
| **Attività pianificate** | Elenco da `schtasks`: esecuzione immediata, termine, eliminazione, copia percorso. |
| **Processi** | Elenco processi con PID, memoria, stato di risposta, sessione, titolo e percorso. Terminazione con conferma, apertura posizione, aggiornamento automatico opzionale ogni 3 secondi. |

### Ottimizzazione
| Sezione | Cosa fa |
|---|---|
| **Pulizia spazio** | Analisi in background di file temporanei (utente e sistema), Prefetch, cache Windows Update/Delivery Optimization, log di Windows, segnalazione errori (WER), cache IE, cache font, file recenti, Cestino (tutti i dischi fissi) e file di log di grandi dimensioni (esclusi i log che sono database o cache di browser e applicazioni). Selezione individuale, pulizia definitiva in background con riepilogo; i file in uso vengono saltati e segnalati, il Cestino viene svuotato tramite l'API di Windows. |
| **Strumenti file** | Tre schede: **File grandi** (soglia minima in MB configurabile), **File duplicati** (confronto SHA-256 per gruppi, spazio sprecato stimato), **Cartelle vuote** (selezione multipla ed eliminazione nel Cestino). Tutte con scansione in background, apertura posizione e copia percorso. |

### Sicurezza
| Sezione | Cosa fa |
|---|---|
| **Snapshot e confronto** | Salva l'inventario corrente (programmi + app AppX) in `data\snapshots\*.snap`. Confronto con uno snapshot scelto o con l'ultimo per individuare programmi nuovi e rimossi; export delle differenze in CSV. |
| **Backup e ripristino** | Elenco dei backup `.reg` in `data\backups`, ripristino tramite `reg import`, importazione di file `.reg` esterni nella cartella backup, eliminazione nel Cestino. |

### Sistema
| Sezione | Cosa fa |
|---|---|
| **Impostazioni** | Inclusione App Store, visualizzazione aggiornamenti e componenti di sistema, conferma eliminazioni, log, soglia file grandi. Salvate in `data\settings.ini`. |
| **Documentazione** | Pulsante in basso a sinistra nella barra laterale: apre la guida completa a tutte le funzionalità dell'app (pagine, CLI, dati, sicurezza, scorciatoie). |

---

## Interfaccia a riga di comando

La CLI è **in sola lettura**: nessun comando elimina file o chiavi di Registro.

```
UninstallerLellox.exe --cli <comando> [opzioni]
```

| Comando | Descrizione |
|---|---|
| `list [--uwp] [--json] [--out file.csv]` | Elenco programmi installati (testo, JSON o esportazione CSV) |
| `startup` | Voci di avvio automatico |
| `services` | Servizi di Windows |
| `tasks` | Attività pianificate |
| `processes` | Processi in esecuzione |
| `junk` | Analisi dei file eliminabili (senza toccarli) |
| `leftovers "<nome programma>"` | Residui stimati per un programma |
| `leftovers --all` | Scansione generica dei residui, senza selezionare un programma |
| `snapshot [--out file.snap]` | Crea uno snapshot dell'inventario |
| `diff <file.snap>` | Confronta lo stato attuale con uno snapshot |
| `version` | Versione |
| `help` | Guida |

Esempi:

```
UninstallerLellox.Cli.exe list
UninstallerLellox.Cli.exe list --json --out inventario.csv
UninstallerLellox.Cli.exe leftovers "7-Zip 24.09"
UninstallerLellox.Cli.exe leftovers --all
UninstallerLellox.Cli.exe snapshot --out C:\temp\prima.snap
UninstallerLellox.Cli.exe diff C:\temp\prima.snap
```

---

## Sicurezza e comportamento dei dati

- Le **disinstallazioni** delegano al disinstallatore ufficiale del programma; l'app non termina processi di nascosto e non intercetta operazioni kernel-mode.
- I **residui** vengono proposti, mai rimossi automaticamente: l'utente sceglie cosa eliminare e conferma due volte.
- I **file e le cartelle** eliminati dall'app finiscono nel **Cestino** (tranne la pulizia spazio, che elimina definitivamente file temporanei/cache/log selezionati e svuota il Cestino tramite l'API di Windows).
- Le **chiavi di Registro** vengono eliminate definitivamente; per questo è disponibile il backup `.reg` prima della rimozione e il ripristino dalla pagina Backup.
- Le **operazioni rilevanti** sono registrate in `data\lellox.log`.
- La GUI esegue le scansioni lunghe in background e non blocca l'interfaccia.
- L'app non invia dati in rete: tutto resta sul computer.

---

## Struttura del progetto

```
lellox\
├─ build.cmd              compilazione GUI + CLI con csc.exe (.NET Framework 4.x)
├─ AssemblyInfo.cs        metadati dell'eseguibile (titolo, versione, copyright)
├─ Models.cs              modelli dati (programmi, residui, avvio, servizi, ecc.)
├─ Theme.cs               tema grafico, ListView owner-draw, helper e log
├─ FileTools.cs           residui file, pulizia, file grandi, duplicati SHA-256, cartelle vuote
├─ RegistryTools.cs       inventario, disinstallazione, backup/import .reg, residui Registro,
│                         startup, servizi, snapshot/diff, export CSV/HTML/JSON
├─ SystemTools.cs         AppX/UWP, processi, attività pianificate, comandi esterni
├─ LeftoverScanner.cs     scansione generica dei residui di sistema
├─ AppState.cs            cache inventario e impostazioni (data\settings.ini)
├─ MainForm.cs            finestra principale, barra laterale, pagine base
├─ PagesPrograms.cs       pagina Programmi installati
├─ LeftoverForm.cs        finestra Residui
├─ LeftoversPage.cs       pagina Residui di sistema
├─ PagesSystem.cs         Avvio automatico, Servizi, Attività, Processi
├─ PagesTools.cs          Pulizia spazio, Strumenti file, Snapshot, Backup, Impostazioni
├─ PagesDocs.cs           pagina Documentazione
├─ Cli.cs                 interfaccia a riga di comando
├─ site\                  sito web statico (GitHub Pages) con pulsante Donate PayPal
├─ deployment\            modello per futura pubblicazione automatica su GitHub Pages
├─ LICENSE                licenza MIT
├─ CHANGELOG.md           cronologia delle versioni
├─ CONTRIBUTING.md        come contribuire
├─ SECURITY.md            segnalazione di problemi di sicurezza
└─ bin\                   output compilati + cartella data\ (log, backup, snapshot, impostazioni)
```

### Dati generati a runtime

| Percorso | Contenuto |
|---|---|
| `bin\data\settings.ini` | Preferenze |
| `bin\data\lellox.log` | Log operazioni |
| `bin\data\backups\` | Backup `.reg` |
| `bin\data\snapshots\` | Snapshot `.snap` |

---

## Requisiti

- Windows 10/11 (x64 o x86)
- .NET Framework 4.x (presente di serie su Windows 10/11)
- PowerShell per la sezione App Store (AppX)
- `schtasks.exe`, `reg.exe` (componenti standard di Windows)

---

## Contribuire

I contributi sono benvenuti: segnalazioni, correzioni, idee e miglioramenti al sito. Leggi [`CONTRIBUTING.md`](CONTRIBUTING.md) per compilare il progetto e inviare una modifica, e [`SECURITY.md`](SECURITY.md) per segnalare problemi di sicurezza. Le modifiche importanti sono elencate in [`CHANGELOG.md`](CHANGELOG.md).

---

## Licenza

Distribuito con licenza **MIT**: puoi usare, copiare, modificare e ridistribuire il software, anche per scopi commerciali, mantenendo il copyright e la licenza. Il software è fornito "così com'è", senza garanzie di alcun tipo. Vedi il file [`LICENSE`](LICENSE) per il testo completo.

Copyright (c) 2026 Lellox contributors.
