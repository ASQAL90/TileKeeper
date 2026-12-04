using System;
using System.Configuration;
using System.IO;
using System.Security;
using System.Text;
using NUnit.Framework;
using TileKeeper.Class;

namespace TileKeeper.Tests
{
    /// <summary>
    /// Temp-file tests for startup config recovery. They never touch the real %AppData% or the
    /// installed TileKeeper.exe.config: every path is passed explicitly.
    /// </summary>
    [TestFixture]
    public class ConfigRepairTests
    {
        private string _directory;
        private string _configPath;
        private string _backupPath;
        private string _archiveDirectory;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(
                Path.GetTempPath(), "TileKeeperTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);

            _configPath = Path.Combine(_directory, "TileKeeper.exe.config");
            _backupPath = Path.Combine(_directory, "backup", "TileKeeper.exe.config");
            _archiveDirectory = Path.Combine(_directory, "broken");
            Directory.CreateDirectory(Path.GetDirectoryName(_backupPath));
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                Directory.Delete(_directory, recursive: true);
            }
            catch
            {
                // Best effort; a locked temp file must not fail the test run.
            }
        }

        private static string ValidConfig(string cycleSeconds = "15") =>
            "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n" +
            "<configuration>\r\n" +
            "  <appSettings>\r\n" +
            "    <add key=\"CycleSeconds\" value=\"" + cycleSeconds + "\"/>\r\n" +
            "  </appSettings>\r\n" +
            "</configuration>\r\n";

        /// <summary>
        /// A complete config in the shape the 1.2.3 build expects: the userSettings section
        /// declaration plus every key from ConfigDefaults.
        /// </summary>
        private static string CompleteConfig(string cycleSeconds = "15")
        {
            var text = new StringBuilder();
            text.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
            text.AppendLine("<configuration>");
            text.AppendLine("  <configSections>");
            text.AppendLine("    <sectionGroup name=\"userSettings\" type=\"System.Configuration.UserSettingsGroup, System, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089\">");
            text.AppendLine("      <section name=\"TileKeeper.Properties.Settings\" type=\"System.Configuration.ClientSettingsSection, System, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089\" allowExeDefinition=\"MachineToLocalUser\" requirePermission=\"false\"/>");
            text.AppendLine("    </sectionGroup>");
            text.AppendLine("  </configSections>");
            text.AppendLine("  <appSettings>");
            foreach (var pair in ConfigDefaults.All)
            {
                string value = pair.Key == "CycleSeconds" ? cycleSeconds : pair.Value;
                text.AppendLine("    <add key=\"" + pair.Key + "\" value=\""
                                + SecurityElement.Escape(value) + "\"/>");
            }
            text.AppendLine("  </appSettings>");
            text.AppendLine("  <startup>");
            text.AppendLine("    <supportedRuntime version=\"v4.0\" sku=\".NETFramework,Version=v4.8\"/>");
            text.AppendLine("  </startup>");
            text.AppendLine("  <userSettings>");
            text.AppendLine("    <TileKeeper.Properties.Settings>");
            text.AppendLine("      <setting name=\"LastVersion\" serializeAs=\"String\">");
            text.AppendLine("        <value/>");
            text.AppendLine("      </setting>");
            text.AppendLine("    </TileKeeper.Properties.Settings>");
            text.AppendLine("  </userSettings>");
            text.AppendLine("</configuration>");
            return text.ToString();
        }

        private const string BrokenConfig = "<configuration><appSettings>";

        private static string ReadSetting(string path, string key)
        {
            var map = new ExeConfigurationFileMap { ExeConfigFilename = path };
            Configuration config = ConfigurationManager.OpenMappedExeConfiguration(
                map, ConfigurationUserLevel.None);
            KeyValueConfigurationElement setting = config.AppSettings.Settings[key];
            return setting == null ? null : setting.Value;
        }

        private static void WriteSetting(string path, string key, string value)
        {
            var map = new ExeConfigurationFileMap { ExeConfigFilename = path };
            Configuration config = ConfigurationManager.OpenMappedExeConfiguration(
                map, ConfigurationUserLevel.None);
            if (config.AppSettings.Settings[key] == null)
                config.AppSettings.Settings.Add(key, value);
            else
                config.AppSettings.Settings[key].Value = value;
            config.Save(ConfigurationSaveMode.Modified);
        }

        [Test]
        public void ShippedAppConfig_ContainsEveryDefaultKey()
        {
            string path = FindSourceFile(Path.Combine("src", "TileKeeper", "App.config"));
            Assert.That(path, Is.Not.Null,
                "could not locate src/TileKeeper/App.config from the test directory");

            string text = File.ReadAllText(path);
            foreach (var pair in ConfigDefaults.All)
                Assert.That(text, Does.Contain("key=\"" + pair.Key + "\""),
                    "shipped App.config is missing " + pair.Key);
        }

