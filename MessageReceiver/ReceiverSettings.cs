using System;

namespace MessageReceiver
{
    public enum ToastPosition
    {
        BottomRight = 0,
        BottomLeft = 1,
        TopRight = 2,
        TopLeft = 3,
        TopCenter = 4,
        BottomCenter = 5,
        Center = 6
    }

    [Serializable]
    public class ReceiverSettings
    {
        public string DeviceId { get; set; } = Guid.NewGuid().ToString("N");
        public string DeviceName { get; set; } = Environment.MachineName;
        public int TcpPort { get; set; } = 5000;
        public double FontSize { get; set; } = 24;
        public double BackgroundOpacity { get; set; } = 0.85;
        public string BackgroundColorHex { get; set; } = "#000000";
        public string TextColorHex { get; set; } = "#FFFFFF";
        public double TextOpacity { get; set; } = 1.0;
        public int DurationSeconds { get; set; } = 5;
        public ToastPosition Position { get; set; } = ToastPosition.BottomRight;
    }
}
