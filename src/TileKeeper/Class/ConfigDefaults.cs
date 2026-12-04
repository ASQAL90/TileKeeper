using System.Collections.Generic;

namespace TileKeeper.Class
{
    /// <summary>
    /// One source of truth for the appSettings keys used by the 1.2.x config format and the
    /// values a fresh install should have. <see cref="Program"/> uses the skeleton to recreate
    /// a missing file, <see cref="ConfigRepair"/> writes the full set after a damaged config,
    /// and the form uses the same list for EnsureConfigKeys/ResetConfigToDefaults.
    /// </summary>
    internal static class ConfigDefaults
    {
        public const string DefaultCycleSeconds = "15";
        public const string DefaultCycleKeepScreen = "30";
        public const string DefaultResolutionCheckSeconds = "10";

        private static readonly List<KeyValuePair<string, string>> Entries = Build();

        public static IReadOnlyList<KeyValuePair<string, string>> All => Entries;

        /// <summary>
        /// Minimal, valid exe.config. It declares the userSettings section so older builds
        /// (which still keep LastVersion in %LocalAppData%) can read the repaired file too.
        /// The current build stores LastVersion in appSettings and never touches user.config.
        /// </summary>
        public static string CreateConfigSkeleton() =>
@"<?xml version=""1.0"" encoding=""utf-8""?>
<configuration>
  <configSections>
    <sectionGroup name=""userSettings"" type=""System.Configuration.UserSettingsGroup, System, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089"">
      <section name=""TileKeeper.Properties.Settings"" type=""System.Configuration.ClientSettingsSection, System, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089"" allowExeDefinition=""MachineToLocalUser"" requirePermission=""false""/>
    </sectionGroup>
  </configSections>
  <appSettings>
    <add key=""EnableTerminateProtection"" value=""True""/>
  </appSettings>
  <startup>
    <supportedRuntime version=""v4.0"" sku="".NETFramework,Version=v4.8""/>
  </startup>
  <userSettings>
    <TileKeeper.Properties.Settings>
      <setting name=""LastVersion"" serializeAs=""String"">
        <value/>
      </setting>
    </TileKeeper.Properties.Settings>
  </userSettings>
</configuration>
";

        private static List<KeyValuePair<string, string>> Build()
        {
            var defaults = new List<KeyValuePair<string, string>>
            {
                // Kept in app.config instead of Properties.Settings/user.config. The generated
                // user.config lives outside the install folder and was a recurring source of
                // "Unrecognized configuration section userSettings" startup loops.
                new KeyValuePair<string, string>("LastVersion", ""),
                new KeyValuePair<string, string>("ProgramName", ""),
                new KeyValuePair<string, string>("ProgramPath", ""),
                new KeyValuePair<string, string>("ProgramEnabled", ""),
                new KeyValuePair<string, string>("ProgramId", ""),
                new KeyValuePair<string, string>("CycleSeconds", DefaultCycleSeconds),
                new KeyValuePair<string, string>("EnablePersistRun", "False"),
                new KeyValuePair<string, string>("PositionProgramName", ""),
                new KeyValuePair<string, string>("PositionProgramMatchLargest", ""),
                new KeyValuePair<string, string>("PositionProgramEnabled", ""),
                new KeyValuePair<string, string>("PositionProgramId", ""),
                new KeyValuePair<string, string>("PositionMirrorSeeded", "False"),
                new KeyValuePair<string, string>("ScreenIdsMigrated", "True"),
                new KeyValuePair<string, string>("CycleKeepScreen", DefaultCycleKeepScreen),
                new KeyValuePair<string, string>("EnableCustomPosition", "False"),
                new KeyValuePair<string, string>("CpuUsage", ""),
                new KeyValuePair<string, string>("MemUsage", ""),
                new KeyValuePair<string, string>("EnableMonitoring", "False"),
                new KeyValuePair<string, string>("EnableResolutionHold", "False"),
                new KeyValuePair<string, string>("ResolutionWidth", "1920"),
                new KeyValuePair<string, string>("ResolutionHeight", "1080"),
                new KeyValuePair<string, string>("ResolutionCheckSeconds", DefaultResolutionCheckSeconds),
                new KeyValuePair<string, string>("EnableClickOnceIntranetZone", "False"),
                new KeyValuePair<string, string>("IntranetZoneManagedHosts", ""),
                new KeyValuePair<string, string>("EnableTerminateProtection", "True"),
                new KeyValuePair<string, string>("ClientSettingsProvider.ServiceUri", "")
            };

            for (int screen = 1; screen <= 4; screen++)
            {
                string n = screen.ToString();
                defaults.Add(new KeyValuePair<string, string>("Screen" + n, ""));
                defaults.Add(new KeyValuePair<string, string>("Screen" + n + "Slots", ""));
                defaults.Add(new KeyValuePair<string, string>("Screen" + n + "SlotPins", ""));
                defaults.Add(new KeyValuePair<string, string>("Screen" + n + "ReservedCells", ""));
                defaults.Add(new KeyValuePair<string, string>("Screen" + n + "AutoFit", "False"));
                defaults.Add(new KeyValuePair<string, string>("Screen" + n + "Borderless", "True"));
                defaults.Add(new KeyValuePair<string, string>("GridRows" + n, "1"));
                defaults.Add(new KeyValuePair<string, string>("GridCols" + n, "1"));
            }

            return defaults;
        }
    }
}
