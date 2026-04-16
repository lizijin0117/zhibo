using System;

namespace MessageSender
{
    [Serializable]
    public class SenderSettings
    {
        public string DeviceName { get; set; } = Environment.MachineName;
    }
}
