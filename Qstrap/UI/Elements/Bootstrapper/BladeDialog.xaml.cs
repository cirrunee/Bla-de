using System.ComponentModel;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using System.Windows.Threading;
using Qstrap.Models;

namespace Qstrap.UI.Elements.Bootstrapper
{
    /// <summary>
    /// Blade's own loading screen. Unlike a plain splash this is a real
    /// <see cref="IBootstrapperDialog"/>: it stays up for the whole download /
    /// install / launch sequence and reports the live status and percentage the
    /// bootstrapper feeds it, with the loading clip looping behind.
    /// </summary>
    public partial class BladeDialog : IBootstrapperDialog
    {
        private bool _isClosing;
        private Window? _mainWindow;
        private int _progressValue;
        private int _progressMaximum = 100;
        private ProgressBarStyle _progressStyle = ProgressBarStyle.Marquee;

        public Qstrap.Bootstrapper? Bootstrapper { get; set; }

        public BladeDialog()
        {
            InitializeComponent();
            ApplySkin();

            Title = App.Settings.Prop.BootstrapperTitle;

            _mainWindow = System.Windows.Application.Current.Windows
                .OfType<Settings.MainWindow>()
                .FirstOrDefault();

            if (App.Settings.Prop.BackgroundWindow)
                _mainWindow?.Hide();

            Closed += (_, _) =>
            {
                _mainWindow = System.Windows.Application.Current.Windows
                    .OfType<Settings.MainWindow>()
                    .FirstOrDefault();

                if (App.Settings.Prop.BackgroundWindow)
                    _mainWindow?.Show();
            };

            Loaded += (_, _) =>
            {
                CenterOnActiveScreen();
                StartLoopVideo();
                StartSweep();
                ApplyProgressStyle();
            };
        }

        private void ApplySkin()
        {
            QstrapSkin skin = QstrapSkins.Current;
            Color accent = QstrapSkins.Parse(skin.Accent);
            Color light = QstrapSkins.FromHsl(skin.BaseHue, Math.Max(skin.Saturation, 0.10), 0.78);

            Root.Background = new SolidColorBrush(QstrapSkins.Parse(skin.Background));
            GlowInner.Color = accent;
            GlowOuter.Color = Color.FromArgb(0x00, accent.R, accent.G, accent.B);
            MarkBrush.Color = light;
            FillA.Color = accent;
            FillB.Color = light;
            SweepMid.Color = accent;
        }

        /// <summary>
        /// WindowStartupLocation alone lands off-centre on scaled or multi-monitor
        /// setups, because it is applied before the window knows its final DPI-scaled
        /// size. Position it explicitly against the working area instead.
        /// </summary>
        private void CenterOnActiveScreen()
        {
            try
            {
                System.Windows.Forms.Screen screen =
                    System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position);

                System.Drawing.Rectangle area = screen.WorkingArea;

                // convert the device-pixel work area into WPF units
                double scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
                if (scale <= 0)
                    scale = 1;

                double left = area.Left / scale + (area.Width / scale - ActualWidth) / 2;
                double top = area.Top / scale + (area.Height / scale - ActualHeight) / 2;

                Left = Math.Round(left);
                Top = Math.Round(top);
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine("BladeDialog::CenterOnActiveScreen", ex.Message);
            }
        }

        private void StartLoopVideo()
        {
            string? video = Boot.BootSplash.FindVideo(Boot.BootSplash.Role.Loading);

            if (video is null)
                return;

            LoopVideo.Visibility = Visibility.Visible;
            LoopVideo.Source = new Uri(video);
            LoopVideo.Play();
        }

        // loop the clip for as long as the install runs
        private void Loop_Ended(object sender, RoutedEventArgs e)
        {
            LoopVideo.Position = TimeSpan.Zero;
            LoopVideo.Play();
        }

        private void Loop_Failed(object sender, ExceptionRoutedEventArgs e)
        {
            App.Logger.WriteLine("BladeDialog::Loop_Failed", e.ErrorException?.Message ?? "unknown");
            LoopVideo.Visibility = Visibility.Collapsed;
        }

        private void StartSweep() =>
            SweepSlide.BeginAnimation(TranslateTransform.XProperty,
                new DoubleAnimation(-170, 560, TimeSpan.FromMilliseconds(1250))
                {
                    RepeatBehavior = RepeatBehavior.Forever,
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                });

