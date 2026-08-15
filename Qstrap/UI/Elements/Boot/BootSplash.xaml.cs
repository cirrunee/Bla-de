using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Qstrap.Models;

namespace Qstrap.UI.Elements.Boot
{
    /// <summary>
    /// Boot/loading screen shown before the panel opens.
    ///
    /// Drop a video named <c>boot.mp4</c> (or .webm/.wmv/.avi) into the Blade
    /// install folder and it plays here automatically; the splash closes when the
    /// clip ends. With no video present it falls back to an animated BLADE logo.
    /// Clicking or pressing a key skips it either way.
    /// </summary>
    public partial class BootSplash : Window
    {
        /// <summary>Which clip a splash should play.</summary>
        public enum Role
        {
            /// <summary>Shown while Blade itself starts up.</summary>
            Boot,

            /// <summary>Shown while Roblox is being prepared and launched.</summary>
            Loading
        }

        private static readonly string[] Extensions = { ".mp4", ".webm", ".wmv", ".avi", ".mov" };

        /// <summary>
        /// The splash always stays up at least this long. Without it a clip that
        /// fails to open (or reports MediaEnded instantly) makes the boot screen
        /// flash by, so it looks like it only appears sometimes.
        /// </summary>
        private static readonly TimeSpan MinimumVisible = TimeSpan.FromMilliseconds(1400);

        private readonly Role _role;
        private readonly DateTime _shownAt = DateTime.UtcNow;
        private bool _closing;

        public BootSplash() : this(Role.Boot) { }

        public BootSplash(Role role)
        {
            _role = role;

            InitializeComponent();
            ApplySkin();
            StartSweep();

            StatusText.Text = role == Role.Loading ? "PREPARING ROBLOX" : "STARTING UP";

            Loaded += (_, _) =>
            {
                string? video = FindVideo(role);

                if (video is not null)
                    PlayVideo(video);
                else
                    PlayLogoIntro();
            };
        }

        /// <summary>Show the splash, unless the user turned it off.</summary>
        public static void Run(Role role = Role.Boot)
        {
            if (!App.Settings.Prop.ShowBootSplash)
                return;

            try
            {
                EnsureBundledVideos();
                new BootSplash(role).ShowDialog();
            }
            catch (Exception ex)
            {
                // A splash must never stop the app from starting.
                App.Logger.WriteLine("BootSplash::Run", $"Skipped: {ex.Message}");
            }
        }

        private static string BaseName(Role role) => role == Role.Loading ? "load" : "boot";

        public static string? FindVideo(Role role)
        {
            try
            {
                foreach (string extension in Extensions)
                {
                    string path = Path.Combine(Paths.Base, BaseName(role) + extension);
                    if (File.Exists(path))
                        return path;
                }
            }
            catch
            {
                // ignored — fall back to the logo
            }

            return null;
        }

        /// <summary>Back-compat helper used by the Toolbox page.</summary>
        public static string? FindBootVideo() => FindVideo(Role.Boot);

        /// <summary>
        /// Blade ships with its own boot and loading clips. They are written to the
        /// install folder once so MediaElement has a real file to play, and so the
        /// user can swap or delete them freely afterwards.
        /// </summary>
        public static void EnsureBundledVideos()
        {
            TryExtract("Qstrap.Resources.BootVideo.mp4", "boot.mp4");
            TryExtract("Qstrap.Resources.LoadVideo.mp4", "load.mp4");
        }

        private static void TryExtract(string resourceName, string fileName)
        {
            try
            {
                string destination = Path.Combine(Paths.Base, fileName);

                // Never clobber a video the user chose themselves.
                if (File.Exists(destination))
                    return;

                using Stream? source = System.Reflection.Assembly
                    .GetExecutingAssembly()
                    .GetManifestResourceStream(resourceName);

                if (source is null)
                    return;

                Directory.CreateDirectory(Paths.Base);

                using FileStream target = File.Create(destination);
                source.CopyTo(target);

                App.Logger.WriteLine("BootSplash::TryExtract", $"Installed bundled '{fileName}'");
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine("BootSplash::TryExtract", $"Could not install '{fileName}': {ex.Message}");
            }
        }

        private void ApplySkin()
        {
            QstrapSkin skin = QstrapSkins.Current;
            Color accent = QstrapSkins.Parse(skin.Accent);

            GlowInner.Color = Color.FromArgb(0xFF, accent.R, accent.G, accent.B);
            GlowOuter.Color = Color.FromArgb(0x00, accent.R, accent.G, accent.B);
            MarkBottom.Color = QstrapSkins.FromHsl(skin.BaseHue, Math.Max(skin.Saturation, 0.10), 0.78);
            SweepMid.Color = accent;
            Root.Background = new SolidColorBrush(QstrapSkins.Parse(skin.Background));
        }

