using System;
using System.IO;
using System.Xml.Serialization;

namespace MessagePopupTool
{
    public static class SettingsStore
    {
        private static readonly object _gate = new object();

        public static AppSettings Current { get; private set; } = new AppSettings();

        public static string SettingsPath
        {
            get
            {
                var dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "MessagePopupTool");
                return Path.Combine(dir, "settings.xml");
            }
        }

        public static void Load()
        {
            lock (_gate)
            {
                try
                {
                    var path = SettingsPath;
                    if (!File.Exists(path))
                    {
                        Current = new AppSettings();
                        Save(); // write defaults
                        return;
                    }

                    using (var fs = File.OpenRead(path))
                    {
                        var ser = new XmlSerializer(typeof(AppSettings));
                        Current = (AppSettings)ser.Deserialize(fs);
                        if (Current == null) Current = new AppSettings();
                    }
                }
                catch
                {
                    Current = new AppSettings();
                }
            }
        }

        public static void Save()
        {
            lock (_gate)
            {
                try
                {
                    var path = SettingsPath;
                    var dir = Path.GetDirectoryName(path);
                    if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                    using (var fs = File.Create(path))
                    {
                        var ser = new XmlSerializer(typeof(AppSettings));
                        ser.Serialize(fs, Current);
                    }
                }
                catch
                {
                    // ignore
                }
            }
        }
    }
}