        private void ApplyProgressStyle()
        {
            bool indeterminate = _progressStyle == ProgressBarStyle.Marquee;

            ProgressSweep.Visibility = indeterminate ? Visibility.Visible : Visibility.Collapsed;
            ProgressFill.Visibility = indeterminate ? Visibility.Collapsed : Visibility.Visible;

            if (indeterminate)
                PercentText.Text = "";
        }

        private void UpdateProgressBar()
        {
            if (_progressStyle == ProgressBarStyle.Marquee)
                return;

            double fraction = _progressMaximum <= 0
                ? 0
                : Math.Clamp((double)_progressValue / _progressMaximum, 0, 1);

            // the track spans the dialog minus its margins
            double track = Math.Max(0, ActualWidth - 68);

            ProgressFill.BeginAnimation(WidthProperty,
                new DoubleAnimation(track * fraction, TimeSpan.FromMilliseconds(220))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                });

            PercentText.Text = $"{fraction * 100:0}%";
        }

        #region IBootstrapperDialog properties

        public string Message
        {
            get => MessageText.Text;
            set => Dispatcher.Invoke(() =>
            {
                MessageText.Text = value;

                // A short label above the message tells the user which phase they're in.
                string lower = value.ToLowerInvariant();
                StatusLabel.Text =
                    lower.Contains("download") ? "DOWNLOADING" :
                    lower.Contains("install") || lower.Contains("extract") ? "INSTALLING" :
                    lower.Contains("configur") || lower.Contains("applying") || lower.Contains("mod") ? "APPLYING SETTINGS" :
                    lower.Contains("start") || lower.Contains("launch") ? "LAUNCHING" :
                    lower.Contains("upgrad") ? "UPDATING" :
                    "PREPARING";
            });
        }

        public ProgressBarStyle ProgressStyle
        {
            get => _progressStyle;
            set => Dispatcher.Invoke(() =>
            {
                _progressStyle = value;
                ApplyProgressStyle();
                UpdateProgressBar();
            });
        }

        public int ProgressMaximum
        {
            get => _progressMaximum;
            set => Dispatcher.Invoke(() =>
            {
                _progressMaximum = value;
                UpdateProgressBar();
            });
        }

        public int ProgressValue
        {
            get => _progressValue;
            set => Dispatcher.Invoke(() =>
            {
                _progressValue = value;
                UpdateProgressBar();
            });
        }

        public TaskbarItemProgressState TaskbarProgressState
        {
            get => TaskbarItemInfo?.ProgressState ?? TaskbarItemProgressState.None;
            set => Dispatcher.Invoke(() =>
            {
                TaskbarItemInfo ??= new TaskbarItemInfo();
                TaskbarItemInfo.ProgressState = value;
            });
        }

        public double TaskbarProgressValue
        {
            get => TaskbarItemInfo?.ProgressValue ?? 0;
            set => Dispatcher.Invoke(() =>
            {
                TaskbarItemInfo ??= new TaskbarItemInfo();
                TaskbarItemInfo.ProgressValue = value;
            });
        }

        public bool CancelEnabled
        {
            get => CancelButton.Visibility == Visibility.Visible;
            set => Dispatcher.Invoke(() =>
                CancelButton.Visibility = value ? Visibility.Visible : Visibility.Collapsed);
        }

        #endregion

        #region IBootstrapperDialog methods

        public void ShowBootstrapper() => ShowDialog();

        public void CloseBootstrapper()
        {
            _isClosing = true;

            Dispatcher.InvokeAsync(() =>
            {
                try
                {
                    LoopVideo.Stop();
                    LoopVideo.Close();
                }
                catch
                {
                    // ignored
                }

                Close();
            }, DispatcherPriority.Background);
        }

        public void ShowSuccess(string message, Action? callback = null) =>
            Base.BaseFunctions.ShowSuccess(message, callback);

        #endregion

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            CancelButton.IsEnabled = false;
            Bootstrapper?.Cancel();
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            // Closing the window mid-install should cancel, not orphan the download.
            if (!_isClosing)
            {
                Bootstrapper?.Cancel();
                e.Cancel = true;
            }
        }

        private void Root_Drag(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                DragMove();
        }
    }
}
