using System;
using System.Configuration;
using System.IO;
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

        private const string BrokenConfig = "<configuration><appSettings>";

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
        public void RepairStartup_HealthyConfigIsLeftAlone()
        {
            File.WriteAllText(_configPath, ValidConfig("42"));

            ConfigRepairOutcome outcome = ConfigRepair.RepairStartup(
                _configPath, _backupPath, _archiveDirectory);

            Assert.That(outcome, Is.EqualTo(ConfigRepairOutcome.Healthy));
            Assert.That(File.ReadAllText(_configPath), Does.Contain("value=\"42\""));
            Assert.That(Directory.Exists(_archiveDirectory), Is.False);
        }

        [Test]
        public void RepairStartup_RestoresHealthyBackupAndArchivesBrokenFile()
        {
            File.WriteAllText(_configPath, BrokenConfig);
            File.WriteAllText(_backupPath, ValidConfig("42"));

            ConfigRepairOutcome outcome = ConfigRepair.RepairStartup(
                _configPath, _backupPath, _archiveDirectory);

            Assert.That(outcome, Is.EqualTo(ConfigRepairOutcome.RestoredBackup));
            Assert.That(ConfigRepair.IsReadable(_configPath), Is.True);
            Assert.That(File.ReadAllText(_configPath), Does.Contain("value=\"42\""));
            Assert.That(Directory.GetFiles(_archiveDirectory), Has.Length.EqualTo(1),
                "the damaged file must be kept for inspection");
        }

        [Test]
        public void RepairStartup_WithoutBackupRecreatesEveryDefaultKey()
        {
            File.WriteAllText(_configPath, BrokenConfig);

            ConfigRepairOutcome outcome = ConfigRepair.RepairStartup(
                _configPath, _backupPath, _archiveDirectory);

            Assert.That(outcome, Is.EqualTo(ConfigRepairOutcome.RecreatedDefaults));
            Assert.That(ConfigRepair.IsReadable(_configPath), Is.True);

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
