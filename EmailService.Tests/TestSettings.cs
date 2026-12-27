using System;
using System.Collections.Generic;
using System.Configuration;

namespace EmailService.Tests
{
    /// <summary>
    /// Overrides appSettings in the test host's configuration file and restores the original values on dispose.
    /// </summary>
    /// <remarks>
    /// ConfigurationManager.AppSettings is read-only at runtime, so the values are written to the
    /// exe configuration and the section is refreshed.
    /// </remarks>
    internal sealed class TestSettings : IDisposable
    {
        private static readonly string[] Keys =
        {
            "SmtpHost", "SmtpPort", "SmtpUsername", "SmtpPassword", "SmtpEnableSsl", "FromEmail", "ToEmail"
        };

        private readonly Dictionary<string, string> _original = new Dictionary<string, string>();

        public TestSettings()
        {
            Configuration config = OpenConfig();
            foreach (string key in Keys)
            {
                _original[key] = config.AppSettings.Settings[key]?.Value;
                config.AppSettings.Settings.Remove(key);
            }

            Save(config);
        }

        public TestSettings Set(string key, string value)
        {
            Configuration config = OpenConfig();
            Write(config, key, value);
            Save(config);
            return this;
        }

        private static Configuration OpenConfig()
        {
            return ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
        }

        private static void Write(Configuration config, string key, string value)
        {
            config.AppSettings.Settings.Remove(key);
            if (value != null)
            {
                config.AppSettings.Settings.Add(key, value);
            }
        }

        private static void Save(Configuration config)
        {
            config.Save(ConfigurationSaveMode.Modified);
            ConfigurationManager.RefreshSection("appSettings");
        }

        /// <summary>
        /// Configures a complete, valid set of settings pointing at a local SMTP server.
        /// </summary>
        public TestSettings UseServer(int port)
        {
            return Set("SmtpHost", "127.0.0.1")
                .Set("SmtpPort", port.ToString())
                .Set("SmtpUsername", "user@example.com")
                .Set("SmtpPassword", "secret-password")
                .Set("SmtpEnableSsl", "false")
                .Set("FromEmail", "from@example.com")
                .Set("ToEmail", "to@example.com");
        }

        public void Dispose()
        {
            Configuration config = OpenConfig();
            foreach (KeyValuePair<string, string> pair in _original)
            {
                Write(config, pair.Key, pair.Value);
            }

            Save(config);
        }
    }
}
