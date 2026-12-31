using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Lellox
{
    public static class CliProgram
    {
        public static int Main(string[] args)
        {
            return Run(args);
        }

        public static int Run(string[] args)
        {
            try { return Execute(args); }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Errore: " + ex.Message);
                return 1;
            }
        }

        private static int Execute(string[] args)
        {
            string cmd = args.Length > 0 ? args[0].ToLowerInvariant() : "help";
            List<string> rest = args.Skip(1).ToList();
            string opt = GetOption(rest, "--out");
            bool json = rest.Contains("--json");
            bool uwp = rest.Contains("--uwp");

            switch (cmd)
            {
                case "list":
                    {
                        List<InstalledApp> apps = RegistryTools.GetInstalledPrograms();
                        if (uwp)
                        {
                            try { apps.AddRange(UwpTools.GetUwpApps()); } catch { }
                            apps = apps.OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase).ToList();
                        }
                        if (json) { PrintJson(apps); return 0; }
                        if (opt != null)
                        {
                            RegistryTools.ExportCsv(apps, opt);
                            Console.WriteLine("Esportate " + apps.Count + " voci in " + opt);
                            return 0;
                        }
                        Console.WriteLine("Nome\tVersione\tPublisher\tArch.\tDimensione\tOrigine");
                        foreach (InstalledApp a in apps)
                            Console.WriteLine(string.Join("\t", new string[] { a.Name, a.Version, a.Publisher, a.Architecture, a.SizeDisplay, a.SourceDisplay }));
                        Console.WriteLine();
                        Console.WriteLine("Totale: " + apps.Count + " programmi");
                        return 0;
                    }
                case "startup":
                    {
                        List<StartupEntry> list = RegistryTools.GetStartupEntries();
                        Console.WriteLine("Nome\tStato\tOrigine\tComando");
                        foreach (StartupEntry e in list)
                            Console.WriteLine(string.Join("\t", new string[] { e.Name, e.StateDisplay, e.Location, e.Command }));
                        Console.WriteLine();
                        Console.WriteLine("Totale: " + list.Count + " voci");
                        return 0;
                    }
                case "services":
                    {
                        List<ServiceEntry> list = RegistryTools.GetServices();
                        Console.WriteLine("Nome\tServizio\tStato\tTipo avvio\tAccount");
                        foreach (ServiceEntry s in list)
                            Console.WriteLine(string.Join("\t", new string[] { s.DisplayName, s.Name, s.Status, s.StartType, s.Account }));
                        Console.WriteLine();
                        Console.WriteLine("Totale: " + list.Count + " servizi");
                        return 0;
                    }
                case "tasks":
                    {
                        string err;
                        List<TaskEntry> list = TaskTools.GetTasks(out err);
                        Console.WriteLine("Nome\tPercorso\tStato\tProssima esecuzione");
                        foreach (TaskEntry t in list)
                            Console.WriteLine(string.Join("\t", new string[] { t.Name, t.Path, t.Status, t.NextRun }));
                        Console.WriteLine();
                        Console.WriteLine("Totale: " + list.Count + " attivita" + (err.Length > 0 ? " (" + err + ")" : ""));
                        return 0;
                    }
                case "processes":
                    {
                        List<ProcessRow> list = ProcessTools.GetProcesses();
                        Console.WriteLine("Nome\tPID\tMemoria\tStato\tPercorso");
                        foreach (ProcessRow p in list)
                            Console.WriteLine(string.Join("\t", new string[] { p.Name, p.Pid.ToString(), p.MemoryDisplay, p.StateDisplay, p.Path }));
                        Console.WriteLine();
                        Console.WriteLine("Totale: " + list.Count + " processi");
                        return 0;
                    }
                case "junk":
                    {
                        Console.WriteLine("Analisi in corso...");
                        List<JunkItem> items = FileTools.ScanJunk(null);
                        long total = 0;
                        Console.WriteLine("Categoria\tFile\tDimensione\tPercorso");
                        foreach (JunkItem j in items)
                        {
                            total += j.SizeBytes;
                            Console.WriteLine(string.Join("\t", new string[] { j.Category, j.FileCount.ToString(), j.SizeDisplay, j.Path }));
                        }
                        Console.WriteLine();
                        Console.WriteLine("Spazio recuperabile: " + Util.FormatBytes(total));
                        return 0;
                    }
                case "snapshot":
                    {
                        string file = opt ?? Path.Combine(Util.GetDataDir(), "snapshots", "snapshot-" + Util.Timestamp() + ".snap");
                        List<SnapshotEntry> snap = RegistryTools.TakeSnapshot();
                        RegistryTools.SaveSnapshot(snap, file);
                        Console.WriteLine("Snapshot creato: " + file + " (" + snap.Count + " voci)");
                        return 0;
                    }
                case "diff":
                    {
                        if (rest.Count == 0) { Console.Error.WriteLine("Uso: --cli diff <snapshot.snap>"); return 2; }
                        string file = rest[0];
                        List<SnapshotEntry> oldSnap = RegistryTools.LoadSnapshot(file);
                        List<DiffEntry> diff = RegistryTools.Diff(oldSnap, RegistryTools.TakeSnapshot());
                        Console.WriteLine("Modifica\tNome\tVersione\tPublisher");
                        foreach (DiffEntry d in diff)
                            Console.WriteLine(string.Join("\t", new string[] { d.Change, d.Name, d.Version, d.Publisher }));
                        Console.WriteLine();
                        Console.WriteLine("Totale differenze: " + diff.Count);
                        return 0;
                    }
                case "leftovers":
                    {
                        if (rest.Count > 0 && (rest[0] == "--all" || rest[0] == "-a"))
                        {
                            Console.WriteLine("Scansione generica dei residui in corso...");
                            List<LeftoverItem> all = LeftoverScanner.ScanGeneric(null);
                            Console.WriteLine("Tipo\tDimensione\tPercorso\tDettagli");
                            foreach (LeftoverItem i in all)
                                Console.WriteLine(string.Join("\t", new string[] { i.Kind, i.SizeDisplay, i.Path, i.Details }));
                            Console.WriteLine();
                            Console.WriteLine("Totale: " + all.Count + " possibili residui (nessuna eliminazione eseguita)");
                            return 0;
                        }
                        if (rest.Count == 0) { Console.Error.WriteLine("Uso: --cli leftovers \"<nome programma>\"   oppure   --cli leftovers --all"); return 2; }
                        string name = rest[0];
                        InstalledApp app = RegistryTools.GetInstalledPrograms()
                            .FirstOrDefault(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));
                        if (app == null) { Console.Error.WriteLine("Programma non trovato: " + name); return 3; }
                        if (RegistryTools.IsStillInstalled(app))
                        {
                            Console.WriteLine("Il programma \"" + app.Name + "\" risulta ancora installato: i suoi file, i suoi dati e la sua voce nel Registro non sono residui.");
                            Console.WriteLine("Eseguire prima la disinstallazione, poi ripetere l'analisi.");
                            return 0;
                        }
                        List<LeftoverItem> items = FileTools.Merge(RegistryTools.FindLeftovers(app), FileTools.FindFileLeftovers(app));
                        Console.WriteLine("Tipo\tDimensione\tPercorso");
                        foreach (LeftoverItem i in items)
                            Console.WriteLine(string.Join("\t", new string[] { i.Kind, i.SizeDisplay, i.Path }));
                        Console.WriteLine();
                        Console.WriteLine("Totale: " + items.Count + " elementi (nessuna eliminazione eseguita)");
                        return 0;
                    }
                case "version":
                case "--version":
                case "-v":
                    Console.WriteLine("Uninstaller Lellox V1.0");
                    return 0;
                case "help":
                case "--help":
                case "-h":
                default:
                    PrintHelp();
                    return 0;
            }
        }

        private static string GetOption(List<string> args, string name)
        {
            int i = args.IndexOf(name);
            if (i >= 0 && i + 1 < args.Count) return args[i + 1];
            return null;
        }

        private static void PrintJson(List<InstalledApp> apps)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("[\n");
            for (int i = 0; i < apps.Count; i++)
            {
                InstalledApp a = apps[i];
                sb.Append("  {\"name\":").Append(J(a.Name))
                  .Append(",\"version\":").Append(J(a.Version))
                  .Append(",\"publisher\":").Append(J(a.Publisher))
                  .Append(",\"architecture\":").Append(J(a.Architecture))
                  .Append(",\"installDate\":").Append(J(a.InstallDate))
                  .Append(",\"sizeKB\":").Append(a.EstimatedSizeKB)
                  .Append(",\"installLocation\":").Append(J(a.InstallLocation))
                  .Append(",\"uninstallString\":").Append(J(a.UninstallString))
                  .Append(",\"source\":").Append(J(a.SourceDisplay))
                  .Append("}");
                if (i < apps.Count - 1) sb.Append(',');
                sb.Append('\n');
            }
            sb.Append("]\n");
            Console.OutputEncoding = Encoding.UTF8;
            Console.Write(sb.ToString());
        }

        private static string J(string s)
        {
            if (s == null) return "null";
            StringBuilder sb = new StringBuilder("\"");
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }

        private static void PrintHelp()
        {
            Console.WriteLine("Uninstaller Lellox V1.0 - interfaccia a riga di comando");
            Console.WriteLine();
            Console.WriteLine("Uso: UninstallerLellox.exe --cli <comando> [opzioni]");
            Console.WriteLine();
            Console.WriteLine("Comandi:");
            Console.WriteLine("  list [--uwp] [--json] [--out file.csv]   Elenco dei programmi installati");
            Console.WriteLine("  startup                                   Voci di avvio automatico");
            Console.WriteLine("  services                                  Servizi di Windows");
            Console.WriteLine("  tasks                                     Attivita pianificate");
            Console.WriteLine("  processes                                 Processi in esecuzione");
            Console.WriteLine("  junk                                      Analisi dei file inutili (sola lettura)");
            Console.WriteLine("  leftovers \"<nome>\"                        Residui di un programma (sola lettura)");
            Console.WriteLine("  leftovers --all                           Scansione generica dei residui (sola lettura)");
            Console.WriteLine("  snapshot [--out file.snap]                Crea uno snapshot dell'inventario");
            Console.WriteLine("  diff <file.snap>                          Confronta lo stato attuale con uno snapshot");
            Console.WriteLine("  version                                   Mostra la versione");
            Console.WriteLine("  help                                      Mostra questa guida");
            Console.WriteLine();
            Console.WriteLine("Nessun comando della CLI elimina file o chiavi di Registro.");
        }
    }
}
