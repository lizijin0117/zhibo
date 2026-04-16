using System;
using System.Windows.Media;
using System.Windows;
using System.Windows.Threading;

namespace MessagePopupTool
{
    public partial class ToastWindow : Window
    {
        private readonly DispatcherTimer _timer;
        private readonly AppSettings _settings;

        public ToastWindow(string message, AppSettings settings)
        {
            InitializeComponent();
            _settings = settings ?? new AppSettings();
            MessageTextBlock.Text = message ?? string.Empty;

            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(Math.Max(1, _settings.DurationSeconds))
            };
            _timer.Tick += (_, __) =>
            {
                _timer.Stop();
                Close();
            };

            ApplyAppearance();
        }

        private void ApplyAppearance()
        {
            try
            {
                Width = _settings.ToastWidth;
                Height = _settings.ToastHeight;
                MessageTextBlock.FontSize = _settings.FontSize;

                var bgA = (byte)Math.Round(255 * Clamp01(_settings.BackgroundOpacity));
                RootBorder.Background = new SolidColorBrush(Color.FromArgb(bgA, 0, 0, 0));

                var textA = (byte)Math.Round(255 * Clamp01(_settings.TextOpacity));
                MessageTextBlock.Foreground = new SolidColorBrush(Color.FromArgb(textA, 255, 255, 255));
            }
            catch
            {
                // ignore
            }
        }

        public void ShowToast()
        {
            var wa = SystemParameters.WorkArea;
            if (_settings.Position == ToastPosition.TopCenter)
            {
                Left = wa.Left + (wa.Width - Width) / 2;
                Top = wa.Top + 18;
            }
            else
            {
                // 右下角（不挡任务栏），并确保置顶
                Left = wa.Right - Width - 18;
                Top = wa.Bottom - Height - 18;
            }

            Topmost = true;
            Show();
            _timer.Stop();
            _timer.Start();
        }

        private static double Clamp01(double v)
        {
            if (v < 0) return 0;
            if (v > 1) return 1;
            return v;
        }
    }
}