        private static string FindSourceFile(string relativePath)
        {
            var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (directory != null)
            {
                string candidate = Path.Combine(directory.FullName, relativePath);
                if (File.Exists(candidate))
                    return candidate;
                directory = directory.Parent;
            }
            return null;
        }

        [Test]
        public void IsReadable_AcceptsValidConfig()
        {
            File.WriteAllText(_configPath, ValidConfig());
            Assert.That(ConfigRepair.IsReadable(_configPath), Is.True);
        }

        [Test]
        public void IsReadable_RejectsMissingEmptyAndMalformedFiles()
        {
            Assert.That(ConfigRepair.IsReadable(Path.Combine(_directory, "missing.config")), Is.False);

            File.WriteAllText(_configPath, "");
            Assert.That(ConfigRepair.IsReadable(_configPath), Is.False);

            File.WriteAllText(_configPath, BrokenConfig);
            Assert.That(ConfigRepair.IsReadable(_configPath), Is.False);
        }

        [Test]
        public void IsReadable_RejectsDuplicateAppSettingsKeys()
        {
            File.WriteAllText(_configPath,
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n" +
                "<configuration>\r\n" +
                "  <appSettings>\r\n" +
                "    <add key=\"CycleSeconds\" value=\"15\"/>\r\n" +
                "    <add key=\"CycleSeconds\" value=\"30\"/>\r\n" +
                "  </appSettings>\r\n" +
                "</configuration>\r\n");

            Assert.That(ConfigRepair.IsReadable(_configPath), Is.False);
        }

        [Test]
        public void IsHealthy_RequiresEveryDefaultKeyAndTheUserSettingsSection()
        {
            File.WriteAllText(_configPath, CompleteConfig());
            Assert.That(ConfigRepair.IsHealthy(_configPath), Is.True);

            File.WriteAllText(_configPath, ValidConfig());
            Assert.That(ConfigRepair.IsHealthy(_configPath), Is.False,
                "a config missing almost every key is not a safe backup source");
        }

        [Test]
        public void IsHealthy_ToleratesMissingLastVersionUpgradeMarker()
        {
            var text = new StringBuilder(CompleteConfig());
            text.Replace("    <add key=\"LastVersion\" value=\"\"/>\r\n", "")
                .Replace("    <add key=\"LastVersion\" value=\"\"/>\n", "");
            File.WriteAllText(_configPath, text.ToString());

            Assert.That(ConfigRepair.IsHealthy(_configPath), Is.True,
                "a config written by 1.2.2 predates the LastVersion appSetting");
        }

        [Test]
        public void IsRestorable_AcceptsAnOlderConfigWithCoreKeys()
        {
            File.WriteAllText(_configPath,
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n" +
                "<configuration>\r\n" +
                "  <configSections>\r\n" +
                "    <sectionGroup name=\"userSettings\" type=\"System.Configuration.UserSettingsGroup, System, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089\"/>\r\n" +
                "  </configSections>\r\n" +
                "  <appSettings>\r\n" +
                "    <add key=\"ProgramName\" value=\"viewer.exe\"/>\r\n" +
                "    <add key=\"ProgramPath\" value=\"C:\\viewer.exe\"/>\r\n" +
                "    <add key=\"CycleSeconds\" value=\"7\"/>\r\n" +
                "    <add key=\"Screen1\" value=\"id-1\"/>\r\n" +
                "    <add key=\"Screen2\" value=\"\"/>\r\n" +
                "    <add key=\"Screen3\" value=\"\"/>\r\n" +
                "    <add key=\"Screen4\" value=\"\"/>\r\n" +
                "  </appSettings>\r\n" +
                "</configuration>\r\n");

            Assert.That(ConfigRepair.IsRestorable(_configPath), Is.True,
                "a backup from an older build may only be missing newly added keys");

            File.WriteAllText(_configPath, ValidConfig());
            Assert.That(ConfigRepair.IsRestorable(_configPath), Is.False,
                "one stray key is not enough to call a file restorable");
        }

        [Test]
        public void RepairStartup_HealthyConfigIsLeftAlone()
        {
            File.WriteAllText(_configPath, CompleteConfig("42"));

            ConfigRepairOutcome outcome = ConfigRepair.RepairStartup(
                _configPath, _backupPath, _archiveDirectory);

            Assert.That(outcome, Is.EqualTo(ConfigRepairOutcome.Healthy));
            Assert.That(ReadSetting(_configPath, "CycleSeconds"), Is.EqualTo("42"));
            Assert.That(Directory.Exists(_archiveDirectory), Is.False);
        }

