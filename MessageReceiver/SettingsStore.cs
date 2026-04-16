using System;
using System.IO;
using System.Xml.Serialization;

namespace MessageReceiver
{
    public static class SettingsStore
    {
        public static ReceiverSettings Current { get; private set; } = new ReceiverSettings();

        private static string PathFile
        {
            get
            {
                var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MessageReceiver");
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
                    var serializer = new XmlSerializer(typeof(ReceiverSettings));
                    var loaded = serializer.Deserialize(fs) as ReceiverSettings;
                    if (loaded != null) Current = loaded;
                }
            }
            catch
            {
                Current = new ReceiverSettings();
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
                    var serializer = new XmlSerializer(typeof(ReceiverSettings));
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
