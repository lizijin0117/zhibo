using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Forms = System.Windows.Forms;

namespace MessageReceiver
{
    public partial class MainWindow : Window
    {
        private const int DiscoveryPort = 47001;
        private const string MessageHeader = "[MPT1]";
        private UdpClient _discoveryServer;
        private TcpListener _listener;
        private bool _running;
        private bool _isInitializing;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            _isInitializing = true;
            SettingsStore.Load();
            var s = SettingsStore.Current;
            DeviceNameTextBox.Text = s.DeviceName;
            PortTextBox.Text = s.TcpPort.ToString();
            FontSlider.Value = s.FontSize;
            BgSlider.Value = s.BackgroundOpacity;
            TextSlider.Value = s.TextOpacity;
            DurationSlider.Value = s.DurationSeconds;
            PositionComboBox.SelectedIndex = (int)s.Position;
            UpdateBgColorPreview(s.BackgroundColorHex);
            UpdateTextColorPreview(s.TextColorHex);
            UpdateLabels();
            _isInitializing = false;
        }

        private void StyleChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!IsLoaded) return;
            UpdateLabels();
        }

        private void UpdateLabels()
        {
            FontValue.Text = $"{FontSlider.Value:0}";
            BgValue.Text = $"{BgSlider.Value:0.00}";
            TextValue.Text = $"{TextSlider.Value:0.00}";
            DurationValue.Text = $"{DurationSlider.Value:0}";
        }

        private void SaveStyle(bool persist = true)
        {
            if (_isInitializing) return;
            var s = SettingsStore.Current;
            s.DeviceName = DeviceNameTextBox.Text?.Trim() ?? "";
            s.FontSize = FontSlider.Value;
            s.BackgroundOpacity = BgSlider.Value;
            s.TextOpacity = TextSlider.Value;
            s.DurationSeconds = (int)Math.Round(DurationSlider.Value);
            if (PositionComboBox.SelectedIndex >= 0)
            {
                s.Position = (ToastPosition)PositionComboBox.SelectedIndex;
            }
            s.BackgroundColorHex = NormalizeHexColor(s.BackgroundColorHex);
            s.TextColorHex = NormalizeHexColor(s.TextColorHex);
            if (int.TryParse(PortTextBox.Text, out var port) && port > 0 && port <= 65535) s.TcpPort = port;
            if (persist) SettingsStore.Save();
        }

        private void PositionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded) return;
        }

        private void PickColorButton_Click(object sender, RoutedEventArgs e)
        {
            var current = ParseColorSafe(SettingsStore.Current.BackgroundColorHex);
            using (var dialog = new Forms.ColorDialog())
            {
                dialog.AllowFullOpen = true;
                dialog.FullOpen = true;
                dialog.Color = System.Drawing.Color.FromArgb(current.R, current.G, current.B);
                if (dialog.ShowDialog() != Forms.DialogResult.OK) return;
                SettingsStore.Current.BackgroundColorHex = $"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}";
            }
            UpdateBgColorPreview(SettingsStore.Current.BackgroundColorHex);
        }

        private void PickTextColorButton_Click(object sender, RoutedEventArgs e)
        {
            var current = ParseColorSafe(SettingsStore.Current.TextColorHex);
            using (var dialog = new Forms.ColorDialog())
            {
                dialog.AllowFullOpen = true;
                dialog.FullOpen = true;
                dialog.Color = System.Drawing.Color.FromArgb(current.R, current.G, current.B);
                if (dialog.ShowDialog() != Forms.DialogResult.OK) return;
                SettingsStore.Current.TextColorHex = $"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}";
            }
            UpdateTextColorPreview(SettingsStore.Current.TextColorHex);
        }

        private void SaveSettingsButton_Click(object sender, RoutedEventArgs e)
        {
            SaveStyle(true);
            MessageBox.Show("设置已保存。");
        }

        private void UpdateBgColorPreview(string text)
        {
            try
            {
                var color = ParseColorSafe(text);
                BgColorPreview.Background = new SolidColorBrush(color);
                BgColorValueTextBlock.Text = NormalizeHexColor(text);
            }
            catch
            {
                BgColorPreview.Background = new SolidColorBrush(Colors.Black);
                BgColorValueTextBlock.Text = "#000000";
            }
        }

        private void UpdateTextColorPreview(string text)
        {
            try
            {
                var color = ParseColorSafe(text);
                TextColorPreview.Background = new SolidColorBrush(color);
                TextColorValueTextBlock.Text = NormalizeHexColor(text);
            }
            catch
            {
                TextColorPreview.Background = new SolidColorBrush(Colors.White);
                TextColorValueTextBlock.Text = "#FFFFFF";
            }
        }

        private static Color ParseColorSafe(string text)
        {
            return (Color)ColorConverter.ConvertFromString(NormalizeHexColor(text));
        }

        private static string NormalizeHexColor(string input)
        {
            var text = (input ?? "").Trim();
            if (string.IsNullOrEmpty(text)) return "#000000";
            if (!text.StartsWith("#")) text = "#" + text;
            if (text.Length == 4)
            {
                // #RGB -> #RRGGBB
                var r = text[1];
                var g = text[2];
                var b = text[3];
                text = $"#{r}{r}{g}{g}{b}{b}";
            }
            if (text.Length != 7) return "#000000";
            return text;
        }

        private void PreviewButton_Click(object sender, RoutedEventArgs e)
        {
            SaveStyle(false);
            new ToastWindow("这是接收端预览。\r\n长文字会自动换行显示。", "本机预览", SettingsStore.Current).ShowToast();
        }

        private void StartButton_Click(object sender, RoutedEventArgs e)
        {
            if (_running)
            {
                MessageBox.Show("接收端已经启动。");
                return;
            }
            if (!int.TryParse(PortTextBox.Text, out var port) || port <= 0 || port > 65535)
            {
                MessageBox.Show("端口错误。");
                return;
            }

            SaveStyle(false);
            SettingsStore.Current.TcpPort = port;
            SettingsStore.Current.DeviceName = DeviceNameTextBox.Text?.Trim() ?? Environment.MachineName;

            try
            {
                _listener = new TcpListener(IPAddress.Any, port);
                _listener.Start();
                _discoveryServer = new UdpClient(DiscoveryPort);
                _running = true;

                StartButton.IsEnabled = false;
                PortTextBox.IsEnabled = false;
                DeviceNameTextBox.IsEnabled = false;
                StatusTextBlock.Text = $"已启动。设备ID: {SettingsStore.Current.DeviceId}\r\n等待发射端发现并发送...";

                Task.Run(AcceptLoopAsync);
                Task.Run(DiscoveryLoopAsync);
            }
            catch (Exception ex)
            {
                MessageBox.Show("启动失败: " + ex.Message);
            }
        }

        private async Task DiscoveryLoopAsync()
        {
            while (_running)
            {
                try
                {
                    var packet = await _discoveryServer.ReceiveAsync();
                    var request = Encoding.UTF8.GetString(packet.Buffer);
                    if (request != "DISCOVER_POPUP_V1") continue;

                    var s = SettingsStore.Current;
                    var reply = $"HERE|{s.DeviceId}|{s.DeviceName}|{s.TcpPort}";
                    var data = Encoding.UTF8.GetBytes(reply);
                    await _discoveryServer.SendAsync(data, data.Length, packet.RemoteEndPoint);
                }
                catch
                {
                    if (!_running) return;
                }
            }
        }

        private async Task AcceptLoopAsync()
        {
            while (_running)
            {
                try
                {
                    var client = await _listener.AcceptTcpClientAsync();
                    _ = HandleClientAsync(client);
                }
                catch
                {
                    if (!_running) return;
                }
            }
        }

        private async Task HandleClientAsync(TcpClient client)
        {
            using (client)
            using (var stream = client.GetStream())
            using (var reader = new StreamReader(stream, Encoding.UTF8))
            {
                var msg = await reader.ReadToEndAsync();
                if (string.IsNullOrWhiteSpace(msg)) return;
                ParseIncomingPayload(msg, out var senderName, out var messageBody);
                Dispatcher.Invoke(() =>
                {
                    new ToastWindow(messageBody, senderName, SettingsStore.Current).ShowToast();
                });
            }
        }

        private static void ParseIncomingPayload(string payload, out string senderName, out string messageBody)
        {
            senderName = string.Empty;
            messageBody = payload ?? string.Empty;
            if (string.IsNullOrEmpty(payload)) return;

            // Backward compatible with old plain text payload.
            if (!payload.StartsWith(MessageHeader + "\n")) return;

            var firstNewline = payload.IndexOf('\n');
            if (firstNewline < 0 || firstNewline + 1 >= payload.Length) return;
            var secondNewline = payload.IndexOf('\n', firstNewline + 1);
            if (secondNewline < 0) return;

            senderName = payload.Substring(firstNewline + 1, secondNewline - firstNewline - 1).Trim();
            messageBody = payload.Substring(secondNewline + 1);
            if (string.IsNullOrWhiteSpace(messageBody)) messageBody = string.Empty;
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            _running = false;
            try { _listener?.Stop(); } catch { }
            try { _discoveryServer?.Close(); } catch { }
        }
    }
}
