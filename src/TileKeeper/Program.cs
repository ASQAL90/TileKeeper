using TileKeeper.Class;
using System;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace TileKeeper
{
    /// <summary>
    /// Application entry point.
    /// </summary>
    static class Program
    {
        /// <summary>
        /// Creates the main form and starts the WinForms message loop.
        ///
        /// A named <see cref="Mutex"/> is acquired first so a second instance never performs
        /// config repair or starts a replacement process. If a second instance is launched, it
        /// shows an error and exits without creating a second tray icon or background threads.
        ///
        /// The DACL is set before any form or thread is created, so there is no window in which
        /// a user could kill the process before <c>Form1_Load</c> runs.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // "UniqueAppNameMutex" is session-wide; createdNew is true only for the first
            // instance. Hold it for the whole process lifetime (disposed at the end of Main).
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "UniqueAppNameMutex", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("Application is already running", "Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // Resolve the file .NET actually loads once, and use the same value for repair,
                // backup/restore and logging. Application.ExecutablePath + ".config" can point
                // somewhere else under ClickOnce, which made repairs invisible to the running
                // process and left the damaged file in place.
                string configPath = ConfigRepair.ExeConfigPath();
                Logger.Log($"Config path resolved to {configPath}.");
                Logger.Log($"Config backup path is {ConfigRepair.BackupPathFor(configPath)}.");

                // Remove only XML-invalid per-user Settings files. They are no longer used by
                // TileKeeper (LastVersion is in app.config), but a stale corrupt file must not
                // break a downgrade or a future Settings read.
                ConfigRepair.ArchiveInvalidUserConfigs();

                // Repair a missing, damaged, or incomplete config before anything reads
                // ConfigurationManager. A missing file now restores the healthy AppData backup
                // first instead of being replaced by a bare skeleton.
                if (!RepairConfigIfNeeded(configPath))
                    return;

                // Lock down the process before any form or thread is created, unless the user
                // opted out in app.config. A missing/invalid value keeps the protected behaviour.
                if (IsTerminateProtectionEnabled())
                    ProcessProtector.DenyTerminateForStandardUsers();
                else
                    Logger.Log("Process protection disabled in config; End Task remains available.");

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TileKeeperForm());
            }
        }

        /// <summary>
        /// Returns whether the process should deny End Task for standard users. Missing,
        /// empty, or unparseable config values keep the built-in protected behaviour so
        /// upgrading an older install never silently weakens the kiosk guard.
        /// </summary>
        private static bool IsTerminateProtectionEnabled()
        {
            string value = ConfigurationManager.AppSettings["EnableTerminateProtection"];
            return !bool.TryParse(value, out bool enabled) || enabled;
        }

        /// <summary>
        /// Verifies the config can be read and repairs a damaged/incomplete file before any
        /// AppSettings access. Returns false only when the file cannot be repaired, in which
        /// case starting with an unreadable config would crash later anyway.
        /// </summary>
        private static bool RepairConfigIfNeeded(string configPath)
        {
            ConfigRepairOutcome outcome;
            try
            {
                outcome = ConfigRepair.RepairStartup(
                    configPath,
                    ConfigRepair.BackupPathFor(configPath),
                    ConfigRepair.BrokenArchiveDirectory());
            }
            catch (Exception ex)
            {
                Logger.Log($"Config repair failed: {ex}");
                MessageBox.Show(
                    "Could not read or repair the configuration file. The program will close.\n\n" + ex.Message,
                    "Configuration Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            // The repair writes outside the default ConfigurationManager instance; refresh so
            // the first AppSettings read sees the restored/default values.
            ConfigurationManager.RefreshSection("appSettings");

            if (outcome == ConfigRepairOutcome.RestoredBackup)
            {
                Logger.Log($"Damaged config repaired from {ConfigRepair.BackupPathFor(configPath)}.");
                MessageBox.Show(
                    "TileKeeper found a damaged configuration file and restored the last saved backup.",
                    "Configuration Restored", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else if (outcome == ConfigRepairOutcome.RecreatedDefaults)
            {
                Logger.Log("Damaged config could not be restored; defaults were recreated.");
                MessageBox.Show(
                    "TileKeeper could not restore a backup. Default settings were applied.",
                    "Configuration Reset", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            else if (outcome == ConfigRepairOutcome.RepairedInPlace)
            {
                // A missing key/section is repaired silently; existing values were preserved.
                Logger.Log($"Config repaired in place at {configPath}.");
            }
            else if (outcome == ConfigRepairOutcome.Failed)
            {
                Logger.Log($"Config repair failed for {configPath}.");
                MessageBox.Show(
                    "TileKeeper could not repair the configuration file. Check that the program folder is writable, then start TileKeeper again.",
                    "Configuration Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            return true;
        }
    }
}