        private void PlayVideo(string path)
        {
            App.Logger.WriteLine("BootSplash::PlayVideo", $"Playing boot video '{path}'");

            LogoStage.Visibility = Visibility.Collapsed;
            BootVideo.Visibility = Visibility.Visible;
            BootVideo.Source = new Uri(path);
            BootVideo.Play();

            StatusText.Text = "LOADING";

            // Safety net: never hang on a broken/looping file.
            var guard = new DispatcherTimerWrapper(TimeSpan.FromSeconds(12), Dismiss);
            guard.Start();
        }

        /// <summary>Mark rises and scales in, wordmark fades up, then the splash exits.</summary>
        private void PlayLogoIntro()
        {
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var back = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.6 };

            MarkScale.BeginAnimation(ScaleTransform.ScaleXProperty,
                new DoubleAnimation(0.7, 1, TimeSpan.FromMilliseconds(520)) { EasingFunction = back });
            MarkScale.BeginAnimation(ScaleTransform.ScaleYProperty,
                new DoubleAnimation(0.7, 1, TimeSpan.FromMilliseconds(520)) { EasingFunction = back });
            MarkSlide.BeginAnimation(TranslateTransform.YProperty,
                new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(520)) { EasingFunction = ease });

            Wordmark.BeginAnimation(OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(420))
                { BeginTime = TimeSpan.FromMilliseconds(220), EasingFunction = ease });

            Tagline.BeginAnimation(OpacityProperty,
                new DoubleAnimation(0, 0.55, TimeSpan.FromMilliseconds(420))
                { BeginTime = TimeSpan.FromMilliseconds(380), EasingFunction = ease });

            Glow.BeginAnimation(OpacityProperty,
                new DoubleAnimation(0.12, 0.4, TimeSpan.FromMilliseconds(900)) { EasingFunction = ease });

            var exit = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(320))
            {
                BeginTime = TimeSpan.FromMilliseconds(1750),
                EasingFunction = ease
            };
            exit.Completed += (_, _) => Dismiss();
            Root.BeginAnimation(OpacityProperty, exit);
        }

        /// <summary>Looping shimmer on the loading bar.</summary>
        private void StartSweep()
        {
            SweepSlide.BeginAnimation(TranslateTransform.XProperty,
                new DoubleAnimation(-160, 520, TimeSpan.FromMilliseconds(1300))
                {
                    RepeatBehavior = RepeatBehavior.Forever,
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                });
        }

        private void Video_Ended(object sender, RoutedEventArgs e) => DismissRespectingMinimum();

        /// <summary>Close, but never before the splash has been on screen long enough to see.</summary>
        private void DismissRespectingMinimum()
        {
            TimeSpan shown = DateTime.UtcNow - _shownAt;

            if (shown >= MinimumVisible)
            {
                Dismiss();
                return;
            }

            var wait = new DispatcherTimerWrapper(MinimumVisible - shown, Dismiss);
            wait.Start();
        }

        private void Video_Failed(object sender, ExceptionRoutedEventArgs e)
        {
            App.Logger.WriteLine("BootSplash::Video_Failed", e.ErrorException?.Message ?? "unknown");

            // Fall back to the logo rather than showing a black rectangle.
            BootVideo.Visibility = Visibility.Collapsed;
            LogoStage.Visibility = Visibility.Visible;
            StatusText.Text = "STARTING UP";
            PlayLogoIntro();
        }

        private void Skip_Click(object sender, MouseButtonEventArgs e) => Dismiss();

        private void Skip_Key(object sender, KeyEventArgs e) => Dismiss();

        private void Dismiss()
        {
            if (_closing)
                return;

            _closing = true;

            try
            {
                BootVideo.Stop();
                BootVideo.Close();
            }
            catch
            {
                // ignored
            }

            Close();
        }

        /// <summary>Tiny one-shot timer helper so the guard cannot leak.</summary>
        private sealed class DispatcherTimerWrapper
        {
            private readonly System.Windows.Threading.DispatcherTimer _timer;

            public DispatcherTimerWrapper(TimeSpan after, Action onTick)
            {
                _timer = new System.Windows.Threading.DispatcherTimer { Interval = after };
                _timer.Tick += (_, _) =>
                {
                    _timer.Stop();
                    onTick();
                };
            }

            public void Start() => _timer.Start();
        }
    }
}
