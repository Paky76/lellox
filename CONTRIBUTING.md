# Contribuire a Uninstaller Lellox

Grazie per l'interesse! I contributi di ogni tipo sono benvenuti: segnalazioni di bug, idee, correzioni, traduzioni e miglioramenti al sito.

## Segnalare un bug o proporre un'idea

- Aprire una **Issue** su GitHub descrivendo il problema.
- Per i bug indicare: versione di Windows, versione di Lellox, passi per riprodurre il problema, risultato atteso e risultato ottenuto.
- Per i problemi di sicurezza **non** aprire una issue pubblica: usare le segnalazioni private di GitHub (vedi `SECURITY.md`).
- Non allegare backup `.reg`, log completi o altri file che contengono dati personali.

## Compilare il progetto

Requisiti:

- Windows 10/11
- .NET Framework 4.x (presente di serie; serve `csc.exe`, nessun SDK o NuGet)

```
build.cmd
```

Lo script compila `bin\UninstallerLellox.exe` (GUI) e `bin\UninstallerLellox.Cli.exe` (CLI). Per una build manuale con `csc.exe` fare riferimento a `build.cmd` e al `README.md`.

## Inviare una modifica

1. Creare un fork del repository e un branch dedicato (es. `fix/residui-cartelle`).
2. Limitare la modifica a un problema specifico e verificare che `build.cmd` termini senza errori.
3. Descrivere nella Pull Request cosa cambia e come è stato verificato.
4. Le modifiche all'interfaccia o alla CLI vanno accompagnate dall'aggiornamento di `PagesDocs.cs` (documentazione integrata) e del `README.md`.

## Stile del codice

- C# compatibile con il compilatore di .NET Framework 4.x (`csc.exe`), senza dipendenze esterne.
- Namespace `Lellox`; interfaccia e messaggi in italiano.
- Seguire lo stile dei file esistenti (nomi, struttura delle pagine, helper in `Theme.cs` e `MainForm.cs`).
- Le operazioni lunghe vanno eseguite in background (`BackgroundWorker`), mai sul thread dell'interfaccia.

## Regole di sicurezza e rispetto

- Le funzionalità distruttive devono sempre chiedere conferma, proporre i residui e mai eliminarli automaticamente.
- I file e le cartelle eliminati dall'app vanno nel Cestino (eccezione: la pulizia spazio); le chiavi di Registro vanno eliminate solo dopo conferma e con possibilità di backup `.reg`.
- Non vengono accettati codice, icone, immagini o altri materiali di terze parti senza una licenza compatibile con la MIT.
- Non vengono accettate richieste o contributi finalizzati a generare, distribuire o aggirare licenze, seriali o attivazioni di altri software.

## Licenza dei contributi

Inviando una Pull Request si accetta che il contributo venga distribuito con la licenza MIT del progetto.
