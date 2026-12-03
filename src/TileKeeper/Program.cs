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

                // Repair a missing config in-process. Nothing has read ConfigurationManager yet,
                // so writing the file now lets the first later AppSettings read succeed. The old
                // Process.Start() relaunch could spawn a replacement on every launch (and, if the
                // config was on a read-only path, kept doing so) — it is intentionally removed.
                EnsureConfigFileExists();

                // A malformed file would otherwise throw out of IsTerminateProtectionEnabled()
                // below, before the form (and its warning dialog) is ever created. Repair it
                // here, while the configuration system has not cached the broken section yet.
                if (!RepairConfigIfNeeded())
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
        /// Recreates a missing exe.config in the current process. No new process is started:
        /// the configuration system reads the file lazily on first use, and this runs before
        /// any AppSettings access, so a plain write plus RefreshSection is sufficient. Removing
        /// the old relaunch also removes the source of repeated instance launches.
        /// </summary>
        private static void EnsureConfigFileExists()
        {
            string configPath = Application.ExecutablePath + ".config";
            if (File.Exists(configPath))
                return;

            try
            {
                File.WriteAllText(configPath, ConfigDefaults.CreateConfigSkeleton());
                ConfigurationManager.RefreshSection("appSettings");
                Logger.Log($"Recreated missing config at {configPath}.");
            }
            catch (Exception ex)
            {
                Logger.Log($"Could not recreate missing config at {configPath}: {ex.Message}");
                MessageBox.Show(
                    "Could not create the configuration file. The program will start with default settings.\n\n" + ex.Message,
                    "Configuration Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>
        /// Verifies the config can be read and repairs a damaged file before any AppSettings
        /// access. Returns false only when the file cannot be repaired, in which case starting
        /// with an unreadable config would crash later anyway.
        /// </summary>
        private static bool RepairConfigIfNeeded()
        {
            string configPath = Application.ExecutablePath + ".config";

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
