using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace MessageSender
{
    public partial class MainWindow : Window
    {
        private const int DiscoveryPort = 47001;
        private const string MessageHeader = "[MPT1]";
        private readonly ObservableCollection<ReceiverInfo> _receivers = new ObservableCollection<ReceiverInfo>();

        public MainWindow()
        {
            InitializeComponent();
            ReceiversGrid.ItemsSource = _receivers;
            Loaded += MainWindow_Loaded;
            SenderNameTextBox.LostFocus += SenderNameTextBox_LostFocus;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            SettingsStore.Load();
            SenderNameTextBox.Text = SettingsStore.Current.DeviceName;
        }

        private void SenderNameTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            SettingsStore.Current.DeviceName = GetSenderName();
            SettingsStore.Save();
        }

        private string GetSenderName()
        {
            var name = (SenderNameTextBox.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(name)) name = Environment.MachineName;
            return name.Replace("\r", " ").Replace("\n", " ");
        }

        private async void DiscoverButton_Click(object sender, RoutedEventArgs e)
        {
            DiscoverButton.IsEnabled = false;
            StatusTextBlock.Text = "正在发现接收端...";
            try
            {
                await DiscoverReceiversAsync();
                StatusTextBlock.Text = $"已发现 {_receivers.Count} 个接收端";
            }
            catch (Exception ex)
            {
                StatusTextBlock.Text = "发现失败";
                MessageBox.Show("发现失败: " + ex.Message);
            }
            finally
            {
                DiscoverButton.IsEnabled = true;
            }
        }

        private async Task DiscoverReceiversAsync()
        {
            _receivers.Clear();
            using (var udp = new UdpClient())
            {
                udp.EnableBroadcast = true;
                var req = Encoding.UTF8.GetBytes("DISCOVER_POPUP_V1");
                await udp.SendAsync(req, req.Length, new IPEndPoint(IPAddress.Broadcast, DiscoveryPort));

                var until = DateTime.UtcNow.AddSeconds(2);
                while (DateTime.UtcNow < until)
                {
                    var timeout = until - DateTime.UtcNow;
                    if (timeout.TotalMilliseconds < 50) break;
                    var receiveTask = udp.ReceiveAsync();
                    var completed = await Task.WhenAny(receiveTask, Task.Delay((int)timeout.TotalMilliseconds));
                    if (completed != receiveTask) break;

                    var packet = receiveTask.Result;
                    var text = Encoding.UTF8.GetString(packet.Buffer);
                    // HERE|id|name|port
                    var parts = text.Split('|');
                    if (parts.Length != 4 || parts[0] != "HERE") continue;

                    var id = parts[1];
                    var name = parts[2];
                    if (!int.TryParse(parts[3], out var port)) continue;
                    var ip = packet.RemoteEndPoint.Address.ToString();

                    var exists = false;
                    foreach (var r in _receivers)
                    {
                        if (r.Id == id) { exists = true; break; }
                    }
                    if (!exists)
                    {
                        _receivers.Add(new ReceiverInfo
                        {
                            Selected = true,
                            Id = id,
                            Name = name,
                            Ip = ip,
                            Port = port
                        });
                    }
                }
            }
        }

        private void SelectAllButton_Click(object sender, RoutedEventArgs e)
        {
            foreach (var r in _receivers) r.Selected = true;
            ReceiversGrid.Items.Refresh();
        }

        private void SelectNoneButton_Click(object sender, RoutedEventArgs e)
        {
            foreach (var r in _receivers) r.Selected = false;
            ReceiversGrid.Items.Refresh();
        }

        private async void SendButton_Click(object sender, RoutedEventArgs e)
        {
            var msg = (MessageTextBox.Text ?? "").Trim();
            if (string.IsNullOrWhiteSpace(msg))
            {
                MessageBox.Show("请输入要发送的消息。");
                return;
            }

            var senderName = GetSenderName();
            SettingsStore.Current.DeviceName = senderName;
            SettingsStore.Save();
            var payload = BuildPayload(senderName, msg);

            var selected = new Collection<ReceiverInfo>();
            foreach (var r in _receivers)
            {
                if (r.Selected) selected.Add(r);
            }
            if (selected.Count == 0)
            {
                MessageBox.Show("请先勾选至少一个接收端。");
                return;
            }

            SendButton.IsEnabled = false;
            StatusTextBlock.Text = "发送中...";
            try
            {
                foreach (var r in selected)
                {
                    await SendToReceiverAsync(r, payload);
                }
                StatusTextBlock.Text = $"发送成功：{selected.Count} 台";
            }
            catch (Exception ex)
            {
                StatusTextBlock.Text = "发送失败";
                MessageBox.Show("发送失败: " + ex.Message);
            }
            finally
            {
                SendButton.IsEnabled = true;
            }
        }

        private static async Task SendToReceiverAsync(ReceiverInfo receiver, string message)
        {
            using (var client = new TcpClient())
            {
                await client.ConnectAsync(receiver.Ip, receiver.Port);
                using (var stream = client.GetStream())
                using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
                {
                    writer.Write(message);
                    writer.Flush();
                }
            }
        }

        private static string BuildPayload(string senderName, string message)
        {
            // Message protocol v1:
            // [MPT1]\n
            // senderName\n
            // message-body...
            return MessageHeader + "\n" + senderName + "\n" + message;
        }
    }
}
