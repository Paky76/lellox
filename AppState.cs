using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Lellox
{
    public static class AppState
    {
        private static List<InstalledApp> _apps;
        private static DateTime _loaded = DateTime.MinValue;

        public static List<InstalledApp> Apps
        {
            get
            {
                if (_apps == null) Load(false);
                return _apps;
            }
        }

        public static DateTime LoadedAt { get { return _loaded; } }

        public static void Load(bool includeUwp)
        {
            List<InstalledApp> apps = RegistryTools.GetInstalledPrograms();
            if (includeUwp)
            {
                try
                {
                    foreach (InstalledApp u in UwpTools.GetUwpApps())
                    {
                        bool dup = apps.Any(a => string.Equals(a.Name, u.Name, StringComparison.OrdinalIgnoreCase) &&
                                                 string.Equals(a.Version, u.Version, StringComparison.OrdinalIgnoreCase));
                        if (!dup) apps.Add(u);
                    }
                }
                catch { }
                apps = apps.OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase).ToList();
            }
            _apps = apps;
            _loaded = DateTime.Now;
        }

        public static void Invalidate() { _apps = null; }

        public static List<InstalledApp> Filter(string text)
        {
            List<InstalledApp> apps = Apps;
            if (string.IsNullOrWhiteSpace(text)) return apps;
            string f = text.Trim().ToLowerInvariant();
            return apps.Where(a =>
                ((a.Name ?? "") + " " + (a.Version ?? "") + " " + (a.Publisher ?? "") + " " +
                 (a.InstallLocation ?? "") + " " + (a.SourceDisplay ?? "")).ToLowerInvariant().Contains(f)).ToList();
        }

        public static string SettingsFile()
        {
            return Path.Combine(Util.GetDataDir(), "settings.ini");
        }

        public static Dictionary<string, string> Settings
        {
            get { return LoadSettings(); }
        }

        public static Dictionary<string, string> LoadSettings()
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string file = SettingsFile();
                if (!File.Exists(file))
                {
                    d["includeUwp"] = "false";
                    d["showSystemComponents"] = "false";
                    d["showUpdates"] = "true";
                    d["confirmDelete"] = "true";
                    d["logEnabled"] = "true";
                    d["scanMinSizeMb"] = "100";
                    return d;
                }
                foreach (string line in File.ReadAllLines(file))
                {
                    string l = line.Trim();
                    if (l.Length == 0 || l.StartsWith("#") || l.StartsWith(";")) continue;
                    int i = l.IndexOf('=');
                    if (i <= 0) continue;
                    d[l.Substring(0, i).Trim()] = l.Substring(i + 1).Trim();
                }
            }
            catch { }
            return d;
        }

        public static void SaveSettings(Dictionary<string, string> d)
        {
            try
            {
                List<string> lines = new List<string>();
                lines.Add("# Uninstaller Lellox V1.0 - impostazioni");
                foreach (KeyValuePair<string, string> kv in d.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
                    lines.Add(kv.Key + "=" + kv.Value);
                File.WriteAllLines(SettingsFile(), lines.ToArray());
            }
            catch { }
        }

        public static bool GetBool(string key, bool def)
        {
            Dictionary<string, string> d = LoadSettings();
            string v;
            if (!d.TryGetValue(key, out v)) return def;
            bool r;
            return bool.TryParse(v, out r) ? r : def;
        }

        public static int GetInt(string key, int def)
        {
            Dictionary<string, string> d = LoadSettings();
            string v;
            if (!d.TryGetValue(key, out v)) return def;
            int r;
            return int.TryParse(v, out r) ? r : def;
        }
    }
}
