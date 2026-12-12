using System;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Serialization;

namespace GlockControl
{
    public class Settings
    {
        public int GamePort = 8080, ChatPort = 9338, SocketPort = 4301;
        public string DatabaseHost = "127.0.0.1", DatabaseUser = "root", DatabasePassword = "", DatabaseName = "darkorbit";
        public int DatabasePort = 3306;
        public bool CronEnabled, ScheduledRestart, CrashRestart, CloseToTray;
        public string CronUrl = "http://127.0.0.1/cronjobs/ranking";
        public int CronMinutes = 60, RestartHours = 6;
        public static string FilePath { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "control-settings.xml"); } }
        public void Validate()
        {
            var ports = new[] { GamePort, ChatPort, SocketPort };
            if (ports.Any(p => p < 1 || p > 65535) || ports.Distinct().Count() != 3) throw new ArgumentException("Üç port farklı ve 1–65535 arasında olmalı.");
            if (String.IsNullOrWhiteSpace(DatabaseHost) || DatabaseHost.Length > 255) throw new ArgumentException("Veritabanı sunucusunu girin.");
            if (DatabasePort < 1 || DatabasePort > 65535) throw new ArgumentException("Veritabanı portu 1–65535 arasında olmalı.");
            if (String.IsNullOrWhiteSpace(DatabaseUser) || DatabaseUser.Length > 128) throw new ArgumentException("Veritabanı kullanıcısını girin.");
            if (String.IsNullOrWhiteSpace(DatabaseName) || DatabaseName.Length > 128) throw new ArgumentException("Veritabanı adını girin.");
            if (CronMinutes < 1 || CronMinutes > 10080 || RestartHours < 1 || RestartHours > 720) throw new ArgumentException("Cron aralığı 1–10080 dakika, restart aralığı 1–720 saat olmalı.");
            Uri uri;
            if (CronEnabled && (!Uri.TryCreate(CronUrl, UriKind.Absolute, out uri) || (uri.Scheme != "http" && uri.Scheme != "https") || !String.IsNullOrEmpty(uri.UserInfo)))
                throw new ArgumentException("Geçerli bir HTTP/HTTPS cronjob URL'si girin.");
        }
        public static Settings Load()
        {
            if (!File.Exists(FilePath)) return new Settings();
            using (var stream = File.OpenRead(FilePath))
            { var result = (Settings)new XmlSerializer(typeof(Settings)).Deserialize(stream); result.Validate(); return result; }
        }
        public void Save()
        {
            Validate();
            SaveServerConfiguration();
            var temp = FilePath + ".tmp";
            using (var stream = File.Create(temp)) new XmlSerializer(typeof(Settings)).Serialize(stream, this);
            if (File.Exists(FilePath)) File.Replace(temp, FilePath, FilePath + ".bak");
            else File.Move(temp, FilePath);
        }

        private void SaveServerConfiguration()
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DarkOrbit.Server.exe.config");
            var document = new XmlDocument();
            if (File.Exists(path)) document.Load(path);
            else document.LoadXml("<configuration><startup><supportedRuntime version=\"v4.0\" sku=\".NETFramework,Version=v4.8\" /></startup><appSettings /></configuration>");
            var configuration = document.SelectSingleNode("/configuration");
            var appSettings = document.SelectSingleNode("/configuration/appSettings");
            if (appSettings == null) { appSettings = document.CreateElement("appSettings"); configuration.AppendChild(appSettings); }
            SetSetting(document, appSettings, "Database.Host", DatabaseHost.Trim());
            SetSetting(document, appSettings, "Database.Port", DatabasePort.ToString());
            SetSetting(document, appSettings, "Database.User", DatabaseUser.Trim());
            SetSetting(document, appSettings, "Database.Password", DatabasePassword ?? "");
            SetSetting(document, appSettings, "Database.Name", DatabaseName.Trim());
            var temp = path + ".tmp";
            document.Save(temp);
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
            else File.Move(temp, path);
        }

        private static void SetSetting(XmlDocument document, XmlNode appSettings, string key, string value)
        {
            var node = appSettings.SelectSingleNode("add[@key='" + key + "']");
            if (node == null) { node = document.CreateElement("add"); appSettings.AppendChild(node); }
            var keyAttribute = document.CreateAttribute("key"); keyAttribute.Value = key; node.Attributes.SetNamedItem(keyAttribute);
            var valueAttribute = document.CreateAttribute("value"); valueAttribute.Value = value; node.Attributes.SetNamedItem(valueAttribute);
        }
    }
}
