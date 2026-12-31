using System;
using System.Drawing;
using System.Windows.Forms;

namespace Lellox
{
    public class DocumentationPage : PageBase
    {
        private RichTextBox _box;

        private readonly Font _h1 = new Font("Segoe UI", 16F, FontStyle.Bold);
        private readonly Font _h2 = new Font("Segoe UI", 11F, FontStyle.Bold);
        private readonly Font _h3 = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        private readonly Font _body = new Font("Segoe UI", 9.5F, FontStyle.Regular);
        private readonly Font _mono = new Font("Consolas", 9F, FontStyle.Regular);

        public DocumentationPage(MainForm host) : base(host)
        {
            Panel card = MakeCardPanel();
            card.Padding = new Padding(18);

            _box = new RichTextBox();
            _box.Dock = DockStyle.Fill;
            _box.BorderStyle = BorderStyle.None;
            _box.BackColor = Theme.Panel;
            _box.ForeColor = Theme.Text;
            _box.Font = _body;
            _box.ReadOnly = true;
            _box.DetectUrls = false;
            _box.WordWrap = true;
            _box.ShortcutsEnabled = true;

            BuildDocumentation();
            _box.SelectionStart = 0;
            _box.SelectionLength = 0;
            _box.ScrollToCaret();

            card.Controls.Add(_box);
            Controls.Add(card);
        }

        public override string Title { get { return "Documentazione"; } }
        public override string Subtitle { get { return "Guida completa a tutte le funzionalità di Uninstaller Lellox V1.0."; } }

        private void Append(string text, Font font, Color color)
        {
            _box.SelectionStart = _box.TextLength;
            _box.SelectionLength = 0;
            _box.SelectionFont = font;
            _box.SelectionColor = color;
            _box.AppendText(text);
        }

        private void H1(string text)
        {
            Append(text + "\n", _h1, Theme.Text);
            Append("Software originale per la gestione, la pulizia e il controllo del sistema Windows.\n", _body, Theme.Muted);
            Append("Versione 1.0  |  C# / .NET Framework 4.x - WinForms\n", _body, Theme.Muted);
        }

        private void H2(string text)
        {
            Append("\n" + text + "\n", _h2, Theme.AccentDark);
            Append("------------------------------------------------------------------------------------------------\n", _body, Theme.Line);
        }

        private void H3(string text)
        {
            Append(text + "\n", _h3, Theme.Text);
        }

        private void P(string text)
        {
            Append(text + "\n", _body, Theme.Text);
        }

        private void B(string text)
        {
            Append("   \u2022  ", _body, Theme.Accent);
            Append(text + "\n", _body, Theme.Text);
        }

        private void M(string text)
        {
            Append("        " + text + "\n", _mono, Color.FromArgb(55, 65, 81));
        }

        private void Space()
        {
            Append("\n", _body, Theme.Text);
        }

