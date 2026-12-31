using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace Lellox
{
    public static class UwpTools
    {
        private static string RunPowerShell(string script, out string stderr, out int exitCode)
        {
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            ProcessStartInfo psi = new ProcessStartInfo("powershell.exe",
                "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + encoded);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = Encoding.UTF8;
            psi.StandardErrorEncoding = Encoding.UTF8;
            using (Process p = Process.Start(psi))
            {
                string stdout = p.StandardOutput.ReadToEnd();
                stderr = p.StandardError.ReadToEnd();
                p.WaitForExit();
                exitCode = p.ExitCode;
                return stdout;
            }
        }

        public static List<InstalledApp> GetUwpApps()
        {
            List<InstalledApp> result = new List<InstalledApp>();
            string script =
                "$ErrorActionPreference='SilentlyContinue'\n" +
                "Get-AppxPackage | ForEach-Object {\n" +
                "  $p = $_\n" +
                "  $dn = $p.Name\n" +
                "  try {\n" +
                "    $mp = Join-Path $p.InstallLocation 'AppxManifest.xml'\n" +
                "    if (Test-Path -LiteralPath $mp) {\n" +
                "      [xml]$x = Get-Content -LiteralPath $mp -Raw -ErrorAction Stop\n" +
                "      $d = [string]$x.Package.Properties.DisplayName\n" +
                "      if ($d -and -not $d.StartsWith('ms-resource:')) { $dn = $d }\n" +
                "    }\n" +
                "  } catch { }\n" +
                "  $f = @($dn, [string]$p.Version, [string]$p.Publisher, [string]$p.InstallLocation, [string]$p.PackageFullName, [string]$p.PackageFamilyName)\n" +
                "  $e = $f | ForEach-Object { [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes([string]$_)) }\n" +
                "  Write-Output ($e -join \"`t\")\n" +
                "}\n";
            string stderr;
            int exit;
            string stdout = RunPowerShell(script, out stderr, out exit);
            if (exit != 0 && string.IsNullOrEmpty(stdout))
                throw new InvalidOperationException("Get-AppxPackage non disponibile: " + (stderr ?? "").Trim());

            foreach (string rawLine in stdout.Split('\n'))
            {
                string line = rawLine.TrimEnd('\r').Trim();
                if (line.Length == 0) continue;
                string[] parts = line.Split('\t');
                if (parts.Length < 6) continue;
                try
                {
                    string name = DecodeB64(parts[0]);
                    string family = DecodeB64(parts[5]);
                    if (string.IsNullOrEmpty(name)) name = family;
                    InstalledApp app = new InstalledApp();
                    app.Name = name;
                    app.Version = DecodeB64(parts[1]);
                    app.Publisher = DecodeB64(parts[2]);
                    app.InstallLocation = DecodeB64(parts[3]);
                    app.PackageFullName = DecodeB64(parts[4]);
                    app.Architecture = "UWP";
                    app.AppType = "App Store";
                    app.SourceDisplay = "AppX (utente)";
                    app.RegistryPath = "AppX\\" + app.PackageFullName;
                    app.UninstallString = "Remove-AppxPackage -Package \"" + app.PackageFullName + "\"";
                    result.Add(app);
                }
                catch { }
            }
            return result;
        }

        private static string DecodeB64(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return Encoding.UTF8.GetString(Convert.FromBase64String(s));
        }

        public static bool RemovePackage(string packageFullName, out string message)
        {
            if (string.IsNullOrEmpty(packageFullName)) { message = "Pacchetto non valido."; return false; }
            string quoted = packageFullName.Replace("'", "''");
            string script = "$ErrorActionPreference='Stop'; Remove-AppxPackage -Package '" + quoted + "';";
            string stderr;
            int exit;
            string stdout = RunPowerShell(script, out stderr, out exit);
            if (exit == 0)
            {
                message = "Pacchetto rimosso: " + packageFullName;
                Util.Log(Util.LogFile(), "AppX rimosso: " + packageFullName);
                return true;
            }
            message = "Rimozione non riuscita (" + exit + "): " + ((stderr ?? "") + " " + (stdout ?? "")).Trim();
            return false;
        }

        public static bool RemoveAllUsers(string packageFullName, out string message)
        {
            string quoted = packageFullName.Replace("'", "''");
            string script = "$ErrorActionPreference='Stop'; Get-AppxPackage -AllUsers | Where-Object { $_.PackageFullName -eq '" + quoted + "' } | Remove-AppxPackage -AllUsers;";
            string stderr;
            int exit;
            string stdout = RunPowerShell(script, out stderr, out exit);
            if (exit == 0) { message = "Pacchetto rimosso per tutti gli utenti."; return true; }
            message = "Errore (" + exit + "): " + ((stderr ?? "") + " " + (stdout ?? "")).Trim();
            return false;
        }

        public static bool ResetPackage(string packageFullName, out string message)
        {
            string quoted = packageFullName.Replace("'", "''");
            string script = "$ErrorActionPreference='Stop'; Reset-AppxPackage -Package '" + quoted + "';";
            string stderr;
            int exit;
            string stdout = RunPowerShell(script, out stderr, out exit);
            if (exit == 0) { message = "Pacchetto ripristinato ai valori predefiniti."; return true; }
            message = "Errore (" + exit + "): " + ((stderr ?? "") + " " + (stdout ?? "")).Trim();
            return false;
        }
    }

    public static class ProcessTools
    {
        public static List<ProcessRow> GetProcesses()
        {
            List<ProcessRow> list = new List<ProcessRow>();
            foreach (Process p in Process.GetProcesses())
            {
                ProcessRow r = new ProcessRow();
                r.Pid = p.Id;
                try { r.Name = p.ProcessName; } catch { r.Name = "?"; }
                try { r.Memory = p.WorkingSet64; } catch { r.Memory = 0; }
                try { r.Path = p.MainModule != null ? p.MainModule.FileName : ""; } catch { r.Path = ""; }
                try { r.Title = p.MainWindowTitle; } catch { r.Title = ""; }
                try { r.StartTime = p.StartTime; } catch { }
                try { r.Responding = p.Responding; } catch { r.Responding = true; }
                r.SessionId = GetSessionId(p);
                list.Add(r);
            }
            return list.OrderByDescending(r => r.Memory).ToList();
        }

        private static int GetSessionId(Process p)
        {
            try { return p.SessionId; } catch { return -1; }
        }

        public static bool Kill(int pid, out string message)
        {
            try
            {
                using (Process p = Process.GetProcessById(pid))
                {
                    p.Kill();
                    p.WaitForExit(5000);
                }
                message = "Processo terminato.";
                Util.Log(Util.LogFile(), "Processo terminato: PID " + pid);
                return true;
            }
            catch (Exception ex) { message = "Errore: " + ex.Message; return false; }
        }

        public static bool OpenFolder(string path, out string message)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("explorer.exe", "\"" + path + "\"");
                psi.UseShellExecute = true;
                Process.Start(psi);
                message = "Cartella aperta.";
                return true;
            }
            catch (Exception ex) { message = "Errore: " + ex.Message; return false; }
        }

        public static bool OpenFileLocation(string filePath, out string message)
        {
            if (string.IsNullOrEmpty(filePath) || !System.IO.File.Exists(filePath))
            {
                message = "File non trovato.";
                return false;
            }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("explorer.exe", "/select,\"" + filePath + "\"");
                psi.UseShellExecute = true;
                Process.Start(psi);
                message = "Posizione aperta.";
                return true;
            }
            catch (Exception ex) { message = "Errore: " + ex.Message; return false; }
        }

        public static bool RunCommand(string exe, string args, out string message)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exe, args);
                psi.UseShellExecute = true;
                Process.Start(psi);
                message = "Comando avviato.";
                return true;
            }
            catch (Exception ex) { message = "Errore: " + ex.Message; return false; }
        }
    }

    public class ProcessRow
    {
        public int Pid;
        public string Name;
        public string Path;
        public string Title;
        public long Memory;
        public DateTime StartTime;
        public bool Responding;
        public int SessionId;

        public string MemoryDisplay { get { return Util.FormatBytes(Memory); } }
        public string StateDisplay { get { return Responding ? "OK" : "Non risponde"; } }
        public string StartDisplay { get { return StartTime == default(DateTime) ? "" : StartTime.ToString("yyyy-MM-dd HH:mm"); } }
    }

    public static class TaskTools
    {
        public static List<TaskEntry> GetTasks(out string error)
        {
            error = "";
            List<TaskEntry> list = new List<TaskEntry>();
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("schtasks.exe", "/query /fo CSV /v");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.StandardOutputEncoding = Encoding.UTF8;
                using (Process p = Process.Start(psi))
                {
                    string stdout = p.StandardOutput.ReadToEnd();
                    string stderr = p.StandardError.ReadToEnd();
                    p.WaitForExit();
                    if (p.ExitCode != 0 && string.IsNullOrEmpty(stdout)) { error = stderr.Trim(); return list; }
                    string[] lines = stdout.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                    if (lines.Length == 0) return list;
                    // Le intestazioni di schtasks sono localizzate: le colonne vengono lette per posizione
                    // (ordine stabile: HostName, TaskName, Next Run Time, Status, Logon Mode, Last Run Time,
                    // Last Result, Author, Task To Run).
                    string[] header = SplitCsv(lines[0]);
                    if (header.Length < 9) { error = "Formato di schtasks non riconosciuto."; return list; }
                    int iName = 1;
                    int iNext = 2;
                    int iStatus = 3;
                    int iAuthor = 7;
                    int iRun = 8;
                    string headerHost = Get(header, 0);
                    string headerTask = Get(header, iName);
                    for (int i = 1; i < lines.Length; i++)
                    {
                        string[] f = SplitCsv(lines[i]);
                        if (f.Length < 9) continue;
                        TaskEntry t = new TaskEntry();
                        t.Path = Get(f, iName);
                        // schtasks ripete periodicamente la riga di intestazione nell'output
                        if (string.Equals(t.Path, headerTask, StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(Get(f, 0), headerHost, StringComparison.OrdinalIgnoreCase)) continue;
                        t.Name = t.Path.Contains("\\") ? t.Path.Substring(t.Path.LastIndexOf('\\') + 1) : t.Path;
                        t.Status = Get(f, iStatus);
                        t.NextRun = Get(f, iNext);
                        t.Author = Get(f, iAuthor);
                        t.TaskToRun = Get(f, iRun);
                        if (string.IsNullOrEmpty(t.Name)) continue;
                        list.Add(t);
                    }
                }
            }
            catch (Exception ex) { error = ex.Message; }
            return list.OrderBy(t => t.Path, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public static bool RunTask(string taskPath, out string message)
        {
            return Exec("/run /tn \"" + taskPath + "\"", out message);
        }

        public static bool EndTask(string taskPath, out string message)
        {
            return Exec("/end /tn \"" + taskPath + "\"", out message);
        }

        public static bool DeleteTask(string taskPath, out string message)
        {
            return Exec("/delete /tn \"" + taskPath + "\" /f", out message);
        }

        private static bool Exec(string args, out string message)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("schtasks.exe", args);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    string so = p.StandardOutput.ReadToEnd();
                    string se = p.StandardError.ReadToEnd();
                    p.WaitForExit();
                    if (p.ExitCode == 0) { message = "Operazione completata."; return true; }
                    message = "Errore (" + p.ExitCode + "): " + ((se + " " + so).Trim());
                    return false;
                }
            }
            catch (Exception ex) { message = "Errore: " + ex.Message; return false; }
        }

        private static string[] SplitCsv(string line)
        {
            // schtasks /fo CSV racchiude ogni campo tra virgolette ma non raddoppia le virgolette
            // interne (es. ""C:\percorso\app.exe" /arg"): il separatore affidabile e la sequenza ",".
            if (line.Length >= 2 && line[0] == '"' && line[line.Length - 1] == '"')
            {
                string inner = line.Substring(1, line.Length - 2);
                string[] parts = inner.Split(new string[] { "\",\"" }, StringSplitOptions.None);
                if (parts.Length >= 9) return parts;
            }
            List<string> result = new List<string>();
            StringBuilder cur = new StringBuilder();
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; }
                    else inQuotes = !inQuotes;
                }
                else if (c == ',' && !inQuotes) { result.Add(cur.ToString()); cur.Length = 0; }
                else cur.Append(c);
            }
            result.Add(cur.ToString());
            return result.ToArray();
        }

        private static int IndexOf(string[] header, string name)
        {
            for (int i = 0; i < header.Length; i++)
                if (string.Equals(header[i].Trim(), name, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        private static string Get(string[] fields, int idx)
        {
            if (idx < 0 || idx >= fields.Length) return "";
            return fields[idx].Trim();
        }
    }
}
