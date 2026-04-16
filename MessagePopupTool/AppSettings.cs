using System;
using System.Collections.Generic;

namespace MessagePopupTool
{
    [Serializable]
    public class ReceiverEndpoint
    {
        public bool Enabled { get; set; }
        public string Name { get; set; } = "直播间";
        public string Ip { get; set; } = "127.0.0.1";
        public int Port { get; set; } = 5000;
    }

    public enum ToastPosition
    {
        BottomRight = 0,
        TopCenter = 1
    }

    [Serializable]
    public class AppSettings
    {
        public List<ReceiverEndpoint> Endpoints { get; set; } = new List<ReceiverEndpoint>
        {
            new ReceiverEndpoint { Enabled = true, Name = "直播间1", Ip = "127.0.0.1", Port = 5000 },
            new ReceiverEndpoint { Enabled = false, Name = "直播间2", Ip = "", Port = 5000 },
            new ReceiverEndpoint { Enabled = false, Name = "直播间3", Ip = "", Port = 5000 },
            new ReceiverEndpoint { Enabled = false, Name = "直播间4", Ip = "", Port = 5000 },
        };

        // Receiver toast appearance (per receiving PC)
        public double FontSize { get; set; } = 22;
        public double BackgroundOpacity { get; set; } = 0.85; // 0-1
        public double TextOpacity { get; set; } = 1.0; // 0-1
        public int DurationSeconds { get; set; } = 5;
        public double ToastWidth { get; set; } = 520;
        public double ToastHeight { get; set; } = 120;
        public ToastPosition Position { get; set; } = ToastPosition.BottomRight;
    }
}