        [Test]
        public void RepairStartup_ConfigWithoutUpgradeMarkerIsNotTreatedAsDamaged()
        {
            var text = new StringBuilder(CompleteConfig());
            text.Replace("    <add key=\"LastVersion\" value=\"\"/>\r\n", "")
                .Replace("    <add key=\"LastVersion\" value=\"\"/>\n", "");
            File.WriteAllText(_configPath, text.ToString());

            ConfigRepairOutcome outcome = ConfigRepair.RepairStartup(
                _configPath, _backupPath, _archiveDirectory);

            Assert.That(outcome, Is.EqualTo(ConfigRepairOutcome.Healthy));
            Assert.That(Directory.Exists(_archiveDirectory), Is.False,
                "a normal 1.2.2 upgrade must not archive its config as broken");
        }

        [Test]
        public void RepairStartup_HealthyConfigWithInvalidTimerIsNormalizedAndWritten()
        {
            File.WriteAllText(_configPath, CompleteConfig("abc"));

            ConfigRepairOutcome outcome = ConfigRepair.RepairStartup(
                _configPath, _backupPath, _archiveDirectory);

            Assert.That(outcome, Is.EqualTo(ConfigRepairOutcome.Healthy));
            Assert.That(ReadSetting(_configPath, "CycleSeconds"),
                Is.EqualTo(ConfigDefaults.DefaultCycleSeconds));
            Assert.That(ConfigRepair.IsHealthy(_configPath), Is.True,
                "normalizing a timer must not strip the config sections or other keys");
        }

        [Test]
        public void RepairStartup_RestoresHealthyBackupAndArchivesBrokenFile()
        {
            File.WriteAllText(_configPath, BrokenConfig);
            File.WriteAllText(_backupPath, CompleteConfig("42"));

            ConfigRepairOutcome outcome = ConfigRepair.RepairStartup(
                _configPath, _backupPath, _archiveDirectory);

            Assert.That(outcome, Is.EqualTo(ConfigRepairOutcome.RestoredBackup));
            Assert.That(ConfigRepair.IsHealthy(_configPath), Is.True);
            Assert.That(ReadSetting(_configPath, "CycleSeconds"), Is.EqualTo("42"));
            Assert.That(Directory.GetFiles(_archiveDirectory), Has.Length.EqualTo(1),
                "the damaged file must be kept for inspection");
        }

        [Test]
        public void RepairStartup_MissingConfigRestoresHealthyBackup()
        {
            File.WriteAllText(_backupPath, CompleteConfig("42"));

            ConfigRepairOutcome outcome = ConfigRepair.RepairStartup(
                _configPath, _backupPath, _archiveDirectory);

            Assert.That(outcome, Is.EqualTo(ConfigRepairOutcome.RestoredBackup));
            Assert.That(File.Exists(_configPath), Is.True);
            Assert.That(ReadSetting(_configPath, "CycleSeconds"), Is.EqualTo("42"));
            Assert.That(Directory.Exists(_archiveDirectory), Is.False);
        }

        [Test]
        public void RepairStartup_MissingConfigWithoutBackupCreatesCompleteDefaults()
        {
            ConfigRepairOutcome outcome = ConfigRepair.RepairStartup(
                _configPath, _backupPath, _archiveDirectory);

            Assert.That(outcome, Is.EqualTo(ConfigRepairOutcome.RecreatedDefaults));
            Assert.That(File.Exists(_configPath), Is.True);
            Assert.That(ConfigRepair.IsHealthy(_configPath), Is.True);
            Assert.That(ReadSetting(_configPath, "CycleSeconds"),
                Is.EqualTo(ConfigDefaults.DefaultCycleSeconds));
            Assert.That(Directory.Exists(_archiveDirectory), Is.False);
        }

        [Test]
        public void RepairStartup_IncompleteConfigRestoresHealthyBackup()
        {
            File.WriteAllText(_configPath, ValidConfig("7"));
            File.WriteAllText(_backupPath, CompleteConfig("42"));

            ConfigRepairOutcome outcome = ConfigRepair.RepairStartup(
                _configPath, _backupPath, _archiveDirectory);

            Assert.That(outcome, Is.EqualTo(ConfigRepairOutcome.RestoredBackup));
            Assert.That(ConfigRepair.IsHealthy(_configPath), Is.True);
            Assert.That(ReadSetting(_configPath, "CycleSeconds"), Is.EqualTo("42"));
        }

