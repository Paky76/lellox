using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using VBFileIO = Microsoft.VisualBasic.FileIO;

namespace Lellox
{
    public static class FileTools
    {
        private static readonly string[] StopTokens = new string[] {
            "ltd", "limited", "llc", "inc", "incorporated", "gmbh", "corp", "corporation",
            "software", "technologies", "technology", "group", "company", "systems", "system",
            "international", "microsoft", "windows", "srl", "spa", "sas", "bv", "plc", "ood",
            "the", "and", "for", "program", "programs", "app", "apps", "application", "desktop",
            "setup", "install", "installer", "update", "updater", "client", "server", "tools", "tool",
            "driver", "drivers", "service", "services", "runtime", "redistributable", "package", "sdk",
            // parole generiche che non identificano un produttore o un prodotto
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

        public static string FormatBytes(long bytes) { return Util.FormatBytes(bytes); }

        // ---------- residui ----------

        public static List<LeftoverItem> FindFileLeftovers(InstalledApp app)
        {
            List<LeftoverItem> list = new List<LeftoverItem>();
            if (app == null || app.AppType == "App Store") return list;
            // un programma ancora installato non ha residui: i suoi file, i suoi dati e la sua
            // voce di disinstallazione gli appartengono
            if (RegistryTools.IsStillInstalled(app)) return list;

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<string> tokens = new List<string>();
            AddTokens(tokens, app.Publisher, 2);
            AddTokens(tokens, app.Name, 3);

            List<string> roots = new List<string>();
            AddFolder(roots, Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData));
            AddFolder(roots, Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
            AddFolder(roots, Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
            AddFolder(roots, Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles));
            AddFolder(roots, Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFilesX86));
            AddFolder(roots, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));
            AddFolder(roots, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86));
            AddFolder(roots, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Microsoft\\Windows\\Start Menu\\Programs"));
            AddFolder(roots, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Microsoft\\Windows\\Start Menu\\Programs"));
            AddFolder(roots, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Temp"));
            AddFolder(roots, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"));

            string installDir = (app.InstallLocation ?? "").Trim().Trim('"').TrimEnd('\\');

            foreach (string root in roots)
            {
                string[] dirs;
                try { dirs = Directory.GetDirectories(root); }
                catch { continue; }
                foreach (string dir in dirs)
                {
                    string folderName = Path.GetFileName(dir);
                    if (string.IsNullOrEmpty(folderName) || folderName.Length < 4) continue;
                    string low = folderName.ToLowerInvariant();
                    bool matches = tokens.Any(t => t.Length >= 4 && FolderMatchesToken(folderName, low, t));
                    if (!matches) continue;
                    if (!string.IsNullOrEmpty(installDir) && string.Equals(dir.TrimEnd('\\'), installDir, StringComparison.OrdinalIgnoreCase)) continue;

                    int files; long bytes;
                    GetDirStats(dir, out files, out bytes);
                    LeftoverItem item = new LeftoverItem();
                    item.Kind = "Cartella";
                    item.Path = dir;
                    item.Details = "Cartella dati/residua corrispondente al programma (" + files + " file)";
                    item.SizeBytes = bytes;
                    item.SizeDisplay = FormatBytes(bytes);
                    Add(list, seen, item);
                    if (list.Count >= 60) return list;
                }
            }

            foreach (string token in tokens)
            {
                if (token.Length < 5) continue;
                foreach (string root in new string[] { Path.GetTempPath() })
                {
                    try
                    {
                        foreach (string f in Directory.GetFiles(root, "*" + token + "*", SearchOption.TopDirectoryOnly))
                        {
                            LeftoverItem item = new LeftoverItem();
                            item.Kind = "File";
                            item.Path = f;
                            long len = 0;
                            try { len = new FileInfo(f).Length; } catch { }
                            item.SizeBytes = len;
                            item.SizeDisplay = FormatBytes(len);
                            item.Details = "File temporaneo corrispondente al programma";
                            Add(list, seen, item);
                            if (list.Count >= 80) return list;
                        }
                    }
                    catch { }
                }
            }
            return list;
        }

        public static List<LeftoverItem> Merge(List<LeftoverItem> a, List<LeftoverItem> b)
        {
            List<LeftoverItem> result = new List<LeftoverItem>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (a != null) foreach (LeftoverItem i in a) Add(result, seen, i);
            if (b != null) foreach (LeftoverItem i in b) Add(result, seen, i);
            return result;
        }

        public static bool DeleteLeftovers(List<LeftoverItem> items, out string report, out int deleted, out int failed)
        {
            deleted = 0; failed = 0;
            List<string> errors = new List<string>();
            if (items != null)
            {
                foreach (LeftoverItem item in items)
                {
                    try
                    {
                        if (item.IsRegistry)
                        {
                            RegistryTools.DeleteRegistryKey(item.HiveName, item.RegistrySubKey, item.RegistryViewBits);
                        }
                        else if (item.IsDirectory)
                        {
                            if (Directory.Exists(item.Path)) RecyclePath(item.Path, true);
                        }
                        else
                        {
                            if (File.Exists(item.Path)) RecyclePath(item.Path, false);
                        }
                        deleted++;
                    }
                    catch (Exception ex)
                    {
                        failed++;
                        errors.Add(item.Path + " -> " + ex.Message);
                    }
                }
            }
            report = "Elementi eliminati: " + deleted + ", errori: " + failed +
                (errors.Count > 0 ? Environment.NewLine + string.Join(Environment.NewLine, errors.Take(20).ToArray()) : "");
            return failed == 0;
        }

        public static void RecyclePath(string path, bool isDirectory)
        {
            if (isDirectory)
                VBFileIO.FileSystem.DeleteDirectory(path, VBFileIO.UIOption.OnlyErrorDialogs, VBFileIO.RecycleOption.SendToRecycleBin, VBFileIO.UICancelOption.DoNothing);
            else
                VBFileIO.FileSystem.DeleteFile(path, VBFileIO.UIOption.OnlyErrorDialogs, VBFileIO.RecycleOption.SendToRecycleBin, VBFileIO.UICancelOption.DoNothing);
        }

        private class DirStat
        {
            public int Files;
            public long Bytes;
        }

        // Enumerazione ricorsiva resistente agli errori di accesso: un errore su una
        // sottocartella non interrompe il conteggio o la pulizia delle altre.
        // I punti di ricongiungimento (junction/symlink) vengono ignorati.
        private static bool WalkFiles(string dir, Func<string, bool> visitor)
        {
            string[] files = null;
            try { files = Directory.GetFiles(dir); }
            catch { }
            if (files != null)
            {
                foreach (string f in files)
                {
                    if (!visitor(f)) return false;
                }
            }
            string[] subs = null;
            try { subs = Directory.GetDirectories(dir); }
            catch { return true; }
            foreach (string d in subs)
            {
                try
                {
                    FileAttributes attr = File.GetAttributes(d);
                    if ((attr & FileAttributes.ReparsePoint) != 0) continue;
                }
                catch { continue; }
                if (!WalkFiles(d, visitor)) return false;
            }
            return true;
        }

        private static void RemoveEmptySubdirs(string dir)
        {
            string[] subs = null;
            try { subs = Directory.GetDirectories(dir); }
            catch { return; }
            foreach (string d in subs)
            {
                try
                {
                    FileAttributes attr = File.GetAttributes(d);
                    if ((attr & FileAttributes.ReparsePoint) != 0) continue;
                }
                catch { continue; }
                RemoveEmptySubdirs(d);
                try
                {
                    if (!Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d);
                }
                catch { }
            }
        }

        public static void GetDirStats(string dir, out int files, out long bytes)
        {
            DirStat st = new DirStat();
            WalkFiles(dir, delegate (string f)
            {
                st.Files++;
                try { st.Bytes += new FileInfo(f).Length; }
                catch { }
                return st.Files < 300000;
            });
            files = st.Files;
            bytes = st.Bytes;
        }

        // ---------- pulizia spazio ----------

        public static List<JunkItem> ScanJunk(System.ComponentModel.BackgroundWorker worker)
        {
            List<JunkItem> items = new List<JunkItem>();
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

            List<KeyValuePair<string, string>> targets = new List<KeyValuePair<string, string>>();
            targets.Add(new KeyValuePair<string, string>("File temporanei utente", Path.Combine(local, "Temp")));
            targets.Add(new KeyValuePair<string, string>("File temporanei di sistema", Path.Combine(win, "Temp")));
            targets.Add(new KeyValuePair<string, string>("Prefetch", Path.Combine(win, "Prefetch")));
            targets.Add(new KeyValuePair<string, string>("Cache Windows Update", Path.Combine(win, "SoftwareDistribution\\Download")));
            targets.Add(new KeyValuePair<string, string>("Cache Delivery Optimization", Path.Combine(win, "SoftwareDistribution\\DeliveryOptimization")));
            targets.Add(new KeyValuePair<string, string>("Log di Windows", Path.Combine(win, "Logs")));
            targets.Add(new KeyValuePair<string, string>("Segnalazione errori", Path.Combine(appData, "Microsoft\\Windows\\WER")));
            targets.Add(new KeyValuePair<string, string>("Segnalazione errori (sistema)", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Microsoft\\Windows\\WER")));
            targets.Add(new KeyValuePair<string, string>("Cache Internet Explorer", Path.Combine(local, "Microsoft\\Windows\\INetCache")));
            targets.Add(new KeyValuePair<string, string>("Cache font", Path.Combine(local, "FontCache")));
            targets.Add(new KeyValuePair<string, string>("File recenti", Path.Combine(appData, "Microsoft\\Windows\\Recent")));

            foreach (KeyValuePair<string, string> t in targets)
            {
                if (worker != null && worker.CancellationPending) return items;
                if (string.IsNullOrEmpty(t.Value) || !Directory.Exists(t.Value)) continue;
                int files; long bytes;
                GetDirStats(t.Value, out files, out bytes);
                if (bytes <= 0) continue;
                JunkItem j = new JunkItem();
                j.Category = t.Key;
                j.Path = t.Value;
                j.FileCount = files;
                j.SizeBytes = bytes;
                j.IsDirectory = true;
                j.IsSafe = true;
                items.Add(j);
            }

            // Cestino
            foreach (DriveInfo drive in DriveInfo.GetDrives())
            {
                if (worker != null && worker.CancellationPending) return items;
                if (drive.DriveType != DriveType.Fixed || !drive.IsReady) continue;
                string recycle = Path.Combine(drive.RootDirectory.FullName, "$Recycle.Bin");
                if (!Directory.Exists(recycle)) continue;
                int files; long bytes;
                GetDirStats(recycle, out files, out bytes);
                if (bytes <= 0) continue;
                JunkItem j = new JunkItem();
                j.Category = "Cestino (" + drive.Name.TrimEnd('\\') + ")";
                j.Path = recycle;
                j.FileCount = files;
                j.SizeBytes = bytes;
                j.IsDirectory = true;
                j.IsSafe = true;
                j.IsRecycleBin = true;
                items.Add(j);
            }

            // File di log e dump
            List<string> extraRoots = new List<string>();
            AddFolder(extraRoots, local);
            AddFolder(extraRoots, appData);
            foreach (string root in extraRoots)
            {
                if (worker != null && worker.CancellationPending) return items;
                if (items.Count > 400) return items;
                WalkFiles(root, delegate (string f)
                {
                    if (worker != null && worker.CancellationPending) return false;
                    if (items.Count > 400) return false;
                    string name = Path.GetFileName(f) ?? "";
                    if (!name.EndsWith(".log", StringComparison.OrdinalIgnoreCase)) return true;
                    // Esclude i .log che sono database o cache di applicazioni/browser (IndexedDB, LevelDB,
                    // profili di Chrome/Edge/Firefox, node_modules): non sono file inutili.
                    string lower = f.ToLowerInvariant();
                    if (lower.Contains("\\user data\\") || lower.Contains("\\profiles\\") || lower.Contains("\\indexeddb\\") ||
                        lower.Contains("\\leveldb\\") || lower.Contains("\\node_modules\\") || lower.Contains("\\.git\\") ||
                        lower.Contains("\\packages\\") || lower.Contains("\\cache\\") || lower.Contains("\\code cache\\") ||
                        lower.Contains("\\service worker\\") || lower.Contains("\\gpucache\\") || lower.Contains("\\temp\\"))
                        return true;
                    FileInfo fi = null;
                    try { fi = new FileInfo(f); } catch { return true; }
                    if (fi.Length < 1024 * 1024) return true;
                    JunkItem j = new JunkItem();
                    j.Category = "File di log grandi";
                    j.Path = f;
                    j.FileCount = 1;
                    j.SizeBytes = fi.Length;
                    j.IsDirectory = false;
                    j.IsSafe = true;
                    items.Add(j);
                    return true;
                });
            }

            return items.OrderByDescending(i => i.SizeBytes).ToList();
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHEmptyRecycleBin(IntPtr hwnd, string pszRootPath, uint dwFlags);
        private const uint SHERB_NOCONFIRMATION = 0x00000001;
        private const uint SHERB_NOPROGRESSUI = 0x00000002;
        private const uint SHERB_NOSOUND = 0x00000004;

        public static int CleanJunk(List<JunkItem> items, out string report)
        {
            int freed = 0;
            int errors = 0;
            List<string> messages = new List<string>();
            if (items != null)
            {
                foreach (JunkItem j in items)
                {
                    try
                    {
                        if (j.IsRecycleBin)
                        {
                            // Svuota il Cestino tramite l'API di Windows, che rimuove anche i metadati
                            // e i file protetti; il conteggio usa i file rilevati dalla scansione.
                            string root = "";
                            try { root = Path.GetPathRoot(j.Path); } catch { }
                            int hr = SHEmptyRecycleBin(IntPtr.Zero, root, SHERB_NOCONFIRMATION | SHERB_NOPROGRESSUI | SHERB_NOSOUND);
                            if (hr == 0 || unchecked((uint)hr) == 0x8000FFFF)
                            {
                                freed += j.FileCount;
                            }
                            else
                            {
                                errors++;
                                messages.Add(j.Path + " -> svuotamento Cestino non riuscito (codice 0x" + hr.ToString("X8") + ")");
                            }
                            continue;
                        }
                        if (j.IsDirectory)
                        {
                            int localFreed = 0, localErrors = 0;
                            WalkFiles(j.Path, delegate (string f)
                            {
                                try { File.Delete(f); localFreed++; }
                                catch { localErrors++; }
                                return true;
                            });
                            freed += localFreed;
                            errors += localErrors;
                            if (localErrors > 0)
                                messages.Add(j.Category + ": " + localErrors + " file non eliminati (in uso o accesso negato)");
                            RemoveEmptySubdirs(j.Path);
                        }
                        else
                        {
                            if (File.Exists(j.Path))
                            {
                                try { File.Delete(j.Path); freed++; }
                                catch { errors++; messages.Add(j.Path + " -> file in uso o accesso negato"); }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        errors++;
                        messages.Add(j.Path + " -> " + ex.Message);
                    }
                }
            }
            report = "File eliminati: " + freed + ", errori: " + errors +
                (messages.Count > 0 ? Environment.NewLine + string.Join(Environment.NewLine, messages.Take(15).ToArray()) : "");
            return freed;
        }

        public static List<LargeFileItem> FindLargeFiles(string root, long minBytes, System.ComponentModel.BackgroundWorker worker, int maxResults)
        {
            List<LargeFileItem> list = new List<LargeFileItem>();
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) return list;
            try
            {
                foreach (string f in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
                {
                    if (worker != null && worker.CancellationPending) return list;
                    FileInfo fi = null;
                    try { fi = new FileInfo(f); } catch { continue; }
                    if (fi.Length < minBytes) continue;
                    LargeFileItem item = new LargeFileItem();
                    item.Path = f;
                    item.SizeBytes = fi.Length;
                    item.Modified = fi.LastWriteTime;
                    list.Add(item);
                    if (list.Count >= maxResults) break;
                }
            }
            catch { }
            return list.OrderByDescending(i => i.SizeBytes).ToList();
        }

        public static List<EmptyFolderItem> FindEmptyFolders(string root, System.ComponentModel.BackgroundWorker worker, int maxResults)
        {
            List<EmptyFolderItem> list = new List<EmptyFolderItem>();
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) return list;
            try
            {
                foreach (string d in Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories))
                {
                    if (worker != null && worker.CancellationPending) return list;
                    try
                    {
                        if (Directory.EnumerateFileSystemEntries(d).Any()) continue;
                    }
                    catch { continue; }
                    EmptyFolderItem item = new EmptyFolderItem();
                    item.Path = d;
                    try { item.Modified = Directory.GetLastWriteTime(d); } catch { }
                    list.Add(item);
                    if (list.Count >= maxResults) break;
                }
            }
            catch { }
            return list;
        }

        public static List<List<string>> FindDuplicates(string root, long minBytes, System.ComponentModel.BackgroundWorker worker, int maxGroups)
        {
            Dictionary<string, List<string>> bySize = new Dictionary<string, List<string>>();
            try
            {
                foreach (string f in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
                {
                    if (worker != null && worker.CancellationPending) break;
                    FileInfo fi = null;
                    try { fi = new FileInfo(f); } catch { continue; }
                    if (fi.Length < minBytes) continue;
                    string key = fi.Length.ToString();
                    if (!bySize.ContainsKey(key)) bySize[key] = new List<string>();
                    bySize[key].Add(f);
                }
            }
            catch { }

            List<List<string>> groups = new List<List<string>>();
            foreach (KeyValuePair<string, List<string>> kv in bySize)
            {
                if (kv.Value.Count < 2) continue;
                Dictionary<string, List<string>> byHash = new Dictionary<string, List<string>>();
                foreach (string f in kv.Value)
                {
                    if (worker != null && worker.CancellationPending) break;
                    string h = HashFile(f);
                    if (h == null) continue;
                    if (!byHash.ContainsKey(h)) byHash[h] = new List<string>();
                    byHash[h].Add(f);
                }
                foreach (KeyValuePair<string, List<string>> hv in byHash)
                {
                    if (hv.Value.Count < 2) continue;
                    groups.Add(hv.Value);
                    if (groups.Count >= maxGroups) return groups;
                }
            }
            return groups.OrderByDescending(g => new FileInfo(g[0]).Length).ToList();
        }

        public static string HashFile(string path)
        {
            try
            {
                using (FileStream fs = File.OpenRead(path))
                using (SHA256 sha = SHA256.Create())
                {
                    return Convert.ToBase64String(sha.ComputeHash(fs));
                }
            }
            catch { return null; }
        }

        public static void AddFolder(List<string> roots, string dir)
        {
            if (string.IsNullOrWhiteSpace(dir)) return;
            try
            {
                dir = dir.TrimEnd('\\');
                if (dir.Length == 0) return;
                if (Directory.Exists(dir) && !roots.Any(r => string.Equals(r, dir, StringComparison.OrdinalIgnoreCase))) roots.Add(dir);
            }
            catch { }
        }

        // La cartella corrisponde solo se il nome compatto inizia con il token (es. "AnyMP4 Studio"
        // -> "anymp4studio" inizia con "anymp4") o se una parola intera coincide col token.
        // In questo modo "Microsoft Visual Studio" non corrisponde a "anymp4" o ad altre parole generiche.
        public static bool FolderMatchesToken(string folderName, string low, string token)
        {
            string compact = Regex.Replace(low, @"[^a-z0-9]+", "");
            if (compact.Length == 0) return false;
            if (compact.StartsWith(token, StringComparison.Ordinal)) return true;
            string[] words = Regex.Split(low, @"[^a-z0-9]+");
            foreach (string w in words)
                if (w.Length >= 4 && string.Equals(w, token, StringComparison.Ordinal)) return true;
            return false;
        }

        public static void AddTokens(List<string> tokens, string text, int maxAdd)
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

        private static void Add(List<LeftoverItem> list, HashSet<string> seen, LeftoverItem item)
        {
            string key = item.Kind + "|" + item.Path;
            if (seen.Add(key)) list.Add(item);
        }
    }
}
