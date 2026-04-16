using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace MessagePopupTool
{
    public partial class MainWindow : Window
    {
        private TcpListener _listener;
        private volatile bool _listening;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            SettingsStore.Load();
            LoadSettingsToUi();
        }

        private async void SendButton_Click(object sender, RoutedEventArgs e)
        {
            var msg = (MessageTextBox.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(msg))
            {
                MessageBox.Show("请输入要发送的消息内容。");
                return;
            }

            SaveEndpointsFromUi();

            var endpoints = SettingsStore.Current.Endpoints;
            var selectedCount = 0;
            foreach (var ep in endpoints)
            {
                if (ep != null && ep.Enabled) selectedCount++;
            }

            if (selectedCount == 0)
            {
                MessageBox.Show("请至少勾选 1 个要发送的直播间（接收端）。");
                return;
            }

            try
            {
                var tasks = new Task[selectedCount];
                var i = 0;
                foreach (var ep in endpoints)
                {
                    if (ep == null || !ep.Enabled) continue;
                    tasks[i++] = SendToEndpointAsync(ep, msg);
                }

                await Task.WhenAll(tasks);
                MessageBox.Show($"发送完成（{selectedCount} 个）。");
            }
            catch (Exception ex)
            {
                MessageBox.Show("发送失败：" + ex.Message);
            }
        }

        private static async Task SendToEndpointAsync(ReceiverEndpoint ep, string msg)
        {
            var ip = (ep.Ip ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(ip))
                throw new Exception($"“{ep.Name ?? "直播间"}”未填写 IP。");

            var port = ep.Port;
            if (port <= 0 || port > 65535)
                throw new Exception($"“{ep.Name ?? "直播间"}”端口不正确（1-65535）。");

            using (var client = new TcpClient())
            {
                await client.ConnectAsync(ip, port);
                using (var stream = client.GetStream())
                {
                    // 发送整个文本（UTF-8），接收端 ReadToEnd（支持换行）
                    var bytes = Encoding.UTF8.GetBytes(msg);
                    await stream.WriteAsync(bytes, 0, bytes.Length);
                }
            }
        }

        private void SelectAllButton_Click(object sender, RoutedEventArgs e)
        {
            Ep1Enabled.IsChecked = true;
            Ep2Enabled.IsChecked = true;
            Ep3Enabled.IsChecked = true;
            Ep4Enabled.IsChecked = true;
            SaveEndpointsFromUi();
        }

        private void SelectNoneButton_Click(object sender, RoutedEventArgs e)
        {
            Ep1Enabled.IsChecked = false;
            Ep2Enabled.IsChecked = false;
            Ep3Enabled.IsChecked = false;
            Ep4Enabled.IsChecked = false;
            SaveEndpointsFromUi();
        }

        private void PreviewButton_Click(object sender, RoutedEventArgs e)
        {
            SaveAppearanceFromUi();
            var toast = new ToastWindow("预览：这是一条示例消息。\r\n超过长度会自动换行显示。", SettingsStore.Current);
            toast.ShowToast();
        }

        private void Appearance_ValueChanged(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;
            SaveAppearanceFromUi();
            UpdateAppearanceValueLabels();
        }

        private void Appearance_ValueChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded) return;
            SaveAppearanceFromUi();
        }

        private void StartListenButton_Click(object sender, RoutedEventArgs e)
        {
            SaveAppearanceFromUi();

            if (_listening)
            {
                MessageBox.Show("接收端已启动。");
                return;
            }

            if (!int.TryParse((ListenPortTextBox.Text ?? string.Empty).Trim(), out var port) || port <= 0 || port > 65535)
            {
                MessageBox.Show("监听端口不正确（1-65535）。");
                return;
            }

            try
            {
                _listener = new TcpListener(IPAddress.Any, port);
                _listener.Start();
                _listening = true;

                StartListenButton.IsEnabled = false;
                ListenPortTextBox.IsEnabled = false;
                StatusTextBlock.Text = $"监听中：0.0.0.0:{port}";

                Task.Run(() => AcceptLoopAsync());
            }
            catch (Exception ex)
            {
                _listening = false;
                MessageBox.Show("启动接收失败：" + ex.Message);
            }
        }

        private void LoadSettingsToUi()
        {
            var s = SettingsStore.Current;
            EnsureEndpointsCount();
            SetEndpointUi(0, s.Endpoints[0]);
            SetEndpointUi(1, s.Endpoints[1]);
            SetEndpointUi(2, s.Endpoints[2]);
            SetEndpointUi(3, s.Endpoints[3]);

            FontSizeSlider.Value = s.FontSize;
            BgOpacitySlider.Value = s.BackgroundOpacity;
            TextOpacitySlider.Value = s.TextOpacity;
            DurationSlider.Value = s.DurationSeconds;
            WidthSlider.Value = s.ToastWidth;
            HeightSlider.Value = s.ToastHeight;
            PositionCombo.SelectedIndex = s.Position == ToastPosition.TopCenter ? 1 : 0;

            UpdateAppearanceValueLabels();
        }

        private void UpdateAppearanceValueLabels()
        {
            FontSizeValue.Text = $"{FontSizeSlider.Value:0}";
            BgOpacityValue.Text = $"{BgOpacitySlider.Value:0.00}";
            TextOpacityValue.Text = $"{TextOpacitySlider.Value:0.00}";
            DurationValue.Text = $"{DurationSlider.Value:0}";
            WidthValue.Text = $"{WidthSlider.Value:0}";
            HeightValue.Text = $"{HeightSlider.Value:0}";
        }

        private void EnsureEndpointsCount()
        {
            var eps = SettingsStore.Current.Endpoints;
            while (eps.Count < 4) eps.Add(new ReceiverEndpoint { Enabled = false, Name = $"直播间{eps.Count + 1}", Port = 5000 });
            if (eps.Count > 4) eps.RemoveRange(4, eps.Count - 4);
        }

        private void SetEndpointUi(int idx, ReceiverEndpoint ep)
        {
            if (ep == null) ep = new ReceiverEndpoint();
            switch (idx)
            {
                case 0:
                    Ep1Enabled.IsChecked = ep.Enabled;
                    Ep1Name.Text = ep.Name ?? "";
                    Ep1Ip.Text = ep.Ip ?? "";
                    Ep1Port.Text = ep.Port.ToString();
                    break;
                case 1:
                    Ep2Enabled.IsChecked = ep.Enabled;
                    Ep2Name.Text = ep.Name ?? "";
                    Ep2Ip.Text = ep.Ip ?? "";
                    Ep2Port.Text = ep.Port.ToString();
                    break;
                case 2:
                    Ep3Enabled.IsChecked = ep.Enabled;
                    Ep3Name.Text = ep.Name ?? "";
                    Ep3Ip.Text = ep.Ip ?? "";
                    Ep3Port.Text = ep.Port.ToString();
                    break;
                case 3:
                    Ep4Enabled.IsChecked = ep.Enabled;
                    Ep4Name.Text = ep.Name ?? "";
                    Ep4Ip.Text = ep.Ip ?? "";
                    Ep4Port.Text = ep.Port.ToString();
                    break;
            }
        }

        private void SaveEndpointsFromUi()
        {
            EnsureEndpointsCount();
            var eps = SettingsStore.Current.Endpoints;
            ReadEndpointUiInto(0, eps[0]);
            ReadEndpointUiInto(1, eps[1]);
            ReadEndpointUiInto(2, eps[2]);
            ReadEndpointUiInto(3, eps[3]);
            SettingsStore.Save();
        }

        private void ReadEndpointUiInto(int idx, ReceiverEndpoint ep)
        {
            if (ep == null) return;
            switch (idx)
            {
                case 0:
                    ep.Enabled = Ep1Enabled.IsChecked == true;
                    ep.Name = (Ep1Name.Text ?? "").Trim();
                    ep.Ip = (Ep1Ip.Text ?? "").Trim();
                    ep.Port = ParsePortOrDefault(Ep1Port.Text, ep.Port);
                    break;
                case 1:
                    ep.Enabled = Ep2Enabled.IsChecked == true;
                    ep.Name = (Ep2Name.Text ?? "").Trim();
                    ep.Ip = (Ep2Ip.Text ?? "").Trim();
                    ep.Port = ParsePortOrDefault(Ep2Port.Text, ep.Port);
                    break;
                case 2:
                    ep.Enabled = Ep3Enabled.IsChecked == true;
                    ep.Name = (Ep3Name.Text ?? "").Trim();
                    ep.Ip = (Ep3Ip.Text ?? "").Trim();
                    ep.Port = ParsePortOrDefault(Ep3Port.Text, ep.Port);
                    break;
                case 3:
                    ep.Enabled = Ep4Enabled.IsChecked == true;
                    ep.Name = (Ep4Name.Text ?? "").Trim();
                    ep.Ip = (Ep4Ip.Text ?? "").Trim();
                    ep.Port = ParsePortOrDefault(Ep4Port.Text, ep.Port);
                    break;
            }
        }

        private static int ParsePortOrDefault(string text, int fallback)
        {
            if (int.TryParse((text ?? "").Trim(), out var p) && p > 0 && p <= 65535) return p;
            return fallback <= 0 ? 5000 : fallback;
        }

        private void SaveAppearanceFromUi()
        {
            var s = SettingsStore.Current;
            if (FontSizeSlider != null) s.FontSize = FontSizeSlider.Value;
            if (BgOpacitySlider != null) s.BackgroundOpacity = Clamp01(BgOpacitySlider.Value);
            if (TextOpacitySlider != null) s.TextOpacity = Clamp01(TextOpacitySlider.Value);
            if (DurationSlider != null) s.DurationSeconds = (int)Math.Round(DurationSlider.Value);
            if (WidthSlider != null) s.ToastWidth = WidthSlider.Value;
            if (HeightSlider != null) s.ToastHeight = HeightSlider.Value;
            if (PositionCombo != null) s.Position = (PositionCombo.SelectedIndex == 1) ? ToastPosition.TopCenter : ToastPosition.BottomRight;
            SettingsStore.Save();
        }

        private static double Clamp01(double v)
        {
            if (v < 0) return 0;
            if (v > 1) return 1;
            return v;
        }

        private async Task AcceptLoopAsync()
        {
            while (_listening)
            {
                TcpClient client = null;
                try
                {
                    client = await _listener.AcceptTcpClientAsync();
                    _ = HandleClientAsync(client);
                }
                catch
                {
                    client?.Close();
                    // listener.Stop() 时会抛异常，直接退出即可
                    if (!_listening) return;
                }
            }
        }

        private async Task HandleClientAsync(TcpClient client)
        {
            using (client)
            using (var stream = client.GetStream())
            using (var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 4096, leaveOpen: false))
            {
                var msg = await reader.ReadToEndAsync();
                if (string.IsNullOrWhiteSpace(msg)) return;

                Dispatcher.Invoke(() =>
                {
                    var toast = new ToastWindow(msg, SettingsStore.Current);
                    toast.ShowToast();
                });
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            try
            {
                _listening = false;
                _listener?.Stop();
            }
            catch
            {
                // ignore
            }
        }
    }
}