        [Test]
        public void RepairStartup_IncompleteConfigWithoutBackupPreservesExistingValues()
        {
            File.WriteAllText(_configPath, ValidConfig("7"));

            ConfigRepairOutcome outcome = ConfigRepair.RepairStartup(
                _configPath, _backupPath, _archiveDirectory);

            Assert.That(outcome, Is.EqualTo(ConfigRepairOutcome.RepairedInPlace));
            Assert.That(ConfigRepair.IsHealthy(_configPath), Is.True);
            Assert.That(ReadSetting(_configPath, "CycleSeconds"), Is.EqualTo("7"),
                "existing values must win over defaults when repairing in place");

            var map = new ExeConfigurationFileMap { ExeConfigFilename = _configPath };
            Configuration config = ConfigurationManager.OpenMappedExeConfiguration(
                map, ConfigurationUserLevel.None);
            foreach (var pair in ConfigDefaults.All)
                Assert.That(config.AppSettings.Settings[pair.Key], Is.Not.Null,
                    "missing default key: " + pair.Key);
        }

        [Test]
        public void RepairStartup_WithoutBackupRecreatesEveryDefaultKey()
        {
            File.WriteAllText(_configPath, BrokenConfig);

            ConfigRepairOutcome outcome = ConfigRepair.RepairStartup(
                _configPath, _backupPath, _archiveDirectory);

            Assert.That(outcome, Is.EqualTo(ConfigRepairOutcome.RecreatedDefaults));
            Assert.That(ConfigRepair.IsHealthy(_configPath), Is.True);

            var map = new ExeConfigurationFileMap { ExeConfigFilename = _configPath };
            Configuration config = ConfigurationManager.OpenMappedExeConfiguration(
                map, ConfigurationUserLevel.None);

            foreach (var pair in ConfigDefaults.All)
            {
                Assert.That(config.AppSettings.Settings[pair.Key], Is.Not.Null,
                    "missing default key: " + pair.Key);
                Assert.That(config.AppSettings.Settings[pair.Key].Value,
                    Is.EqualTo(pair.Value), "wrong default for " + pair.Key);
            }
        }

        [Test]
        public void RepairStartup_UnreadableBackupIsIgnored()
        {
            File.WriteAllText(_configPath, BrokenConfig);
            File.WriteAllText(_backupPath, BrokenConfig);

            ConfigRepairOutcome outcome = ConfigRepair.RepairStartup(
                _configPath, _backupPath, _archiveDirectory);

            Assert.That(outcome, Is.EqualTo(ConfigRepairOutcome.RecreatedDefaults));
            Assert.That(File.ReadAllText(_backupPath), Is.EqualTo(BrokenConfig),
                "a broken backup must never be overwritten by the repair");
        }

        [Test]
        public void RepairStartup_IncompleteBackupIsIgnored()
        {
            File.WriteAllText(_configPath, BrokenConfig);
            File.WriteAllText(_backupPath, ValidConfig("7"));

            ConfigRepairOutcome outcome = ConfigRepair.RepairStartup(
                _configPath, _backupPath, _archiveDirectory);

            Assert.That(outcome, Is.EqualTo(ConfigRepairOutcome.RecreatedDefaults));
            Assert.That(File.ReadAllText(_backupPath), Is.EqualTo(ValidConfig("7")),
                "an incomplete backup must not replace the damaged config");
        }

        [Test]
        public void NormalizeTimersInFile_ClampsAndWritesAllThreeTimers()
        {
            File.WriteAllText(_configPath, CompleteConfig());
            WriteSetting(_configPath, "CycleSeconds", "abc");
            WriteSetting(_configPath, "CycleKeepScreen", "0");
            WriteSetting(_configPath, "ResolutionCheckSeconds", "9999999999");

            int changed = ConfigRepair.NormalizeTimersInFile(_configPath);

            Assert.That(changed, Is.EqualTo(3));
            Assert.That(ReadSetting(_configPath, "CycleSeconds"),
                Is.EqualTo(ConfigDefaults.DefaultCycleSeconds));
            Assert.That(ReadSetting(_configPath, "CycleKeepScreen"),
                Is.EqualTo(ConfigSanitizer.MinCycleSeconds.ToString()));
            Assert.That(ReadSetting(_configPath, "ResolutionCheckSeconds"),
                Is.EqualTo(ConfigSanitizer.MaxCycleSeconds.ToString()));
        }

        [Test]
        public void ArchiveBroken_KeepsOriginalFile()
        {
            File.WriteAllText(_configPath, BrokenConfig);

            string archived = ConfigRepair.ArchiveBroken(_configPath, _archiveDirectory);

            Assert.That(archived, Is.Not.Null);
            Assert.That(File.Exists(archived), Is.True);
            Assert.That(File.ReadAllText(archived), Is.EqualTo(BrokenConfig));
            Assert.That(File.ReadAllText(_configPath), Is.EqualTo(BrokenConfig),
                "archiving copies, it does not move the original");
        }
    }
}
