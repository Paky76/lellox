using System;
using System.Collections.Generic;

namespace Lellox
{
    public class InstalledApp
    {
        public string Name;
        public string Version;
        public string Publisher;
        public string InstallDate;
        public string InstallLocation;
        public string UninstallString;
        public string QuietUninstallString;
        public string RegistrySubKey;
        public string HiveName;
        public int RegistryViewBits;
        public string Architecture;
        public string AppType;
        public string RegistryPath;
        public string SourceDisplay;
        public long EstimatedSizeKB;
        public string PackageFullName;
        public bool SystemComponent;
        public bool IsUpdate;

        public string SizeDisplay
        {
            get
            {
                if (EstimatedSizeKB <= 0) return "";
                double mb = EstimatedSizeKB / 1024.0;
                if (mb >= 1024.0) return (mb / 1024.0).ToString("0.##") + " GB";
                return mb.ToString("0.#") + " MB";
            }
        }

        public string UninstallDisplay
        {
            get
            {
                if (AppType == "App Store") return "Remove-AppxPackage -Package \"" + PackageFullName + "\"";
                return UninstallString ?? "";
            }
        }

        public string Signature
        {
            get { return (Name ?? "") + "|" + (Version ?? "") + "|" + (Publisher ?? "") + "|" + (RegistryPath ?? ""); }
        }
    }

    public class LeftoverItem
    {
        public string Kind;
        public string Path;
        public string Details;
        public string SizeDisplay;
        public long SizeBytes;
        public string HiveName;
        public string RegistrySubKey;
        public int RegistryViewBits;

        public bool IsRegistry { get { return Kind != null && Kind.StartsWith("Chiave"); } }
        public bool IsDirectory { get { return Kind == "Cartella"; } }
        public bool IsFile { get { return Kind == "File" || Kind == "Scorciatoia"; } }
    }

    public class StartupEntry
    {
        public string Name;
        public string Command;
        public string Location;
        public string HiveName;
        public string SubKey;
        public string ValueName;
        public string FilePath;
        public bool Enabled;
        public string Kind;

        public string StateDisplay { get { return Enabled ? "Attivo" : "Disattivato"; } }
    }

    public class ServiceEntry
    {
        public string Name;
        public string DisplayName;
        public string Status;
        public string StartType;
        public string Description;
        public string Account;

        public bool CanStart { get { return Status == "Stopped"; } }
        public bool CanStop { get { return Status == "Running"; } }
    }

    public class TaskEntry
    {
        public string Name;
        public string Path;
        public string Status;
        public string NextRun;
        public string Author;
        public string TaskToRun;
    }

    public class JunkItem
    {
        public string Category;
        public string Path;
        public long SizeBytes;
        public int FileCount;
        public bool IsDirectory;
        public bool IsSafe;
        public bool IsRecycleBin;

        public string SizeDisplay { get { return FileTools.FormatBytes(SizeBytes); } }
    }

    public class BackupItem
    {
        public string FilePath;
        public string Target;
        public string Kind;
        public DateTime Created;
        public long SizeBytes;

        public string SizeDisplay { get { return FileTools.FormatBytes(SizeBytes); } }
    }

    public class SnapshotEntry
    {
        public string Name;
        public string Version;
        public string Publisher;
        public string Key;
        public string Kind;

        public string Signature { get { return (Name ?? "") + "|" + (Version ?? "") + "|" + (Key ?? ""); } }
    }

    public class DiffEntry
    {
        public string Change;
        public string Name;
        public string Version;
        public string Publisher;
        public string Key;
    }

    public class LargeFileItem
    {
        public string Path;
        public long SizeBytes;
        public DateTime Modified;

        public string SizeDisplay { get { return FileTools.FormatBytes(SizeBytes); } }
    }

    public class EmptyFolderItem
    {
        public string Path;
        public DateTime Modified;
    }
}
