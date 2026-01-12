using System;
using System.Configuration;
using System.IO;

namespace BiometricService
{
    public static class SettingsProvider
    {
        private static readonly AppSettingsSection _settings;
        public static string APIServer_Port = ConfigurationManager.AppSettings["API_ServerPort"];

        static SettingsProvider()
        {
            string settingsFile = ConfigurationManager.AppSettings["SettingsFile"];
            if (string.IsNullOrWhiteSpace(settingsFile)) throw new ConfigurationErrorsException("SettingsFile key is missing in App.config");
            string fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, settingsFile);
            if (!File.Exists(fullPath)) throw new FileNotFoundException("Settings.config not found", fullPath);
            ExeConfigurationFileMap map = new ExeConfigurationFileMap
            {
                ExeConfigFilename = fullPath
            };
            Configuration config = ConfigurationManager.OpenMappedExeConfiguration(map, ConfigurationUserLevel.None);
            _settings = config.AppSettings;
        }

        public static string Get(string key)
        {
            string value = _settings.Settings[key]?.Value;
            if (string.IsNullOrWhiteSpace(value)) throw new ConfigurationErrorsException($"Missing setting: {key}");
            return value;
        }
    }
}
