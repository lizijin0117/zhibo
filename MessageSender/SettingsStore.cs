using System;
using System.IO;
using System.Xml.Serialization;

namespace MessageSender
{
    public static class SettingsStore
    {
        public static SenderSettings Current { get; private set; } = new SenderSettings();

        private static string PathFile
        {
            get
            {
                var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MessageSender");
                return Path.Combine(dir, "settings.xml");
            }
        }

        public static void Load()
        {
            try
            {
                if (!File.Exists(PathFile))
                {
                    Save();
                    return;
                }

                using (var fs = File.OpenRead(PathFile))
                {
                    var serializer = new XmlSerializer(typeof(SenderSettings));
                    var loaded = serializer.Deserialize(fs) as SenderSettings;
                    if (loaded != null) Current = loaded;
                }
            }
            catch
            {
                Current = new SenderSettings();
            }
        }

        public static void Save()
        {
            try
            {
                var dir = System.IO.Path.GetDirectoryName(PathFile);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                using (var fs = File.Create(PathFile))
                {
                    var serializer = new XmlSerializer(typeof(SenderSettings));
                    serializer.Serialize(fs, Current);
                }
            }
            catch
            {
                // ignore
            }
        }
    }
}
