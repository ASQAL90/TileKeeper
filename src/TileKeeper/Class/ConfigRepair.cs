using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Xml.Linq;

namespace TileKeeper.Class
{
    internal enum ConfigRepairOutcome
    {
        Healthy,
        RestoredBackup,
        RecreatedDefaults,
        Failed
    }

    /// <summary>
    /// Detects a config file the .NET configuration system cannot read and replaces it with a
    /// healthy backup or a fresh default file. Runs before the first AppSettings read so a
    /// malformed XML file cannot throw out of Program.Main and kill the process before the tray
    /// icon exists.
    ///
    /// Every path is a parameter so tests can use temporary files without touching the real
    /// %AppData% or the install directory.
    /// </summary>
    internal static class ConfigRepair
    {
        /// <summary>
        /// True when the file exists, is well-formed XML, and can be opened as an exe config
        /// (which also catches duplicate appSettings keys and broken sections).
        /// </summary>
        public static bool IsReadable(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return false;

            XDocument document;
            try
            {
                document = XDocument.Load(path);
            }
            catch
            {
                return false;
            }

            try
            {
                // Duplicate <add key="..."> entries make the configuration system throw on the
                // first AppSettings read. Check them explicitly so every runtime behaves the
                // same way (Mono is more forgiving than the .NET Framework here).
                var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (XElement section in document.Descendants("appSettings"))
                    foreach (XElement add in section.Elements("add"))
                    {
                        string key = (string)add.Attribute("key");
                        if (!string.IsNullOrEmpty(key) && !keys.Add(key))
                            return false;
                    }
            }
            catch
            {
                return false;
            }

            try
            {
                var map = new ExeConfigurationFileMap { ExeConfigFilename = path };
                Configuration config = ConfigurationManager.OpenMappedExeConfiguration(
                    map, ConfigurationUserLevel.None);
                AppSettingsSection section = config.AppSettings;
                foreach (string key in section.Settings.AllKeys)
                {
                    if (section.Settings[key] == null)
                        return false;
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Repairs <paramref name="configPath"/> in place. A damaged file is archived first,
        /// then the healthy backup is restored; when no healthy backup exists the file is
        /// recreated with <see cref="ConfigDefaults"/>. Returns <see cref="ConfigRepairOutcome.Failed"/>
        /// when even the default file cannot be written (for example a read-only install folder).
        /// </summary>
        public static ConfigRepairOutcome RepairStartup(string configPath, string backupPath,
                                                       string archiveDirectory)
        {
            if (IsReadable(configPath))
                return ConfigRepairOutcome.Healthy;

            ArchiveBroken(configPath, archiveDirectory);

            if (!string.IsNullOrWhiteSpace(backupPath) && IsReadable(backupPath))
            {
                try
                {
                    string directory = Path.GetDirectoryName(configPath);
                    if (!string.IsNullOrEmpty(directory))
                        Directory.CreateDirectory(directory);

                    File.Copy(backupPath, configPath, overwrite: true);
                    if (IsReadable(configPath))
                        return ConfigRepairOutcome.RestoredBackup;
                }
                catch
                {
                    // Fall through to recreating defaults; the caller reports Failed if that
                    // also cannot be written.
                }
            }

            try
            {
                EnsureDefaults(configPath);
                return IsReadable(configPath)
                    ? ConfigRepairOutcome.RecreatedDefaults
                    : ConfigRepairOutcome.Failed;
            }
            catch
            {
                return ConfigRepairOutcome.Failed;
            }
        }

        /// <summary>
        /// Best-effort copy of a damaged config into <paramref name="archiveDirectory"/> so the
        /// user can inspect it later. A failed archive never blocks the repair.
        /// </summary>
        public static string ArchiveBroken(string configPath, string archiveDirectory)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(configPath) || !File.Exists(configPath))
                    return null;
                if (string.IsNullOrWhiteSpace(archiveDirectory))
                    return null;

                Directory.CreateDirectory(archiveDirectory);
                string destination = Path.Combine(
                    archiveDirectory,
                    Path.GetFileName(configPath) + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
                File.Copy(configPath, destination, overwrite: false);
                return destination;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Writes a fresh config skeleton and fills every key in <see cref="ConfigDefaults"/>.
        /// The resulting file is a complete 1.2.x config, not just the minimal skeleton.
        /// </summary>
        public static void EnsureDefaults(string configPath)
        {
            string directory = Path.GetDirectoryName(configPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            File.WriteAllText(configPath, ConfigDefaults.CreateConfigSkeleton());

            var map = new ExeConfigurationFileMap { ExeConfigFilename = configPath };
            Configuration config = ConfigurationManager.OpenMappedExeConfiguration(
                map, ConfigurationUserLevel.None);

            foreach (var pair in ConfigDefaults.All)
            {
                if (config.AppSettings.Settings[pair.Key] == null)
                    config.AppSettings.Settings.Add(pair.Key, pair.Value);
                else
                    config.AppSettings.Settings[pair.Key].Value = pair.Value;
            }

            config.Save(ConfigurationSaveMode.Full);
        }

        /// <summary>Backup location used for <paramref name="configPath"/> under %AppData%.</summary>
        public static string BackupPathFor(string configPath) =>
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "TileKeeper",
                Path.GetFileName(configPath));

        /// <summary>Folder that keeps copies of config files that could not be read.</summary>
        public static string BrokenArchiveDirectory() =>
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "TileKeeper",
                "broken");
    }
}