        private void BuildDocumentation()
        {
            _box.Clear();

            H1("Documentazione - Uninstaller Lellox V1.0");

            H2("1. Avvio e interfaccia");
            P("La finestra principale e divisa in tre parti:");
            B("barra laterale sinistra: sezioni GESTIONE, OTTIMIZZAZIONE, SICUREZZA, SISTEMA e, in basso, Documentazione; indica anche il livello di privilegi (amministratore o utente standard).");
            B("area centrale: la pagina selezionata, con barra dei pulsanti, elenco e dettagli.");
            B("barra di stato in basso: messaggi dell'ultima operazione e avanzamento delle attivita in corso.");
            P("Consiglio: avviare come amministratore (clic destro sull'eseguibile, \"Esegui come amministratore\") per disinstallare programmi di sistema, modificare servizi, chiavi HKLM e attivita pianificate.");

            H2("2. Programmi installati");
            P("Mostra tutti i programmi presenti nel Registro di Windows (HKLM e HKCU, viste a 32 e 64 bit) e, se abilitate, le app Microsoft Store (AppX).");
            H3("Filtri e ordinamento");
            B("Cerca: filtra per nome, versione, publisher, cartella o origine.");
            B("App Store (AppX): include le app Microsoft Store tramite PowerShell (Get-AppxPackage).");
            B("Mostra aggiornamenti: include o nasconde gli aggiornamenti di Windows.");
            B("Componenti di sistema: include o nasconde i componenti di sistema.");
            B("Ordina: per nome, dimensione, data di installazione o publisher.");
            H3("Azioni");
            B("Aggiorna (F5): rilegge l'inventario.");
            B("Disinstalla (Ctrl+Delete): avvia il disinstallatore ufficiale del programma. Per gli MSI il comando /I viene convertito in /X; per le app Store si usa Remove-AppxPackage.");
            B("Analizza residui (doppio clic sulla riga): apre la finestra dei residui del programma selezionato.");
            B("Backup chiave: esporta la chiave di Registro del programma in un file .reg.");
            B("Apri cartella: apre la cartella di installazione.");
            B("Copia dettagli / Copia comando di disinstallazione: copia negli appunti.");
            B("Esporta CSV, HTML, JSON: salva l'elenco filtrato in tre formati.");
            P("Il riquadro in basso mostra i dettagli completi: versione, publisher, architettura, data, dimensione stimata, cartella, comandi di disinstallazione, origine e chiave di Registro.");
            P("Menu contestuale (clic destro): stesse azioni principali piu \"Apri posizione eseguibile\" e \"Copia comando di disinstallazione\".");

            H2("3. Residui di sistema (scansione generica)");
            P("La pagina Residui di sistema analizza il computer senza dover selezionare un programma. La scansione parte automaticamente all'apertura e puo essere ripetuta con Analizza residui o interrotta con Interrompi. Cerca:");
            B("voci di disinstallazione orfane: programmi registrati il cui comando di disinstallazione o la cui cartella di installazione non esistono piu;");
            B("collegamenti .lnk interrotti in Start Menu e Desktop, con destinazione inesistente;");
            B("cartelle di menu contenenti solo collegamenti interrotti;");
            B("possibili cartelle dati residue in AppData, LocalAppData e ProgramData senza un programma installato corrispondente;");
            B("possibili cartelle di programma in Program Files, Program Files (x86) e AppData\\Local\\Programs con eseguibili ma senza voce di disinstallazione;");
            B("chiavi HKCU/HKLM\\Software di configurazione senza programma installato, collegate alle cartelle residue trovate.");
            P("Le cartelle e le chiavi che appartengono a programmi ancora installati, le cartelle di sistema e le parole generiche vengono escluse. Le voci trovate sono comunque possibili residui: selezionarle con le caselle e verificarne il contenuto prima di eliminare.");
            B("Seleziona tutto / Deseleziona / Solo Registro / Solo file-cartelle: selezione rapida.");
            B("Backup chiavi selezionate: crea file .reg delle chiavi spuntate.");
            B("Apri percorso (o doppio clic): apre la posizione del file o cartella selezionata.");
            B("Elimina selezionati: doppia conferma. File e cartelle vanno nel Cestino, le chiavi di Registro vengono eliminate definitivamente. Al termine la scansione riparte.");
            P("La stessa analisi e disponibile in sola lettura dalla CLI con: leftovers --all.");
            Space();

            H2("3b. Residui di un singolo programma");
            P("Dopo la disinstallazione, o prima come controllo, l'analisi cerca:");
            B("chiavi di Registro rimaste (HKCU e HKLM, 32/64 bit) riferite al nome o al publisher del programma;");
            B("cartelle e file residui in ProgramData, AppData, Program Files, Start Menu e cartella Temp.");
            H3("Gestione dei residui");
            B("Seleziona tutto / Deseleziona / Solo Registro / Solo file-cartelle: selezione rapida delle caselle.");
            B("Backup chiavi selezionate: crea file .reg nella cartella scelta prima di eliminare.");
            B("Apri percorso: apre la posizione di un file o cartella.");
            B("Elimina selezionati: doppia conferma. I file e le cartelle vanno nel Cestino, le chiavi di Registro vengono eliminate definitivamente.");
            P("Nota: i criteri di ricerca si basano su nome e publisher, quindi alcuni risultati possono essere falsi positivi. Controllare sempre l'elenco prima di eliminare.");
            P("Se il programma risulta ancora installato, l'analisi non parte: i suoi file, i suoi dati e la sua voce nel Registro non sono residui. Disinstallare prima il programma, poi ripetere l'analisi. Le parole generiche (es. Studio, Video, Professional) vengono ignorate per evitare di segnalare cartelle di altri produttori.");

            H2("4. Avvio automatico");
            P("Elenca le voci che partono con Windows: chiavi Run e RunOnce di HKCU e HKLM (inclusa la vista a 32 bit) e le cartelle Startup utente e comune.");
            B("Disattiva: per le voci di Registro la voce viene copiata in Run-Disabled e rimossa dalla chiave attiva; per i collegamenti il file viene rinominato con estensione .disabled.");
            B("Attiva: ripristina una voce disattivata.");
            B("Elimina voce: rimuove la voce (file spostato nel Cestino, valore di Registro eliminato).");
            B("Apri percorso / Copia comando: per individuare l'eseguibile.");

            H2("5. Servizi di Windows");
            P("Elenca i servizi installati con nome visualizzato, nome tecnico, stato, tipo di avvio, account e descrizione.");
            B("Avvia, Arresta, Riavvia: controllo del servizio con attesa fino a 30 secondi.");
            B("Avvio automatico / Avvio manuale / Disabilita: cambia il tipo di avvio nel Registro (Start = 2, 3, 4).");
            B("Cerca e filtro \"Solo in esecuzione\" per trovare rapidamente un servizio.");
            P("Attenzione: arrestare o disabilitare servizi di sistema puo rendere il sistema instabile.");

            H2("6. Attivita pianificate");
            P("Elenca le attivita di Windows Task Scheduler tramite schtasks, con nome, percorso, stato, prossima esecuzione, autore e comando.");
            B("Esegui ora: avvia subito l'attivita.");
            B("Termina: interrompe l'attivita in esecuzione.");
            B("Elimina: cancella definitivamente l'attivita.");
            B("Copia percorso: copia il percorso dell'attivita.");

            H2("7. Processi");
            P("Mostra i processi in esecuzione ordinati per memoria occupata: PID, memoria, stato di risposta, sessione, data di avvio, titolo della finestra e percorso.");
            B("Termina processo: chiude il processo con conferma.");
            B("Apri posizione: apre la cartella dell'eseguibile.");
            B("Copia percorso; filtro per nome, titolo o percorso.");
            B("Aggiorna ogni 3 s: rilettura automatica dell'elenco.");

            H2("8. Pulizia spazio");
            P("Analizza (in background) i file inutili del sistema, con possibilita di interrompere la scansione:");
            B("file temporanei utente (%LOCALAPPDATA%\\Temp) e di sistema (%WINDIR%\\Temp);");
            B("Prefetch, cache di Windows Update e Delivery Optimization, log di Windows;");
            B("segnalazione errori (WER) utente e sistema, cache Internet Explorer, cache font, file recenti;");
            B("Cestino di tutti i dischi fissi;");
            B("file di log di grandi dimensioni (oltre 1 MB) in AppData e LocalAppData, esclusi i log che sono database o cache di browser e applicazioni (profili, IndexedDB, LevelDB, cache).");
            P("Per ogni voce sono mostrati categoria, percorso, numero di file e dimensione. Le caselle permettono di scegliere cosa pulire. \"Pulisci selezionati\" (eseguito in background) elimina definitivamente i file scelti (non passano dal Cestino) dopo una conferma che indica lo spazio recuperabile. Il Cestino viene svuotato tramite l'API di Windows. Al termine viene mostrato un riepilogo e riparte l'analisi.");
            P("I file in uso o non eliminabili vengono saltati e conteggiati come errori nel riepilogo, senza interrompere la pulizia degli altri. Le cartelle di destinazione non vengono rimosse, solo svuotate.");

            H2("9. Strumenti file");
            H3("File grandi");
            P("Cerca nella cartella scelta (predefinita: profilo utente) i file oltre la dimensione minima in MB (predefinita 100, modificabile anche nelle Impostazioni). Elenco ordinato per dimensione, con apertura posizione, copia percorso e spostamento nel Cestino.");
            H3("File duplicati");
            P("Raggruppa i file con lo stesso contenuto verificato con hash SHA-256, mostra dimensione e spazio sprecato. Per evitare elaborazioni lunghe considera solo file di almeno 1 MB.");
            H3("Cartelle vuote");
            P("Elenca le cartelle vuote sotto la cartella scelta. Selezione con caselle, eliminazione nel Cestino delle cartelle selezionate.");

            H2("10. Snapshot e confronto");
            B("Crea snapshot: salva l'inventario attuale (programmi di Registro + app AppX) in data\\snapshots\\snapshot-AAAAMMGG-HHMMSS.snap.");
            B("Confronta con...: sceglie uno snapshot e mostra le differenze rispetto allo stato attuale.");
            B("Confronta con ultimo: usa automaticamente lo snapshot piu recente.");
            B("Le differenze sono classificate come Nuovo (installato dopo lo snapshot) o Rimosso (non piu presente).");
            B("Esporta differenze: salva il confronto in CSV.");

            H2("11. Backup e ripristino");
            P("Raccoglie i backup di Registro in formato .reg creati dall'app (Backup chiave, residui) nella cartella data\\backups.");
            B("Ripristina: importa il file .reg selezionato con reg import (le chiavi esistenti vengono sovrascritte).");
            B("Importa file .reg...: copia un file esterno nella cartella backup.");
            B("Elimina: sposta il backup nel Cestino.");
            P("I backup .reg possono essere applicati anche manualmente con doppio clic o con: reg import \"file.reg\".");

            H2("12. Impostazioni");
            B("Includi app Microsoft Store (AppX): attiva la lettura delle app Store.");
            B("Mostra aggiornamenti / componenti di sistema: filtri predefiniti dell'inventario.");
            B("Chiedi conferma prima di ogni eliminazione.");
            B("Registra le operazioni nel file di log.");
            B("Dimensione minima per la ricerca dei file grandi (MB).");
            P("Le preferenze sono salvate in data\\settings.ini. Sono disponibili anche \"Apri cartella dati\" e \"Apri file di log\".");

            H2("13. Riga di comando (CLI)");
            P("La CLI e in sola lettura: nessun comando elimina file o chiavi di Registro. Usare UninstallerLellox.Cli.exe oppure UninstallerLellox.exe --cli.");
            H3("Comandi");
            M("list [--uwp] [--json] [--out file.csv]   Elenco programmi installati");
            M("startup                                   Voci di avvio automatico");
            M("services                                  Servizi di Windows");
            M("tasks                                     Attivita pianificate");
            M("processes                                 Processi in esecuzione");
            M("junk                                      Analisi dei file inutili (sola lettura)");
            M("leftovers \"<nome programma>\"              Residui stimati di un programma");
            M("leftovers --all                           Scansione generica dei residui (sola lettura)");
            M("snapshot [--out file.snap]                Crea uno snapshot dell'inventario");
            M("diff <file.snap>                          Confronta lo stato attuale con uno snapshot");
            M("version                                   Mostra la versione");
            M("help                                      Mostra la guida");
            H3("Esempi");
            M("UninstallerLellox.Cli.exe list");
            M("UninstallerLellox.Cli.exe list --json --out inventario.json");
            M("UninstallerLellox.Cli.exe list --out inventario.csv");
            M("UninstallerLellox.Cli.exe leftovers \"7-Zip 24.09\"");
            M("UninstallerLellox.Cli.exe snapshot --out C:\\temp\\prima.snap");
            M("UninstallerLellox.Cli.exe diff C:\\temp\\prima.snap");

            H2("14. Dati, sicurezza e log");
            H3("Cartelle e file");
            M("data\\settings.ini      preferenze dell'applicazione");
            M("data\\lellox.log         registro delle operazioni");
            M("data\\backups\\           backup di chiavi di Registro (.reg)");
            M("data\\snapshots\\         snapshot dell'inventario (.snap)");
            H3("Regole di sicurezza");
            B("Le disinstallazioni usano sempre il disinstallatore ufficiale del programma.");
            B("I residui sono sempre proposti e mai eliminati automaticamente; l'eliminazione richiede doppia conferma.");
            B("File e cartelle eliminati dall'app vanno nel Cestino (eccezione: la pulizia spazio elimina definitivamente temp, cache e log selezionati).");
            B("Le chiavi di Registro sono eliminate definitivamente: creare prima un backup .reg.");
            B("Le operazioni principali vengono annotate in data\\lellox.log.");
            B("Le scansioni lunghe (pulizia spazio, file grandi, duplicati, cartelle vuote) girano in background e si possono interrompere.");

            H2("15. Scorciatoie da tastiera (pagina Programmi installati)");
            M("F5              aggiorna l'inventario");
            M("Ctrl+F          porta il cursore nel campo di ricerca");
            M("Ctrl+Delete     avvia la disinstallazione del programma selezionato");

            H2("16. Compilazione e requisiti");
            B("Requisiti: Windows 10/11, .NET Framework 4.x (incluso in Windows), PowerShell per le app Store.");
            B("Per ricompilare eseguire build.cmd nella cartella del progetto: genera bin\\UninstallerLellox.exe e bin\\UninstallerLellox.Cli.exe usando csc.exe di .NET Framework 4.x.");
            B("Strumenti di sistema usati: reg.exe, schtasks.exe, PowerShell (AppX); librerie: System.Windows.Forms, System.Drawing, System.ServiceProcess, Microsoft.VisualBasic.");
        }
    }
}
