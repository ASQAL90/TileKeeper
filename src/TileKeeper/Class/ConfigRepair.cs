using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace TileKeeper.Class
{
    internal enum ConfigRepairOutcome
    {
        Healthy,
        RestoredBackup,
        RepairedInPlace,
        RecreatedDefaults,
        Failed
    }

    /// <summary>
    /// Detects a config file the .NET configuration system cannot read or that is missing keys,
    /// and replaces/repairs it with a healthy backup or a fresh default file. Runs before the
    /// first AppSettings read so a malformed XML file cannot throw out of Program.Main and kill
    /// the process before the tray icon exists.
    ///
    /// Every path is a parameter so tests can use temporary files without touching the real
    /// %AppData% or the install directory.
    /// </summary>
    internal static class ConfigRepair
    {
        /// <summary>
        /// The config file .NET actually loaded for this process. AppDomain setup information is
        /// authoritative; Application.ExecutablePath can differ for ClickOnce/launcher scenarios
        /// and was the reason a repair could write a different file than the one being read.
        /// </summary>
        public static string ExeConfigPath()
        {
            try
            {
                string configured = AppDomain.CurrentDomain.SetupInformation.ConfigurationFile;
                if (!string.IsNullOrWhiteSpace(configured))
                    return configured;
            }
            catch
            {
                // Fall through to the entry assembly.
            }

            try
            {
                var entry = System.Reflection.Assembly.GetEntryAssembly();
                if (entry != null && !string.IsNullOrWhiteSpace(entry.Location))
                    return entry.Location + ".config";
            }
            catch
            {
                // Fall through to the base directory.
            }

            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                                AppDomain.CurrentDomain.FriendlyName + ".config");
        }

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
        /// True when the file is readable, declares the userSettings section, and contains
        /// every key the current 1.2.x build expects (except the LastVersion upgrade marker,
        /// which a 1.2.2 config does not have yet). A file that lost a chunk of its appSettings
        /// is well-formed XML but still unusable; it must not overwrite the last healthy
        /// AppData backup.
        /// </summary>
        public static bool IsHealthy(string path)
        {
            if (!IsReadable(path))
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

            if (!DeclaresUserSettings(document))
                return false;

            Dictionary<string, string> values = ReadAppSettings(document);
            if (values == null)
                return false;

            foreach (var pair in ConfigDefaults.All)
            {
                // LastVersion is the upgrade marker, not user data. A config written by 1.2.2
                // predates it; treating that as damage would archive a perfectly good file and
                // show the "restored backup" dialog on every normal upgrade. The migration in
                // TileKeeperForm adds and stamps it on first launch.
                if (string.Equals(pair.Key, "LastVersion", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!values.ContainsKey(pair.Key))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// True when a backup from an older 1.2.x build can be restored without losing the
        /// install's settings. It must be readable, declare the userSettings section, and
        /// contain the core program/screen keys; missing keys added by a newer build are filled
        /// in afterwards. This is deliberately looser than <see cref="IsHealthy"/> so an
        /// upgrade backup that predates a new key is still restorable.
        /// </summary>
        public static bool IsRestorable(string path)
        {
            if (!IsReadable(path))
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

            if (!DeclaresUserSettings(document))
                return false;

            Dictionary<string, string> values = ReadAppSettings(document);
            if (values == null)
                return false;

            string[] core = { "ProgramName", "ProgramPath", "CycleSeconds",
                              "Screen1", "Screen2", "Screen3", "Screen4" };
            foreach (string key in core)
                if (!values.ContainsKey(key))
                    return false;

            return true;
        }

        private static bool DeclaresUserSettings(XDocument document)
        {
            XElement root = document == null ? null : document.Root;
            if (root == null
                || !string.Equals(root.Name.LocalName, "configuration", StringComparison.OrdinalIgnoreCase))
                return false;

            XElement sections = root.Element("configSections");
            if (sections == null)
                return false;

            return sections.Elements("sectionGroup").Any(group =>
                string.Equals((string)group.Attribute("name"), "userSettings",
                              StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Reads every appSettings key. Duplicate keys keep the last value (the same value
        /// ConfigurationManager would have used) so a repair can still preserve user data.
        /// </summary>
        private static Dictionary<string, string> ReadAppSettings(XDocument document)
        {
            XElement root = document == null ? null : document.Root;
            if (root == null
                || !string.Equals(root.Name.LocalName, "configuration", StringComparison.OrdinalIgnoreCase))
                return null;

            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (XElement section in root.Descendants("appSettings"))
                foreach (XElement add in section.Elements("add"))
                {
                    string key = ((string)add.Attribute("key") ?? "").Trim();
                    if (key.Length == 0)
                        continue;
                    values[key] = (string)add.Attribute("value") ?? "";
                }
            return values;
        }

        private static Dictionary<string, string> TryReadAppSettings(string path)
        {
            try
            {
                return ReadAppSettings(XDocument.Load(path));
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Repairs <paramref name="configPath"/> in place. A damaged or incomplete file is
        /// archived first, then the healthy backup is restored; when no healthy backup exists
        /// the existing values are merged into a complete default file (values win over
        /// defaults). Returns <see cref="ConfigRepairOutcome.Failed"/> when even that cannot be
        /// written (for example a read-only install folder).
        /// </summary>
        public static ConfigRepairOutcome RepairStartup(string configPath, string backupPath,
                                                       string archiveDirectory)
        {
            bool existed = !string.IsNullOrWhiteSpace(configPath) && File.Exists(configPath);

            if (existed && IsHealthy(configPath))
            {
                NormalizeTimersInFile(configPath);
                return ConfigRepairOutcome.Healthy;
            }

            if (existed)
                ArchiveBroken(configPath, archiveDirectory);

            if (!string.IsNullOrWhiteSpace(backupPath) && IsRestorable(backupPath))
            {
                try
                {
                    CopyFileAtomic(backupPath, configPath);

                    // A backup from an older build may predate keys added since; keep its
                    // values and fill only the missing defaults.
                    Dictionary<string, string> restored = TryReadAppSettings(configPath);
                    if (restored != null)
                        EnsureDefaults(configPath, restored);

                    if (IsHealthy(configPath))
                    {
                        NormalizeTimersInFile(configPath);
                        return ConfigRepairOutcome.RestoredBackup;
                    }
                }
                catch (Exception ex)
                {
                    Logger.Log($"Could not restore config backup {backupPath}: {ex.Message}");
                }
            }

            // A readable but incomplete file (for example a config written by an older build,
            // or one whose configSections block was truncated) can still keep its values. Merge
            // them over the defaults instead of throwing them away.
            Dictionary<string, string> existing = existed ? TryReadAppSettings(configPath) : null;
            if (existing != null)
            {
                try
                {
                    EnsureDefaults(configPath, existing);
                    NormalizeTimersInFile(configPath);
                    if (IsHealthy(configPath))
                        return ConfigRepairOutcome.RepairedInPlace;
                }
                catch (Exception ex)
                {
                    Logger.Log($"Could not repair config {configPath} in place: {ex.Message}");
                }
            }

            try
            {
                EnsureDefaults(configPath, null);
                NormalizeTimersInFile(configPath);
                return IsHealthy(configPath)
                    ? ConfigRepairOutcome.RecreatedDefaults
                    : ConfigRepairOutcome.Failed;
            }
            catch (Exception ex)
            {
                Logger.Log($"Could not recreate config {configPath}: {ex.Message}");

                // A read-only config can still be read even though it cannot be completed.
                // Start with it rather than trapping the user in a repair-failed loop; Save
                // will report the write error later.
                if (existed && IsReadable(configPath))
                {
                    Logger.Log($"Config {configPath} is readable but could not be rewritten; continuing with existing values.");
                    return ConfigRepairOutcome.RepairedInPlace;
                }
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
        /// Values in <paramref name="preserve"/> win over the shipped defaults; unknown keys in
        /// that map are kept as well. The resulting file is a complete 1.2.x config, not just
        /// the minimal skeleton.
        /// </summary>
        public static void EnsureDefaults(string configPath)
        {
            EnsureDefaults(configPath, null);
        }

        public static void EnsureDefaults(string configPath, IDictionary<string, string> preserve)
        {
            string directory = Path.GetDirectoryName(configPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            // Build the complete file beside the target, then replace it in one step. A crash
            // or a read-only target therefore leaves the existing config untouched instead of
            // an empty skeleton.
            string temporary = configPath + ".tmp-" + Guid.NewGuid().ToString("N") + ".config";
            try
            {
                File.WriteAllText(temporary, ConfigDefaults.CreateConfigSkeleton());

                var map = new ExeConfigurationFileMap { ExeConfigFilename = temporary };
                Configuration config = ConfigurationManager.OpenMappedExeConfiguration(
                    map, ConfigurationUserLevel.None);

                foreach (var pair in ConfigDefaults.All)
                {
                    string value = pair.Value;
                    if (preserve != null && preserve.TryGetValue(pair.Key, out string existingValue))
                        value = existingValue;

                    if (config.AppSettings.Settings[pair.Key] == null)
                        config.AppSettings.Settings.Add(pair.Key, value);
                    else
                        config.AppSettings.Settings[pair.Key].Value = value;
                }

                if (preserve != null)
                    foreach (var pair in preserve)
                        if (config.AppSettings.Settings[pair.Key] == null)
                            config.AppSettings.Settings.Add(pair.Key, pair.Value);

                config.Save(ConfigurationSaveMode.Full);
                ReplaceFile(temporary, configPath);
            }
            finally
            {
                TryDelete(temporary);
            }
        }

        /// <summary>
        /// Clamps every invalid timer value (non-numeric, zero, negative, too large) to a usable
        /// 1..3600 value and writes the corrected file back. Returns the number of settings that
        /// changed. A read-only file is logged and skipped; the UI still shows the usable value.
        /// </summary>
        public static int NormalizeTimersInFile(string configPath)
        {
            int changed = 0;
            try
            {
                var map = new ExeConfigurationFileMap { ExeConfigFilename = configPath };
                Configuration config = ConfigurationManager.OpenMappedExeConfiguration(
                    map, ConfigurationUserLevel.None);

                changed += NormalizeTimer(config, "CycleSeconds", ConfigDefaults.DefaultCycleSeconds);
                changed += NormalizeTimer(config, "CycleKeepScreen", ConfigDefaults.DefaultCycleKeepScreen);
                changed += NormalizeTimer(config, "ResolutionCheckSeconds",
                                         ConfigDefaults.DefaultResolutionCheckSeconds);

                if (changed > 0)
                {
                    config.Save(ConfigurationSaveMode.Modified);
                    Logger.Log($"Normalized {changed} invalid timer value(s) in {configPath}.");
                }
            }
            catch (Exception ex)
            {
                Logger.Log($"Timer normalization skipped for {configPath}: {ex.Message}");
            }
            return changed;
        }

        private static int NormalizeTimer(Configuration config, string key, string fallback)
        {
            AppSettingsSection section = config.AppSettings;
            KeyValueConfigurationElement setting = section.Settings[key];
            string raw = setting == null ? null : setting.Value;

            int seconds = ConfigSanitizer.NormalizeCycleSeconds(
                raw, int.Parse(fallback), out bool corrected);
            if (!corrected)
                return 0;

            if (setting == null)
                section.Settings.Add(key, seconds.ToString());
            else
                setting.Value = seconds.ToString();

            Logger.Log($"{key} was not a valid 1..3600 value; using {seconds}.");
            return 1;
        }

        /// <summary>
        /// Deletes per-user Settings files that are not valid XML. TileKeeper now keeps
        /// LastVersion in app.config, but an old corrupted user.config must not be left where a
        /// future Settings read (or a downgrade) could trip over it again.
        /// </summary>
        public static void ArchiveInvalidUserConfigs()
        {
            try
            {
                string root = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    ProductFolderName());
                if (!Directory.Exists(root))
                    return;

                foreach (string file in Directory.GetFiles(root, "user.config", SearchOption.AllDirectories))
                {
                    try
                    {
                        XDocument.Load(file);
                    }
                    catch (Exception ex)
                    {
                        string archived = ArchiveBroken(file, Path.Combine(root, "broken"));
                        bool deleted = TryDelete(file);
                        Logger.Log($"Removed unreadable user config {file}"
                                   + (archived == null ? "" : $" (archived at {archived})")
                                   + (deleted ? "" : " (delete failed)")
                                   + $": {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Log($"User config scan skipped: {ex.Message}");
            }
        }

        private static string ProductFolderName()
        {
            try
            {
                var entry = System.Reflection.Assembly.GetEntryAssembly();
                if (entry != null)
                {
                    string name = Path.GetFileNameWithoutExtension(entry.Location);
                    if (!string.IsNullOrWhiteSpace(name))
                        return name;
                }
            }
            catch
            {
                // Fall through to the product name.
            }
            return "TileKeeper";
        }

        public static void CopyFileAtomic(string sourcePath, string destinationPath)
        {
            string directory = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            string temporary = destinationPath + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                File.Copy(sourcePath, temporary, overwrite: true);
                ReplaceFile(temporary, destinationPath);
            }
            finally
            {
                TryDelete(temporary);
            }
        }

        /// <summary>
        /// Replaces the destination in one step where the filesystem supports it. A crash
        /// during the write can therefore leave the old file intact instead of a truncated one.
        /// </summary>
        private static void ReplaceFile(string sourcePath, string destinationPath)
        {
            if (File.Exists(destinationPath))
            {
                try
                {
                    File.Replace(sourcePath, destinationPath, null);
                    return;
                }
                catch
                {
                    // File.Replace is not supported on every volume; fall back to Copy below.
                }
            }

            File.Copy(sourcePath, destinationPath, overwrite: true);
        }

        private static bool TryDelete(string path)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
                    File.Delete(path);
                return true;
            }
            catch
            {
                return false;
            }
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
