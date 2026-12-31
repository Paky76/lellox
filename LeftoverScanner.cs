using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Lellox
{
    // Scansione generica dei residui: non richiede di selezionare un programma.
    // Individua:
    //  - voci di disinstallazione orfane (comando o cartella di installazione inesistenti)
    //  - collegamenti .lnk con destinazione inesistente (Start Menu e Desktop)
    //  - possibili cartelle dati o di programma rimaste senza un programma installato
    //  - chiavi di configurazione HKCU/HKLM\Software senza programma installato corrispondente
    public static class LeftoverScanner
    {
        private static readonly string[] DataWhitelist = new string[] {
            "microsoft", "windows", "packages", "temp", "tmp", "crashdumps", "connecteddevicesplatform",
            "comms", "placeholdertilelogofolder", "programs", "publishers", "d3dscache", "nvidia", "amd",
            "intel", "virtualbox", "package cache", "usoshared", "regidlebackup", "system32", "config",
            "application data", "history", "cache", "logs", "icons", "themes", "mozilla",
            "boost_interprocess", "usoprivate", "usoshared", "ebwebview", "npm-cache", "nuget", "pip",
            "node-gyp", "sentry", "winsparkle", "ghidra", "rapr", "productdata", "productdata3",
            "crashpad", "crashreports", "dumps", "wern", "wer", "diagnostics", "watson", "syscache"
        };

        private static readonly string[] ProgramWhitelist = new string[] {
            "common files", "internet explorer", "dotnet", "msbuild", "reference assemblies", "windowsapps",
            "modifiablewindowsapps", "uninstall information", "windows defender", "windows nt",
            "windows mail", "windows media player", "windows photo viewer", "windows portable devices",
            "windows sidebar", "windows journal", "windows powerShell", "microsoft", "windows",
            "application verifier", "html help workshop", "iis", "msxml 6.0", "online services"
        };

        private static readonly string[] StartMenuWhitelist = new string[] {
            "startup", "accessories", "accessori", "administrative tools", "strumenti di amministrazione",
            "system tools", "windows powershell", "windows system", "windows accessories", "microsoft",
            "esecuzione automatica", "avvio", "manutenzione", "maintenance"
        };

        public static List<LeftoverItem> ScanGeneric(BackgroundWorker worker)
        {
            List<LeftoverItem> items = new List<LeftoverItem>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            List<InstalledApp> installed = RegistryTools.GetInstalledPrograms();
            List<string> installedTokens = new List<string>();
            List<string> installDirs = new List<string>();
            foreach (InstalledApp a in installed)
            {
                FileTools.AddTokens(installedTokens, a.Name, 6);
                FileTools.AddTokens(installedTokens, a.Publisher, 2);
                string d = CleanDir(a.InstallLocation);
                if (d.Length >= 4 && !installDirs.Any(x => string.Equals(x, d, StringComparison.OrdinalIgnoreCase)))
                    installDirs.Add(d);
            }

            if (worker != null && worker.CancellationPending) return items;

            // 1. Voci di disinstallazione orfane
            foreach (InstalledApp a in installed)
            {
                if (worker != null && worker.CancellationPending) return items;
                if (a.AppType == "App Store" || a.IsUpdate || a.SystemComponent) continue;
                string reason = "";
                string cmd = RegistryTools.GetUninstallCommand(a);
                string exe = ResolveCommandExe(cmd);
                bool isMsi = cmd.IndexOf("msiexec", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!isMsi && exe.Length >= 4 && Path.IsPathRooted(exe) && !File.Exists(exe) && !Directory.Exists(exe))
                {
                    reason = "comando di disinstallazione non trovato (" + exe + ")";
                }
                else
                {
                    string dir = CleanDir(a.InstallLocation);
                    if (IsRootedNonRoot(dir) && !Directory.Exists(dir))
                        reason = "cartella di installazione non trovata (" + dir + ")";
                }
                if (reason.Length == 0) continue;

                LeftoverItem it = new LeftoverItem();
                it.Kind = "Chiave registro";
                it.Path = a.HiveName + "\\" + a.RegistrySubKey + " [" + a.RegistryViewBits + "-bit]";
                it.Details = "Voce di disinstallazione orfana: " + reason;
                it.HiveName = a.HiveName;
                it.RegistrySubKey = a.RegistrySubKey;
                it.RegistryViewBits = a.RegistryViewBits;
                Add(items, seen, it);
            }

            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string common = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string localPrograms = Path.Combine(local, "Programs");
            string startUser = Path.Combine(roaming, @"Microsoft\Windows\Start Menu\Programs");
            string startCommon = Path.Combine(common, @"Microsoft\Windows\Start Menu\Programs");

            // 2. Possibili cartelle dati residue
            List<string> correlateTokens = new List<string>();
            foreach (string root in new string[] { roaming, local, common })
            {
                if (worker != null && worker.CancellationPending) return items;
                ScanDataRoot(root, installedTokens, installDirs, worker, items, seen, correlateTokens);
            }

            // 3. Possibili cartelle di programma senza registrazione
            foreach (string root in new string[] { pf, pf86, localPrograms })
            {
                if (worker != null && worker.CancellationPending) return items;
                ScanProgramRoot(root, installedTokens, installDirs, worker, items, seen);
            }

            // 4. Collegamenti interrotti e cartelle di menu senza collegamenti validi
            List<string> shortcutRoots = new List<string>();
            if (!string.IsNullOrEmpty(startUser)) shortcutRoots.Add(startUser);
            if (!string.IsNullOrEmpty(startCommon)) shortcutRoots.Add(startCommon);
            shortcutRoots.Add(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
            shortcutRoots.Add(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory));

            foreach (string root in shortcutRoots)
            {
                if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;
                if (worker != null && worker.CancellationPending) return items;
                string[] lnks;
                try { lnks = Directory.GetFiles(root, "*.lnk", SearchOption.AllDirectories); }
                catch { continue; }
                foreach (string lnk in lnks)
                {
                    if (worker != null && worker.CancellationPending) return items;
                    string target = ResolveShortcut(lnk);
                    if (target.Length >= 3 && Path.IsPathRooted(target) && !File.Exists(target) && !Directory.Exists(target))
                    {
                        LeftoverItem it = new LeftoverItem();
                        it.Kind = "Scorciatoia";
                        it.Path = lnk;
                        it.Details = "Collegamento interrotto: destinazione inesistente (" + target + ")";
                        Add(items, seen, it);
                    }
                }
            }
            if (!string.IsNullOrEmpty(startUser) && Directory.Exists(startUser))
                ScanStartMenuFolders(startUser, installedTokens, worker, items, seen);
            if (!string.IsNullOrEmpty(startCommon) && Directory.Exists(startCommon))
                ScanStartMenuFolders(startCommon, installedTokens, worker, items, seen);

            // 5. Chiavi di configurazione HKCU/HKLM\Software senza programma installato
            foreach (string token in correlateTokens)
            {
                if (worker != null && worker.CancellationPending) return items;
                ScanSoftwareKey(token, installedTokens, items, seen);
            }

            return items
                .OrderBy(i => KindOrder(i.Kind))
                .ThenBy(i => i.Path, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static int KindOrder(string kind)
        {
            if (kind == "Chiave registro") return 0;
            if (kind == "Scorciatoia") return 1;
            return 2;
        }

        private static void ScanDataRoot(string root, List<string> installedTokens, List<string> installDirs,
            BackgroundWorker worker, List<LeftoverItem> items, HashSet<string> seen, List<string> correlateTokens)
        {
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) return;
            string[] dirs;
            try { dirs = Directory.GetDirectories(root); }
            catch { return; }
            foreach (string dir in dirs)
            {
                if (worker != null && worker.CancellationPending) return;
                string name = Path.GetFileName(dir);
                if (string.IsNullOrEmpty(name)) continue;
                string low = name.ToLowerInvariant();
                if (SkipName(low)) continue;
                if (IsWhitelisted(low, DataWhitelist)) continue;
                if (IsOwned(dir, name, low, installedTokens, installDirs)) continue;

                List<string> toks = new List<string>();
                FileTools.AddTokens(toks, name, 3);
                if (toks.Count == 0) continue;

                int files; long bytes;
                FileTools.GetDirStats(dir, out files, out bytes);
                if (files == 0) continue;

                LeftoverItem it = new LeftoverItem();
                it.Kind = "Cartella";
                it.Path = dir;
                it.Details = "Possibile cartella dati residua: nessun programma installato corrisponde (" + files + " file)";
                it.SizeBytes = bytes;
                it.SizeDisplay = Util.FormatBytes(bytes);
                Add(items, seen, it);

                foreach (string t in toks)
                    if (t.Length >= 4 && !correlateTokens.Contains(t)) correlateTokens.Add(t);
            }
        }

        private static void ScanProgramRoot(string root, List<string> installedTokens, List<string> installDirs,
            BackgroundWorker worker, List<LeftoverItem> items, HashSet<string> seen)
        {
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) return;
            string[] dirs;
            try { dirs = Directory.GetDirectories(root); }
            catch { return; }
            foreach (string dir in dirs)
            {
                if (worker != null && worker.CancellationPending) return;
                string name = Path.GetFileName(dir);
                if (string.IsNullOrEmpty(name)) continue;
                string low = name.ToLowerInvariant();
                if (SkipName(low)) continue;
                if (IsWhitelisted(low, ProgramWhitelist)) continue;
                if (IsOwned(dir, name, low, installedTokens, installDirs)) continue;

                bool hasExe = false;
                try
                {
                    foreach (string f in Directory.EnumerateFiles(dir, "*.exe", SearchOption.TopDirectoryOnly)) { hasExe = true; break; }
                    if (!hasExe)
                    {
                        foreach (string f in Directory.EnumerateFiles(dir, "unins*.exe", SearchOption.TopDirectoryOnly)) { hasExe = true; break; }
                    }
                }
                catch { }
                if (!hasExe) continue;

                int files; long bytes;
                FileTools.GetDirStats(dir, out files, out bytes);
                LeftoverItem it = new LeftoverItem();
                it.Kind = "Cartella";
                it.Path = dir;
                it.Details = "Possibile cartella di programma senza voce di disinstallazione (" + files + " file)";
                it.SizeBytes = bytes;
                it.SizeDisplay = Util.FormatBytes(bytes);
                Add(items, seen, it);
            }
        }

        private static void ScanStartMenuFolders(string root, List<string> installedTokens,
            BackgroundWorker worker, List<LeftoverItem> items, HashSet<string> seen)
        {
            string[] dirs;
            try { dirs = Directory.GetDirectories(root); }
            catch { return; }
            foreach (string dir in dirs)
            {
                if (worker != null && worker.CancellationPending) return;
                string name = Path.GetFileName(dir);
                if (string.IsNullOrEmpty(name)) continue;
                string low = name.ToLowerInvariant();
                if (SkipName(low)) continue;
                if (IsWhitelisted(low, StartMenuWhitelist)) continue;
                if (IsOwned(dir, name, low, installedTokens, new List<string>())) continue;

                string[] lnks;
                try { lnks = Directory.GetFiles(dir, "*.lnk", SearchOption.AllDirectories); }
                catch { continue; }
                if (lnks.Length == 0) continue;

                bool anyValid = false;
                foreach (string lnk in lnks)
                {
                    string target = ResolveShortcut(lnk);
                    if (target.Length >= 3 && (File.Exists(target) || Directory.Exists(target))) { anyValid = true; break; }
                }
                if (anyValid) continue;

                int files; long bytes;
                FileTools.GetDirStats(dir, out files, out bytes);
                LeftoverItem it = new LeftoverItem();
                it.Kind = "Cartella";
                it.Path = dir;
                it.Details = "Cartella di menu con soli collegamenti interrotti (" + lnks.Length + " collegamenti)";
                it.SizeBytes = bytes;
                it.SizeDisplay = Util.FormatBytes(bytes);
                Add(items, seen, it);
            }
        }

        private static void ScanSoftwareKey(string token, List<string> installedTokens, List<LeftoverItem> items, HashSet<string> seen)
        {
            RegistryHive[] hives = { RegistryHive.CurrentUser, RegistryHive.LocalMachine };
            foreach (RegistryHive hive in hives)
            {
                string hiveName = hive == RegistryHive.LocalMachine ? "HKLM" : "HKCU";
                RegistryView[] views = hive == RegistryHive.LocalMachine
                    ? new RegistryView[] { RegistryView.Registry64, RegistryView.Registry32 }
                    : new RegistryView[] { RegistryView.Default };
                foreach (RegistryView view in views)
                {
                    int bits = view == RegistryView.Registry32 ? 32 : 64;
                    try
                    {
                        using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                        using (RegistryKey sw = baseKey.OpenSubKey("SOFTWARE"))
                        {
                            if (sw == null) continue;
                            foreach (string sub in sw.GetSubKeyNames())
                            {
                                string low = sub.ToLowerInvariant();
                                if (SkipName(low)) continue;
                                if (low == "microsoft" || low == "windows" || low == "classes" || low == "wow6432node" ||
                                    low == "policies" || low == "clients" || low == "registeredapplications") continue;
                                string compact = System.Text.RegularExpressions.Regex.Replace(low, @"[^a-z0-9]+", "");
                                if (compact.Length < 4) continue;
                                if (installedTokens.Any(t => FileTools.FolderMatchesToken(sub, low, t))) continue;
                                if (!FileTools.FolderMatchesToken(sub, low, token)) continue;

                                LeftoverItem it = new LeftoverItem();
                                it.Kind = "Chiave registro";
                                it.Path = hiveName + "\\SOFTWARE\\" + sub + " [" + bits + "-bit]";
                                it.Details = "Chiave di configurazione senza programma installato corrispondente";
                                it.HiveName = hiveName;
                                it.RegistrySubKey = "SOFTWARE\\" + sub;
                                it.RegistryViewBits = bits;
                                Add(items, seen, it);
                            }
                        }
                    }
                    catch { }
                }
            }
        }

        // Estrae il percorso dell'eseguibile da un comando di disinstallazione.
        // Se il comando non e tra virgolette ma contiene spazi (es. C:\Program Files\WinRAR\unins000.exe),
        // il percorso viene tagliato in corrispondenza di ".exe" invece del primo spazio.
        private static string ResolveCommandExe(string cmd)
        {
            if (string.IsNullOrWhiteSpace(cmd)) return "";
            string c = cmd.Trim();
            if (!c.StartsWith("\""))
            {
                int exeIdx = c.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
                if (exeIdx > 0) return c.Substring(0, exeIdx + 4);
            }
            return RegistryTools.ExtractExePath(c);
        }

        private static bool IsOwned(string dir, string name, string low, List<string> installedTokens, List<string> installDirs)
        {
            string clean = CleanDir(dir);
            foreach (string d in installDirs)
            {
                if (string.Equals(clean, d, StringComparison.OrdinalIgnoreCase)) return true;
                if (clean.StartsWith(d + "\\", StringComparison.OrdinalIgnoreCase)) return true;
                // cartella padre di una installazione presente (es. cartella del publisher)
                if (d.StartsWith(clean + "\\", StringComparison.OrdinalIgnoreCase)) return true;
            }
            foreach (string t in installedTokens)
            {
                if (t.Length >= 4 && FileTools.FolderMatchesToken(name, low, t)) return true;
            }
            return false;
        }

        private static bool SkipName(string low)
        {
            if (string.IsNullOrEmpty(low)) return true;
            if (low.StartsWith(".") || low.StartsWith("$") || low.StartsWith("{") || low.StartsWith("~") || low.StartsWith("#")) return true;
            if (low.StartsWith("regid.")) return true;
            if (low == "desktop.ini") return true;
            return false;
        }

        private static bool IsWhitelisted(string low, string[] list)
        {
            foreach (string w in list)
            {
                if (low == w) return true;
                if (low.StartsWith(w + " ")) return true;
                if (low.StartsWith(w + "(")) return true;
                if (low.StartsWith(w + " (")) return true;
            }
            return false;
        }

        private static string CleanDir(string dir)
        {
            if (string.IsNullOrWhiteSpace(dir)) return "";
            string d = dir.Trim().Trim('"').Trim();
            try { d = d.TrimEnd('\\'); } catch { }
            return d;
        }

        private static bool IsRootedNonRoot(string dir)
        {
            if (string.IsNullOrEmpty(dir)) return false;
            try
            {
                if (!Path.IsPathRooted(dir)) return false;
                string root = Path.GetPathRoot(dir);
                if (string.IsNullOrEmpty(root)) return false;
                return !string.Equals(dir.TrimEnd('\\'), root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        private static string ResolveShortcut(string lnk)
        {
            object shell = null;
            object sc = null;
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                if (t == null) return "";
                shell = Activator.CreateInstance(t);
                sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
                if (sc == null) return "";
                object target = sc.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, sc, null);
                return target as string ?? "";
            }
            catch { return ""; }
            finally
            {
                try { if (sc != null) Marshal.FinalReleaseComObject(sc); } catch { }
                try { if (shell != null) Marshal.FinalReleaseComObject(shell); } catch { }
            }
        }

        private static void Add(List<LeftoverItem> list, HashSet<string> seen, LeftoverItem item)
        {
            string key = item.Kind + "|" + item.Path;
            if (seen.Add(key)) list.Add(item);
        }
    }
}
