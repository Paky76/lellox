using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Lellox
{
    public static class RegistryTools
    {
        private const string UninstallPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
        private static readonly string[] StopTokens = new string[] {
            "ltd", "limited", "llc", "inc", "incorporated", "gmbh", "corp", "corporation",
            "software", "technologies", "technology", "group", "company", "systems", "system",
            "international", "microsoft", "windows", "srl", "spa", "sas", "bv", "plc", "ood", "the", "and", "for",
            "studio", "video", "audio", "converter", "player", "media", "music", "photo", "image",
            "editor", "viewer", "download", "manager", "cleaner", "master", "premium", "professional",
            "enterprise", "edition", "version", "suite", "home", "office", "internet", "browser",
            "security", "antivirus", "pdf", "zip", "rar", "power", "point", "word", "excel", "access",
            "outlook", "publisher", "personal", "plus", "free", "lite", "portable", "standard",
            "community", "support", "assistant", "center", "control", "panel", "library", "network",
            "online", "store", "cloud", "sync", "share", "file", "files", "folder", "data", "visual",
            "ultimate", "deluxe", "pro", "basic", "full", "smart", "easy", "fast", "super", "mega",
            "digital", "mobile", "game", "games", "web", "design", "creator", "express", "direct"
        };

        // Indica se il programma risulta ancora registrato tra quelli installati.
        // In tal caso i suoi file, i suoi dati e la sua voce di disinstallazione non sono residui.
        public static bool IsStillInstalled(InstalledApp app)
        {
            if (app == null || app.AppType == "App Store") return false;
            if (string.IsNullOrEmpty(app.RegistrySubKey)) return false;
            try
            {
                RegistryHive hive = app.HiveName == "HKLM" ? RegistryHive.LocalMachine : RegistryHive.CurrentUser;
                RegistryView view = app.RegistryViewBits == 32 ? RegistryView.Registry32 : RegistryView.Registry64;
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                using (RegistryKey k = baseKey.OpenSubKey(app.RegistrySubKey))
                {
                    if (k == null) return false;
                    string displayName = ReadString(k, "DisplayName");
                    if (string.IsNullOrWhiteSpace(displayName)) return false;
                    return string.Equals(displayName.Trim(), (app.Name ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
                }
            }
            catch { return false; }
        }

        // ---------------- programmi installati ----------------

        public static List<InstalledApp> GetInstalledPrograms()
        {
            List<InstalledApp> list = new List<InstalledApp>();
            HashSet<string> seenContent = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            RegistryHive[] hives = { RegistryHive.LocalMachine, RegistryHive.CurrentUser };
            RegistryView[] views = { RegistryView.Registry64, RegistryView.Registry32 };

            foreach (RegistryHive hive in hives)
            {
                string hiveName = hive == RegistryHive.LocalMachine ? "HKLM" : "HKCU";
                foreach (RegistryView view in views)
                {
                    int bits = view == RegistryView.Registry64 ? 64 : 32;
                    try
                    {
                        using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                        using (RegistryKey uninstall = baseKey.OpenSubKey(UninstallPath))
                        {
                            if (uninstall == null) continue;
                            foreach (string sub in uninstall.GetSubKeyNames())
                            {
                                try
                                {
                                    using (RegistryKey k = uninstall.OpenSubKey(sub))
                                    {
                                        if (k == null) continue;
                                        string name = ReadString(k, "DisplayName");
                                        if (string.IsNullOrWhiteSpace(name)) continue;
                                        string version = ReadString(k, "DisplayVersion");
                                        string publisher = ReadString(k, "Publisher");
                                        string installLocation = ReadString(k, "InstallLocation");
                                        string uninstallString = ReadString(k, "UninstallString");
                                        string quiet = ReadString(k, "QuietUninstallString");
                                        string installDate = ReadString(k, "InstallDate");
                                        long sizeKb = ReadLong(k, "EstimatedSize");
                                        int sysComp = ReadInt(k, "SystemComponent");
                                        string parentKey = ReadString(k, "ParentKeyName");

                                        string contentKey = name + "|" + version + "|" + publisher + "|" + installLocation + "|" + uninstallString + "|" + hiveName;
                                        if (!seenContent.Add(contentKey)) continue;

                                        InstalledApp app = new InstalledApp();
                                        app.Name = name.Trim();
                                        app.Version = (version ?? "").Trim();
                                        app.Publisher = (publisher ?? "").Trim();
                                        app.InstallLocation = (installLocation ?? "").Trim();
                                        app.UninstallString = (uninstallString ?? "").Trim();
                                        app.QuietUninstallString = (quiet ?? "").Trim();
                                        app.InstallDate = FormatDate(installDate);
                                        app.EstimatedSizeKB = sizeKb;
                                        app.SystemComponent = sysComp == 1;
                                        app.IsUpdate = !string.IsNullOrEmpty(parentKey) || IsUpdateName(app.Name);
                                        app.HiveName = hiveName;
                                        app.RegistrySubKey = UninstallPath + "\\" + sub;
                                        app.RegistryViewBits = bits;
                                        app.Architecture = bits == 64 ? "64-bit" : "32-bit";
                                        app.AppType = "Programma";
                                        app.SourceDisplay = "Registro (" + hiveName + ", " + bits + "-bit)";
                                        app.RegistryPath = hiveName + "\\" + app.RegistrySubKey + " [" + bits + "-bit]";
                                        list.Add(app);
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                    catch { }
                }
            }
            list.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            return list;
        }

        private static bool IsUpdateName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.ToLowerInvariant();
            return n.Contains("update for") || n.Contains("security update") || n.Contains("hotfix") ||
                   n.Contains("kb") && n.Length < 30 && n.Contains("for");
        }

        public static string FormatDate(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            string s = raw.Trim();
            if (s.Length == 8 && Regex.IsMatch(s, @"^\d{8}$"))
            {
                int y, m, d;
                if (int.TryParse(s.Substring(0, 4), out y) && int.TryParse(s.Substring(4, 2), out m) && int.TryParse(s.Substring(6, 2), out d))
                {
                    try { return new DateTime(y, m, d).ToString("yyyy-MM-dd"); } catch { }
                }
            }
            DateTime dt;
            if (DateTime.TryParse(s, out dt)) return dt.ToString("yyyy-MM-dd");
            return s;
        }

        private static string ReadString(RegistryKey key, string valueName)
        {
            try
            {
                object v = key.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                if (v == null) return "";
                string[] arr = v as string[];
                if (arr != null) return string.Join(" ", arr);
                return Convert.ToString(v) ?? "";
            }
            catch { return ""; }
        }

        private static long ReadLong(RegistryKey key, string valueName)
        {
            try
            {
                object v = key.GetValue(valueName, null);
                if (v == null) return 0;
                if (v is int) return (int)v;
                if (v is long) return (long)v;
                if (v is uint) return (uint)v;
                long parsed;
                if (long.TryParse(Convert.ToString(v), out parsed)) return parsed;
            }
            catch { }
            return 0;
        }

        private static int ReadInt(RegistryKey key, string valueName)
        {
            try
            {
                object v = key.GetValue(valueName, null);
                if (v == null) return 0;
                if (v is int) return (int)v;
                int parsed;
                if (int.TryParse(Convert.ToString(v), out parsed)) return parsed;
            }
            catch { }
            return 0;
        }

        // ---------------- disinstallazione ----------------

        public static string GetUninstallCommand(InstalledApp app)
        {
            if (app == null) return "";
            if (app.AppType == "App Store") return "";
            string cmd = (app.UninstallString ?? "").Trim();
            if (cmd.Length == 0) return "";
            if (Regex.IsMatch(cmd, @"^\s*msiexec(\.exe)?\s", RegexOptions.IgnoreCase) &&
                Regex.IsMatch(cmd, @"(?i)/I(?=\s|$|\{)"))
            {
                cmd = Regex.Replace(cmd, @"(?i)/I(?=\s|$|\{)", "/X");
            }
            return cmd;
        }

        public static bool LaunchUninstall(InstalledApp app, out string message)
        {
            message = "";
            if (app == null) { message = "Nessun programma selezionato."; return false; }
            if (app.AppType == "App Store") return UwpTools.RemovePackage(app.PackageFullName, out message);
            string cmd = GetUninstallCommand(app);
            if (cmd.Length == 0) { message = "Nessun comando di disinstallazione disponibile."; return false; }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c " + cmd);
                psi.UseShellExecute = true;
                psi.WindowStyle = ProcessWindowStyle.Normal;
                Process.Start(psi);
                message = "Disinstallazione avviata.";
                Util.Log(Util.LogFile(), "Uninstall avviata: " + app.Name + " -> " + cmd);
                return true;
            }
            catch (Exception ex) { message = "Impossibile avviare la disinstallazione: " + ex.Message; return false; }
        }

        // ---------------- backup / ripristino ----------------

        public static bool BackupRegistryKey(string hiveName, string subKey, int bits, string file, out string message)
        {
            message = "";
            try
            {
                string dir = Path.GetDirectoryName(file);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string hiveToken = hiveName == "HKLM" ? "HKLM" : "HKCU";
                string fullKey = hiveToken + "\\" + subKey;
                string regExe = Path.Combine(Environment.SystemDirectory, "reg.exe");
                string args = "export \"" + fullKey + "\" \"" + file + "\" /y /reg:" + (bits == 32 ? "32" : "64");
                ProcessStartInfo psi = new ProcessStartInfo(regExe, args);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    string stdout = p.StandardOutput.ReadToEnd();
                    string stderr = p.StandardError.ReadToEnd();
                    p.WaitForExit();
                    if (p.ExitCode == 0 && File.Exists(file))
                    {
                        message = "Backup creato: " + file;
                        Util.Log(Util.LogFile(), "Backup registro: " + fullKey + " -> " + file);
                        return true;
                    }
                    message = "Errore reg.exe (" + p.ExitCode + "): " + ((stderr + " " + stdout).Trim());
                    return false;
                }
            }
            catch (Exception ex) { message = "Errore backup: " + ex.Message; return false; }
        }

        public static bool ImportRegistryFile(string file, out string message)
        {
            message = "";
            try
            {
                string regExe = Path.Combine(Environment.SystemDirectory, "reg.exe");
                ProcessStartInfo psi = new ProcessStartInfo(regExe, "import \"" + file + "\"");
                psi.UseShellExecute = false; psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true; psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    string so = p.StandardOutput.ReadToEnd();
                    string se = p.StandardError.ReadToEnd();
                    p.WaitForExit();
                    if (p.ExitCode == 0) { message = "Ripristino completato: " + file; return true; }
                    message = "Errore reg.exe (" + p.ExitCode + "): " + ((se + " " + so).Trim());
                    return false;
                }
            }
            catch (Exception ex) { message = "Errore ripristino: " + ex.Message; return false; }
        }

        public static void DeleteRegistryKey(string hiveName, string subKey, int bits)
        {
            RegistryHive hive = hiveName == "HKLM" ? RegistryHive.LocalMachine : RegistryHive.CurrentUser;
            RegistryView view = bits == 32 ? RegistryView.Registry32 : RegistryView.Registry64;
            using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
            {
                string parent = "", leaf = subKey;
                int idx = subKey.LastIndexOf('\\');
                if (idx > 0) { parent = subKey.Substring(0, idx); leaf = subKey.Substring(idx + 1); }
                using (RegistryKey parentKey = baseKey.OpenSubKey(parent, true))
                {
                    if (parentKey == null) throw new InvalidOperationException("Chiave padre non accessibile: " + parent);
                    parentKey.DeleteSubKeyTree(leaf);
                }
            }
        }

        // ---------------- residui ----------------

        public static List<LeftoverItem> FindLeftovers(InstalledApp app)
        {
            List<LeftoverItem> list = new List<LeftoverItem>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (app == null || app.AppType == "App Store") return list;
            // Finche il programma e installato i suoi elementi non sono residui:
            // l'analisi ha senso dopo la disinstallazione.
            if (IsStillInstalled(app)) return list;

            string name = (app.Name ?? "").Trim();
            string installDir = (app.InstallLocation ?? "").Trim();
            string nameLower = name.ToLowerInvariant();
            string dirLower = installDir.ToLowerInvariant();

            if (IsUsableDir(installDir) && Directory.Exists(installDir))
            {
                int fileCount; long totalBytes;
                FileTools.GetDirStats(installDir, out fileCount, out totalBytes);
                LeftoverItem dirItem = new LeftoverItem();
                dirItem.Kind = "Cartella";
                dirItem.Path = installDir;
                dirItem.Details = "Cartella di installazione ancora presente (" + fileCount + " file)";
                dirItem.SizeBytes = totalBytes;
                dirItem.SizeDisplay = Util.FormatBytes(totalBytes);
                AddLeftover(list, seen, dirItem);
            }

            if (name.Length >= 3)
            {
                AddMatchingShortcuts(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), "Programs"), name, list, seen);
                AddMatchingShortcuts(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs"), name, list, seen);
                AddMatchingShortcuts(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), name, list, seen);
                AddMatchingShortcuts(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), name, list, seen);
            }

            if (!string.IsNullOrEmpty(app.RegistrySubKey))
            {
                try
                {
                    RegistryHive hive = app.HiveName == "HKLM" ? RegistryHive.LocalMachine : RegistryHive.CurrentUser;
                    RegistryView view = app.RegistryViewBits == 32 ? RegistryView.Registry32 : RegistryView.Registry64;
                    using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                    using (RegistryKey k = baseKey.OpenSubKey(app.RegistrySubKey))
                    {
                        if (k != null)
                        {
                            LeftoverItem regItem = new LeftoverItem();
                            regItem.Kind = "Chiave registro";
                            regItem.Path = app.HiveName + "\\" + app.RegistrySubKey + " [" + app.RegistryViewBits + "-bit]";
                            regItem.Details = "Voce di disinstallazione ancora presente nel Registro";
                            regItem.HiveName = app.HiveName;
                            regItem.RegistrySubKey = app.RegistrySubKey;
                            regItem.RegistryViewBits = app.RegistryViewBits;
                            AddLeftover(list, seen, regItem);
                        }
                    }
                }
                catch { }
            }

            List<string> tokens = new List<string>();
            AddTokens(tokens, app.Publisher, 2);
            AddTokens(tokens, app.Name, 2);
            int budget = 6000;
            foreach (string token in tokens)
            {
                if (budget <= 0) break;
                if (token.Length < 4) continue;
                ScanRegistryToken(token, nameLower, dirLower, list, seen, ref budget);
            }
            return list;
        }

        private static void ScanRegistryToken(string token, string nameLower, string dirLower, List<LeftoverItem> list, HashSet<string> seen, ref int budget)
        {
            RegistryHive[] hives = { RegistryHive.CurrentUser, RegistryHive.LocalMachine };
            RegistryView[] views = { RegistryView.Registry64, RegistryView.Registry32 };
            foreach (RegistryHive hive in hives)
            {
                string hiveName = hive == RegistryHive.LocalMachine ? "HKLM" : "HKCU";
                foreach (RegistryView view in views)
                {
                    if (budget <= 0) return;
                    int bits = view == RegistryView.Registry64 ? 64 : 32;
                    try
                    {
                        using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                        using (RegistryKey root = baseKey.OpenSubKey(@"SOFTWARE\" + token))
                        {
                            if (root == null) continue;
                            ScanRegistryTree(root, @"SOFTWARE\" + token, 0, 3, nameLower, dirLower, hiveName, bits, list, seen, ref budget);
                        }
                    }
                    catch { }
                }
            }
        }

        private static void ScanRegistryTree(RegistryKey key, string logicalPath, int depth, int maxDepth,
            string nameLower, string dirLower, string hiveName, int bits,
            List<LeftoverItem> list, HashSet<string> seen, ref int budget)
        {
            if (budget <= 0) return;
            budget--;
            if (KeyHasMatchingValue(key, nameLower, dirLower))
            {
                LeftoverItem item = new LeftoverItem();
                item.Kind = "Chiave registro";
                item.Path = hiveName + "\\" + logicalPath + " [" + bits + "-bit]";
                item.Details = "Chiave con valori che citano il programma o la cartella di installazione";
                item.HiveName = hiveName;
                item.RegistrySubKey = logicalPath;
                item.RegistryViewBits = bits;
                AddLeftover(list, seen, item);
            }
            if (depth >= maxDepth) return;
            string[] subs;
            try { subs = key.GetSubKeyNames(); } catch { return; }
            foreach (string sub in subs)
            {
                if (budget <= 0) break;
                try
                {
                    using (RegistryKey child = key.OpenSubKey(sub))
                    {
                        if (child == null) continue;
                        ScanRegistryTree(child, logicalPath + "\\" + sub, depth + 1, maxDepth, nameLower, dirLower, hiveName, bits, list, seen, ref budget);
                    }
                }
                catch { }
            }
        }

        private static bool KeyHasMatchingValue(RegistryKey key, string nameLower, string dirLower)
        {
            try
            {
                foreach (string vn in key.GetValueNames())
                {
                    object val;
                    try { val = key.GetValue(vn, null, RegistryValueOptions.DoNotExpandEnvironmentNames); }
                    catch { continue; }
                    if (val == null) continue;
                    string text = val is string ? (string)val : (val is string[] ? string.Join("\n", (string[])val) : null);
                    if (string.IsNullOrEmpty(text)) continue;
                    string lower = text.ToLowerInvariant();
                    if (nameLower.Length >= 4 && lower.Contains(nameLower)) return true;
                    if (dirLower.Length >= 8 && lower.Contains(dirLower)) return true;
                }
            }
            catch { }
            return false;
        }

        private static bool IsUsableDir(string dir)
        {
            if (string.IsNullOrWhiteSpace(dir)) return false;
            string d = dir.Trim().Trim('"');
            if (d.Length < 4) return false;
            try
            {
                string root = Path.GetPathRoot(d);
                if (string.Equals(d.TrimEnd('\\'), (root ?? "").TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return false;
            }
            catch { return false; }
            return true;
        }

        private static void AddMatchingShortcuts(string root, string term, List<LeftoverItem> list, HashSet<string> seen)
        {
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) return;
            try
            {
                foreach (string f in Directory.GetFiles(root, "*.lnk", SearchOption.AllDirectories))
                {
                    string fn = Path.GetFileNameWithoutExtension(f);
                    if ((fn ?? "").IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        LeftoverItem item = new LeftoverItem();
                        item.Kind = "Scorciatoia";
                        item.Path = f;
                        item.Details = "Collegamento .lnk corrispondente al nome del programma";
                        AddLeftover(list, seen, item);
                    }
                }
            }
            catch { }
        }

        private static void AddTokens(List<string> tokens, string text, int maxAdd)
        {
            if (string.IsNullOrEmpty(text)) return;
            string[] parts = Regex.Split(text, @"[^A-Za-z0-9]+");
            int added = 0;
            foreach (string p in parts)
            {
                if (p.Length < 4) continue;
                string low = p.ToLowerInvariant();
                if (Array.IndexOf(StopTokens, low) >= 0) continue;
                if (tokens.Contains(low)) continue;
                tokens.Add(low);
                added++;
                if (added >= maxAdd) break;
            }
        }

        private static void AddLeftover(List<LeftoverItem> list, HashSet<string> seen, LeftoverItem item)
        {
            string key = item.Kind + "|" + item.Path;
            if (seen.Add(key)) list.Add(item);
        }

        // ---------------- avvio automatico ----------------

        public static List<StartupEntry> GetStartupEntries()
        {
            List<StartupEntry> list = new List<StartupEntry>();
            ReadRunKey(list, RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", "HKCU Run", false);
            ReadRunKey(list, RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", "HKLM Run", false);
            ReadRunKey(list, RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\RunOnce", "HKCU RunOnce", false);
            ReadRunKey(list, RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\RunOnce", "HKLM RunOnce", false);
            ReadRunKey(list, RegistryHive.LocalMachine, @"SOFTWARE\Wow6432Node\Microsoft\Windows\CurrentVersion\Run", "HKLM Run (32-bit)", false);
            ReadStartupFolder(list, Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Cartella Startup utente");
            ReadStartupFolder(list, Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), "Cartella Startup comune");
            return list;
        }

        private static void ReadRunKey(List<StartupEntry> list, RegistryHive hive, string subKey, string location, bool disabled)
        {
            string hiveName = hive == RegistryHive.LocalMachine ? "HKLM" : "HKCU";
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default))
                using (RegistryKey k = baseKey.OpenSubKey(subKey))
                {
                    if (k == null) return;
                    foreach (string vn in k.GetValueNames())
                    {
                        string cmd = Convert.ToString(k.GetValue(vn, "", RegistryValueOptions.DoNotExpandEnvironmentNames)) ?? "";
                        StartupEntry e = new StartupEntry();
                        e.Name = vn;
                        e.Command = cmd;
                        e.Location = location;
                        e.HiveName = hiveName;
                        e.SubKey = subKey;
                        e.ValueName = vn;
                        e.FilePath = ExtractExePath(cmd);
                        e.Enabled = !disabled;
                        e.Kind = "Registro";
                        list.Add(e);
                    }
                }
            }
            catch { }
        }

        private static void ReadStartupFolder(List<StartupEntry> list, string folder, string location)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return;
            try
            {
                foreach (string f in Directory.GetFiles(folder))
                {
                    StartupEntry e = new StartupEntry();
                    e.Name = Path.GetFileNameWithoutExtension(f);
                    e.Command = f;
                    e.Location = location;
                    e.FilePath = f;
                    e.Enabled = true;
                    e.Kind = "Cartella";
                    list.Add(e);
                }
            }
            catch { }
        }

        public static string ExtractExePath(string command)
        {
            if (string.IsNullOrWhiteSpace(command)) return "";
            string c = command.Trim();
            if (c.StartsWith("\"")) { int end = c.IndexOf('"', 1); if (end > 1) return c.Substring(1, end - 1); }
            int sp = c.IndexOf(' ');
            return sp > 0 ? c.Substring(0, sp) : c;
        }

        public static bool SetStartupEnabled(StartupEntry e, bool enabled, out string message)
        {
            message = "";
            try
            {
                if (e.Kind == "Cartella")
                {
                    if (enabled)
                    {
                        string dis = e.FilePath + ".disabled";
                        if (File.Exists(dis)) File.Move(dis, e.FilePath);
                        else if (!File.Exists(e.FilePath)) { message = "File non trovato: " + e.FilePath; return false; }
                    }
                    else
                    {
                        if (File.Exists(e.FilePath)) File.Move(e.FilePath, e.FilePath + ".disabled");
                    }
                    e.Enabled = enabled;
                    message = enabled ? "Voce riattivata." : "Voce disattivata.";
                    return true;
                }
                RegistryHive hive = e.HiveName == "HKLM" ? RegistryHive.LocalMachine : RegistryHive.CurrentUser;
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default))
                using (RegistryKey k = baseKey.OpenSubKey(e.SubKey, true))
                {
                    if (k == null) { message = "Chiave non accessibile (servono privilegi amministrativi)."; return false; }
                    if (enabled)
                    {
                        k.SetValue(e.ValueName, e.Command);
                    }
                    else
                    {
                        using (RegistryKey off = baseKey.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run-Disabled"))
                        {
                            off.SetValue(e.Name, e.Command);
                        }
                        k.DeleteValue(e.ValueName, false);
                    }
                }
                e.Enabled = enabled;
                message = enabled ? "Voce riattivata." : "Voce disattivata (copiata in Run-Disabled).";
                Util.Log(Util.LogFile(), "Startup " + (enabled ? "enable" : "disable") + ": " + e.Name + " (" + e.Location + ")");
                return true;
            }
            catch (Exception ex) { message = "Errore: " + ex.Message; return false; }
        }

        public static bool DeleteStartupEntry(StartupEntry e, out string message)
        {
            message = "";
            try
            {
                if (e.Kind == "Cartella")
                {
                    if (File.Exists(e.FilePath)) FileTools.RecyclePath(e.FilePath, false);
                    message = "Voce spostata nel Cestino.";
                    return true;
                }
                RegistryHive hive = e.HiveName == "HKLM" ? RegistryHive.LocalMachine : RegistryHive.CurrentUser;
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default))
                using (RegistryKey k = baseKey.OpenSubKey(e.SubKey, true))
                {
                    if (k == null) { message = "Chiave non accessibile."; return false; }
                    k.DeleteValue(e.ValueName, false);
                }
                message = "Voce rimossa.";
                return true;
            }
            catch (Exception ex) { message = "Errore: " + ex.Message; return false; }
        }

        // ---------------- servizi ----------------

        public static List<ServiceEntry> GetServices()
        {
            List<ServiceEntry> list = new List<ServiceEntry>();
            try
            {
                foreach (ServiceController sc in ServiceController.GetServices())
                {
                    ServiceEntry s = new ServiceEntry();
                    s.Name = sc.ServiceName;
                    s.DisplayName = sc.DisplayName;
                    s.Status = sc.Status.ToString();
                    try { s.StartType = GetStartType(sc.ServiceName); } catch { s.StartType = "?"; }
                    s.Description = GetServiceDescription(sc.ServiceName);
                    s.Account = GetServiceAccount(sc.ServiceName);
                    list.Add(s);
                }
            }
            catch { }
            return list.OrderBy(s => s.DisplayName, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static string GetStartType(string serviceName)
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + serviceName))
                {
                    if (k == null) return "?";
                    object v = k.GetValue("Start", 3);
                    int start = Convert.ToInt32(v);
                    switch (start)
                    {
                        case 0: return "Boot";
                        case 1: return "System";
                        case 2: return "Automatic";
                        case 3: return "Manual";
                        case 4: return "Disabled";
                        default: return start.ToString();
                    }
                }
            }
            catch { return "?"; }
        }

        private static string GetServiceDescription(string serviceName)
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + serviceName))
                {
                    if (k == null) return "";
                    return Convert.ToString(k.GetValue("Description", "")) ?? "";
                }
            }
            catch { return ""; }
        }

        private static string GetServiceAccount(string serviceName)
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + serviceName))
                {
                    if (k == null) return "";
                    return Convert.ToString(k.GetValue("ObjectName", "")) ?? "";
                }
            }
            catch { return ""; }
        }

        public static bool ControlService(string serviceName, string action, out string message)
        {
            message = "";
            try
            {
                using (ServiceController sc = new ServiceController(serviceName))
                {
                    if (action == "start")
                    {
                        if (sc.Status == ServiceControllerStatus.Running) { message = "Il servizio è già in esecuzione."; return true; }
                        sc.Start();
                        sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(30));
                        message = "Servizio avviato.";
                    }
                    else if (action == "stop")
                    {
                        if (sc.Status == ServiceControllerStatus.Stopped) { message = "Il servizio è già arrestato."; return true; }
                        sc.Stop();
                        sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(30));
                        message = "Servizio arrestato.";
                    }
                    else if (action == "restart")
                    {
                        if (sc.Status == ServiceControllerStatus.Running)
                        {
                            sc.Stop();
                            sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(30));
                        }
                        sc.Start();
                        sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(30));
                        message = "Servizio riavviato.";
                    }
                }
                Util.Log(Util.LogFile(), "Servizio " + action + ": " + serviceName);
                return true;
            }
            catch (Exception ex) { message = "Errore: " + ex.Message; return false; }
        }

        public static bool SetServiceStartType(string serviceName, string type, out string message)
        {
            message = "";
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + serviceName, true))
                {
                    if (k == null) { message = "Servizio non trovato."; return false; }
                    int v = type == "Disabled" ? 4 : (type == "Manual" ? 3 : 2);
                    k.SetValue("Start", v, RegistryValueKind.DWord);
                }
                message = "Tipo di avvio impostato su " + type + ".";
                return true;
            }
            catch (Exception ex) { message = "Errore: " + ex.Message; return false; }
        }

        // ---------------- snapshot / diff ----------------

        public static List<SnapshotEntry> TakeSnapshot()
        {
            List<SnapshotEntry> list = new List<SnapshotEntry>();
            foreach (InstalledApp a in GetInstalledPrograms())
            {
                SnapshotEntry s = new SnapshotEntry();
                s.Name = a.Name; s.Version = a.Version; s.Publisher = a.Publisher;
                s.Key = a.RegistryPath; s.Kind = a.AppType;
                list.Add(s);
            }
            try
            {
                foreach (InstalledApp u in UwpTools.GetUwpApps())
                {
                    SnapshotEntry s = new SnapshotEntry();
                    s.Name = u.Name; s.Version = u.Version; s.Publisher = u.Publisher;
                    s.Key = u.PackageFullName; s.Kind = "App Store";
                    list.Add(s);
                }
            }
            catch { }
            return list;
        }

        public static void SaveSnapshot(List<SnapshotEntry> snapshot, string file)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# Lellox snapshot " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            foreach (SnapshotEntry s in snapshot)
                sb.AppendLine(string.Join("\t", new string[] { s.Kind ?? "", s.Name ?? "", s.Version ?? "", s.Publisher ?? "", s.Key ?? "" }));
            string dir = Path.GetDirectoryName(file);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(file, sb.ToString(), new UTF8Encoding(true));
        }

        public static List<SnapshotEntry> LoadSnapshot(string file)
        {
            List<SnapshotEntry> list = new List<SnapshotEntry>();
            if (!File.Exists(file)) return list;
            foreach (string line in File.ReadAllLines(file, Encoding.UTF8))
            {
                if (line.StartsWith("#") || line.Trim().Length == 0) continue;
                string[] p = line.Split('\t');
                if (p.Length < 5) continue;
                SnapshotEntry s = new SnapshotEntry();
                s.Kind = p[0]; s.Name = p[1]; s.Version = p[2]; s.Publisher = p[3]; s.Key = p[4];
                list.Add(s);
            }
            return list;
        }

        public static List<DiffEntry> Diff(List<SnapshotEntry> oldSnap, List<SnapshotEntry> newSnap)
        {
            Dictionary<string, SnapshotEntry> oldMap = new Dictionary<string, SnapshotEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (SnapshotEntry s in oldSnap) oldMap[s.Signature] = s;
            Dictionary<string, SnapshotEntry> newMap = new Dictionary<string, SnapshotEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (SnapshotEntry s in newSnap) newMap[s.Signature] = s;

            List<DiffEntry> result = new List<DiffEntry>();
            foreach (SnapshotEntry s in newSnap)
            {
                if (!oldMap.ContainsKey(s.Signature))
                {
                    DiffEntry d = new DiffEntry();
                    d.Change = "Nuovo"; d.Name = s.Name; d.Version = s.Version; d.Publisher = s.Publisher; d.Key = s.Key;
                    result.Add(d);
                }
            }
            foreach (SnapshotEntry s in oldSnap)
            {
                if (!newMap.ContainsKey(s.Signature))
                {
                    DiffEntry d = new DiffEntry();
                    d.Change = "Rimosso"; d.Name = s.Name; d.Version = s.Version; d.Publisher = s.Publisher; d.Key = s.Key;
                    result.Add(d);
                }
            }
            return result.OrderBy(d => d.Change).ThenBy(d => d.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        // ---------------- export ----------------

        public static void ExportCsv(IEnumerable<InstalledApp> apps, string file)
        {
            string dir = Path.GetDirectoryName(file);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            using (StreamWriter sw = new StreamWriter(file, false, new UTF8Encoding(true)))
            {
                sw.WriteLine("Nome,Versione,Publisher,Architettura,Tipo,DataInstallazione,DimensioneKB,Dimensione,InstallLocation,UninstallString,QuietUninstallString,Origine,ChiaveRegistro");
                foreach (InstalledApp a in apps)
                {
                    string[] fields = {
                        a.Name, a.Version, a.Publisher, a.Architecture, a.AppType, a.InstallDate,
                        a.EstimatedSizeKB > 0 ? a.EstimatedSizeKB.ToString() : "",
                        a.SizeDisplay, a.InstallLocation, a.UninstallString, a.QuietUninstallString,
                        a.SourceDisplay, a.RegistryPath
                    };
                    for (int i = 0; i < fields.Length; i++)
                    {
                        if (i > 0) sw.Write(',');
                        sw.Write(Util.EscapeCsv(fields[i]));
                    }
                    sw.WriteLine();
                }
            }
        }

        public static void ExportHtml(IEnumerable<InstalledApp> apps, string file)
        {
            string dir = Path.GetDirectoryName(file);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            List<InstalledApp> list = new List<InstalledApp>(apps);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html lang=\"it\"><head><meta charset=\"utf-8\"><title>Uninstaller Lellox V1.0 - Inventario</title>");
            sb.AppendLine("<style>body{font-family:'Segoe UI',Arial,sans-serif;margin:28px;color:#111827;background:#f4f6fa}h1{font-size:22px;margin:0 0 4px}p.meta{color:#6b7280;margin:0 0 18px;font-size:13px}table{border-collapse:collapse;width:100%;font-size:12px;background:#fff;box-shadow:0 1px 3px rgba(0,0,0,.08)}th{background:#182030;color:#fff;text-align:left;padding:9px}td{border-bottom:1px solid #e5e7eb;padding:7px 9px;vertical-align:top}tr:nth-child(even) td{background:#f9fafb}code{font-family:Consolas,monospace;font-size:11px;word-break:break-all}</style></head><body>");
            sb.AppendLine("<h1>Uninstaller Lellox V1.0 &mdash; Inventario programmi installati</h1>");
            sb.AppendLine("<p class=\"meta\">Generato il " + Util.HtmlEscape(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")) + " &middot; " + list.Count + " elementi</p>");
            sb.AppendLine("<table><thead><tr><th>Nome</th><th>Versione</th><th>Publisher</th><th>Arch.</th><th>Tipo</th><th>Data</th><th>Dimensione</th><th>InstallLocation</th><th>UninstallString</th><th>Origine</th></tr></thead><tbody>");
            foreach (InstalledApp a in list)
            {
                sb.Append("<tr>");
                sb.Append("<td>" + Util.HtmlEscape(a.Name) + "</td>");
                sb.Append("<td>" + Util.HtmlEscape(a.Version) + "</td>");
                sb.Append("<td>" + Util.HtmlEscape(a.Publisher) + "</td>");
                sb.Append("<td>" + Util.HtmlEscape(a.Architecture) + "</td>");
                sb.Append("<td>" + Util.HtmlEscape(a.AppType) + "</td>");
                sb.Append("<td>" + Util.HtmlEscape(a.InstallDate) + "</td>");
                sb.Append("<td>" + Util.HtmlEscape(a.SizeDisplay) + "</td>");
                sb.Append("<td><code>" + Util.HtmlEscape(a.InstallLocation) + "</code></td>");
                sb.Append("<td><code>" + Util.HtmlEscape(a.UninstallDisplay) + "</code></td>");
                sb.Append("<td>" + Util.HtmlEscape(a.SourceDisplay) + "</td>");
                sb.AppendLine("</tr>");
            }
            sb.AppendLine("</tbody></table></body></html>");
            File.WriteAllText(file, sb.ToString(), new UTF8Encoding(true));
        }

        public static void ExportJson(IEnumerable<InstalledApp> apps, string file)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("[");
            bool first = true;
            foreach (InstalledApp a in apps)
            {
                if (!first) sb.AppendLine(",");
                first = false;
                sb.Append("  {");
                sb.Append("\"name\":\"" + Json(a.Name) + "\",");
                sb.Append("\"version\":\"" + Json(a.Version) + "\",");
                sb.Append("\"publisher\":\"" + Json(a.Publisher) + "\",");
                sb.Append("\"architecture\":\"" + Json(a.Architecture) + "\",");
                sb.Append("\"type\":\"" + Json(a.AppType) + "\",");
                sb.Append("\"installDate\":\"" + Json(a.InstallDate) + "\",");
                sb.Append("\"sizeKB\":" + a.EstimatedSizeKB + ",");
                sb.Append("\"installLocation\":\"" + Json(a.InstallLocation) + "\",");
                sb.Append("\"uninstallString\":\"" + Json(a.UninstallString) + "\",");
                sb.Append("\"source\":\"" + Json(a.SourceDisplay) + "\",");
                sb.Append("\"registryKey\":\"" + Json(a.RegistryPath) + "\"");
                sb.Append("}");
            }
            sb.AppendLine();
            sb.AppendLine("]");
            string dir = Path.GetDirectoryName(file);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(file, sb.ToString(), new UTF8Encoding(true));
        }

        private static string Json(string s)
        {
            if (s == null) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", " ").Replace("\n", " ");
        }
    }
}
