using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace MessageReceiver
{
    public partial class ToastWindow : Window
    {
        private readonly DispatcherTimer _timer;
        private readonly ReceiverSettings _settings;

        public ToastWindow(string message, string senderName, ReceiverSettings settings)
        {
            InitializeComponent();
            _settings = settings ?? new ReceiverSettings();
            MessageTextBlock.Text = message ?? "";
            if (!string.IsNullOrWhiteSpace(senderName))
            {
                SourceTextBlock.Text = $"来自：{senderName}";
                SourceTextBlock.Visibility = Visibility.Visible;
            }
            ApplyStyle();

            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(Math.Max(1, _settings.DurationSeconds)) };
            _timer.Tick += (_, __) =>
            {
                _timer.Stop();
                Close();
            };
        }

        private void ApplyStyle()
        {
            MessageTextBlock.FontSize = _settings.FontSize;
            var bgA = (byte)Math.Round(255 * Clamp01(_settings.BackgroundOpacity));
            var baseColor = ParseColor(_settings.BackgroundColorHex);
            RootBorder.Background = new SolidColorBrush(Color.FromArgb(bgA, baseColor.R, baseColor.G, baseColor.B));
            var textA = (byte)Math.Round(255 * Clamp01(_settings.TextOpacity));
            var textColor = ParseColor(_settings.TextColorHex);
            MessageTextBlock.Foreground = new SolidColorBrush(Color.FromArgb(textA, textColor.R, textColor.G, textColor.B));
            SourceTextBlock.Foreground = new SolidColorBrush(Color.FromArgb(textA, textColor.R, textColor.G, textColor.B));
        }

        public void ShowToast()
        {
            var wa = SystemParameters.WorkArea;
            // 自适应宽高：限制最大宽度，超过后自动换行增高。
            MessageTextBlock.MaxWidth = Math.Max(240, wa.Width * 0.7);

            Topmost = true;
            Show();
            UpdateLayout();

            var popupWidth = ActualWidth;
            var popupHeight = ActualHeight;
            switch (_settings.Position)
            {
                case ToastPosition.BottomLeft:
                    Left = wa.Left + 18;
                    Top = wa.Bottom - popupHeight - 18;
                    break;
                case ToastPosition.TopRight:
                    Left = wa.Right - popupWidth - 18;
                    Top = wa.Top + 18;
                    break;
                case ToastPosition.TopLeft:
                    Left = wa.Left + 18;
                    Top = wa.Top + 18;
                    break;
                case ToastPosition.TopCenter:
                    Left = wa.Left + (wa.Width - popupWidth) / 2;
                    Top = wa.Top + 18;
                    break;
                case ToastPosition.BottomCenter:
                    Left = wa.Left + (wa.Width - popupWidth) / 2;
                    Top = wa.Bottom - popupHeight - 18;
                    break;
                case ToastPosition.Center:
                    Left = wa.Left + (wa.Width - popupWidth) / 2;
                    Top = wa.Top + (wa.Height - popupHeight) / 2;
                    break;
                default:
                    Left = wa.Right - popupWidth - 18;
                    Top = wa.Bottom - popupHeight - 18;
                    break;
            }
            _timer.Start();
        }

        private static Color ParseColor(string colorText)
        {
            try
            {
                var text = (colorText ?? "").Trim();
                if (string.IsNullOrEmpty(text)) return Colors.Black;
                if (!text.StartsWith("#")) text = "#" + text;
                if (text.Length == 4)
                {
                    var r = text[1];
                    var g = text[2];
                    var b = text[3];
                    text = $"#{r}{r}{g}{g}{b}{b}";
                }
                return (Color)ColorConverter.ConvertFromString(text);
            }
            catch
            {
                return Colors.Black;
            }
        }

        private static double Clamp01(double v)
        {
            if (v < 0) return 0;
            if (v > 1) return 1;
            return v;
        }
    }
}
