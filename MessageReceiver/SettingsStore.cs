using System;
using System.IO;
using System.Text;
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

                // Serialize to memory first; write file only after successful serialization.
                string xml;
                var serializer = new XmlSerializer(typeof(ReceiverSettings));
                using (var sw = new StringWriter())
                {
                    serializer.Serialize(sw, Current);
                    xml = sw.ToString();
                }

                // StringWriter emits UTF-16 declaration; persist with matching encoding.
                File.WriteAllText(PathFile, xml, Encoding.Unicode);
            }
            catch
            {
                // ignore
            }
        }
    }
}
