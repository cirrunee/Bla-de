using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Qstrap.Integrations;

namespace Qstrap.UI.Elements.Settings.Pages
{
    /// <summary>
    /// Configures the bounded region rejoin helper and tests representative
    /// datacenter addresses without modifying the user's firewall.
    /// </summary>
    public partial class RegionPage
    {
        private bool _loading;

        public RegionPage()
        {
            InitializeComponent();
            DataContext = this;
            LoadState();
        }

        private void LoadState()
        {
            _loading = true;

            foreach (string region in RegionFinder.DistinctRegions())
                RegionCombo.Items.Add(region);

            EnableToggle.IsChecked = App.Settings.Prop.RegionLockEnabled;

            string attempts = App.Settings.Prop.RegionLockMaxAttempts.ToString();
            foreach (ComboBoxItem item in AttemptsCombo.Items)
            {
                if ((item.Content as string) == attempts)
                {
                    AttemptsCombo.SelectedItem = item;
                    break;
                }
            }
            if (AttemptsCombo.SelectedItem is null)
                AttemptsCombo.SelectedIndex = 2; // 15

            RefreshFirewallStatus();

            string target = App.Settings.Prop.RegionLockTarget;
            if (!string.IsNullOrWhiteSpace(target) && RegionCombo.Items.Contains(target))
                RegionCombo.SelectedItem = target;

            _loading = false;

            // after the picker is populated, so the hero shows the real target
            RefreshHero();
        }

        private void Enable_Changed(object sender, RoutedEventArgs e)
        {
            if (_loading)
                return;

            bool on = EnableToggle.IsChecked == true;
            App.Settings.Prop.RegionLockEnabled = on;
            App.Settings.Save();
            RefreshHero();

            // the cool lock animation belongs to the safe option
            if (on)
            {
                string region = RegionCombo.SelectedItem as string ?? "your region";
                PlayLockAnimation(region);
            }
            else
            {
                PlayUnlockAnimation();
            }
        }

        private void Region_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_loading)
                return;

            App.Settings.Prop.RegionLockTarget = RegionCombo.SelectedItem as string ?? "";
            App.Settings.Save();
            RefreshHero();
        }

        /// <summary>Keeps the hero card in step with the picker and the lock toggle.</summary>
        private void RefreshHero()
        {
            if (HeroRegion == null)
                return;

            // hero wash follows the active skin
            Color accent = Models.QstrapSkins.Parse(Models.QstrapSkins.Current.Accent);
            HeroA.Color = Color.FromArgb(0x3D, accent.R, accent.G, accent.B);
            HeroB.Color = Color.FromArgb(0x00, accent.R, accent.G, accent.B);

            bool locked = EnableToggle?.IsChecked == true;
            string target = RegionCombo?.SelectedItem as string ?? "";

            HeroRegion.Text = locked && !string.IsNullOrWhiteSpace(target)
                ? target.Split(',')[0]
                : "Auto";

            HeroCaption.Text = locked && !string.IsNullOrWhiteSpace(target)
                ? $"Rejoining until you land in {target}."
                : "Roblox chooses the closest server for you.";
        }

        private async void AutoDetect_Click(object sender, RoutedEventArgs e)
        {
            ProbeButton.IsEnabled = false;
            ProbeButton.Content = "Testing datacenters...";
            ProbeBar.IsOpen = false;

            try
            {
                List<RegionFinder.RegionProbe> results = await RegionFinder.ProbeRegionsAsync();
                if (results.Count == 0)
                {
                    ProbeBar.Severity = Wpf.Ui.Controls.InfoBarSeverity.Warning;
                    ProbeBar.Title = "No ping replies";
                    ProbeBar.Message = "Your network or the datacenters blocked ICMP. Choose the nearest city manually; no settings were changed.";
                }
                else
                {
                    RegionFinder.RegionProbe best = results[0];
                    RegionCombo.SelectedItem = best.Region;

                    string runnersUp = string.Join(", ", results.Skip(1).Take(2)
                        .Select(result => $"{result.Region} {result.LatencyMs} ms"));

                    ProbeBar.Severity = Wpf.Ui.Controls.InfoBarSeverity.Success;
                    ProbeBar.Title = $"Best response: {best.Region} — {best.LatencyMs} ms";
                    ProbeBar.Message = string.IsNullOrWhiteSpace(runnersUp)
                        ? "Selected as your safe rejoin target."
                        : $"Selected automatically. Next best: {runnersUp}.";
                }
            }
            catch (Exception ex)
            {
                ProbeBar.Severity = Wpf.Ui.Controls.InfoBarSeverity.Error;
                ProbeBar.Title = "Latency test failed";
                ProbeBar.Message = ex.Message;
            }
            finally
            {
                ProbeBar.IsOpen = true;
                ProbeButton.Content = "Find lowest ping";
                ProbeButton.IsEnabled = true;
            }
        }

        private void Attempts_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_loading)
                return;

            if (AttemptsCombo.SelectedItem is ComboBoxItem item && int.TryParse(item.Content as string, out int value))
            {
                App.Settings.Prop.RegionLockMaxAttempts = Math.Clamp(value, 1, 50);
                App.Settings.Save();
            }
        }

        private void RefreshFirewallStatus()
        {
            bool active = FirewallRegionLock.IsActive();
            FirewallStatus.Text = active ? "Lock is ON" : "Lock is off";
            ActiveLockBar.IsOpen = active;
        }

        private async void FirewallApply_Click(object sender, RoutedEventArgs e)
        {
            await Task.CompletedTask;
            ShowFirewall(Wpf.Ui.Controls.InfoBarSeverity.Warning, "Retired",
                "Firewall region forcing is disabled because it can prevent Roblox from connecting.");
        }

        private async void FirewallRemove_Click(object sender, RoutedEventArgs e)
        {
            var (ok, message) = await Task.Run(() => FirewallRegionLock.Remove());

            ShowFirewall(ok ? Wpf.Ui.Controls.InfoBarSeverity.Informational : Wpf.Ui.Controls.InfoBarSeverity.Error,
                ok ? "Lock removed" : "Failed", message);
            RefreshFirewallStatus();

            if (ok)
                PlayUnlockAnimation();
        }

        #region Lock animation

        private static readonly Color LockedColor = Color.FromRgb(0x34, 0xE0, 0x7F);   // green
        private static readonly Color UnlockedColor = Color.FromRgb(0xC9, 0xA9, 0xFF);  // violet

        private static DoubleAnimation D(double from, double to, double ms, double beginMs = 0, IEasingFunction? ease = null) =>
            new(from, to, TimeSpan.FromMilliseconds(ms))
            {
                BeginTime = TimeSpan.FromMilliseconds(beginMs),
                EasingFunction = ease,
                FillBehavior = FillBehavior.HoldEnd
            };

        private static void Flash(SolidColorBrush brush, Color to, double ms, double beginMs) =>
            brush.BeginAnimation(SolidColorBrush.ColorProperty,
                new ColorAnimation(to, TimeSpan.FromMilliseconds(ms)) { BeginTime = TimeSpan.FromMilliseconds(beginMs) });

        private void PlayLockAnimation(string region)
        {
            LockRegionLabel.Text = region;
            LockOverlay.Visibility = Visibility.Visible;

            // reset
            LockScale.ScaleX = LockScale.ScaleY = 0.7;
            ShackleT.Y = -26;
            foreach (var b in new[] { ShackleBrush, BodyBorderBrush, KeyholeBrush, KeyholeBrush2 })
                b.Color = UnlockedColor;
            LockGlow.Opacity = 0; GlowScale.ScaleX = GlowScale.ScaleY = 0.6;
            Ring1.Opacity = Ring2.Opacity = DashRing.Opacity = 0;
            Ring1Scale.ScaleX = Ring1Scale.ScaleY = 0.3;
            Ring2Scale.ScaleX = Ring2Scale.ScaleY = 0.3;
            LockLabel.Opacity = LockRegionLabel.Opacity = 0; LabelT.Y = 14;

            var backOut = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.6 };
            var snap = new BounceEase { EasingMode = EasingMode.EaseOut, Bounces = 2, Bounciness = 2.4 };
            var quad = new QuadraticEase { EasingMode = EasingMode.EaseOut };

            // Single keyframe timeline owns the overlay opacity for the whole
            // sequence: fade in, hold the locked state, then fade out. (Two separate
            // fade-in/out animations on one property fight each other and flicker.)
            var overlay = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.HoldEnd };
            overlay.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            overlay.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(180))));
            overlay.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(3300))));
            overlay.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(3800)), quad));
            overlay.Completed += (_, _) => LockOverlay.Visibility = Visibility.Collapsed;
            LockOverlay.BeginAnimation(OpacityProperty, overlay);

            // padlock pops in
            var pop = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.HoldEnd };
            pop.KeyFrames.Add(new EasingDoubleKeyFrame(0.7, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            pop.KeyFrames.Add(new EasingDoubleKeyFrame(1.1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(320)), backOut));
            pop.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(520)), quad));
            LockScale.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
            LockScale.BeginAnimation(ScaleTransform.ScaleYProperty, (DoubleAnimationUsingKeyFrames)pop.Clone());

            // dashed ring fades in + rotates forever
            DashRing.BeginAnimation(OpacityProperty, D(0, 0.85, 400, 260));
            DashRotate.BeginAnimation(RotateTransform.AngleProperty,
                new DoubleAnimation(0, 360, TimeSpan.FromSeconds(9)) { RepeatBehavior = RepeatBehavior.Forever, BeginTime = TimeSpan.FromMilliseconds(260) });

            // shackle snaps shut
            ShackleT.BeginAnimation(TranslateTransform.YProperty, D(-26, 0, 460, 250, snap));

            // land: colour flash + glow + shockwave (~640ms)
            const double land = 660;
            Flash(ShackleBrush, LockedColor, 240, land);
            Flash(BodyBorderBrush, LockedColor, 240, land);
            Flash(KeyholeBrush, LockedColor, 240, land);
            Flash(KeyholeBrush2, LockedColor, 240, land);

            var glowPop = new DoubleAnimationUsingKeyFrames { BeginTime = TimeSpan.FromMilliseconds(land) };
            glowPop.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            glowPop.KeyFrames.Add(new EasingDoubleKeyFrame(0.95, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(140))));
            glowPop.KeyFrames.Add(new EasingDoubleKeyFrame(0.42, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(520)), quad));
            LockGlow.BeginAnimation(OpacityProperty, glowPop);
            GlowScale.BeginAnimation(ScaleTransform.ScaleXProperty, D(0.6, 1.12, 520, land, quad));
            GlowScale.BeginAnimation(ScaleTransform.ScaleYProperty, D(0.6, 1.12, 520, land, quad));

            Ring1.BeginAnimation(OpacityProperty, D(0.9, 0, 640, land, quad));
            Ring1Scale.BeginAnimation(ScaleTransform.ScaleXProperty, D(0.3, 2.7, 640, land, quad));
            Ring1Scale.BeginAnimation(ScaleTransform.ScaleYProperty, D(0.3, 2.7, 640, land, quad));
            Ring2.BeginAnimation(OpacityProperty, D(0.8, 0, 640, land + 130, quad));
            Ring2Scale.BeginAnimation(ScaleTransform.ScaleXProperty, D(0.3, 2.4, 640, land + 130, quad));
            Ring2Scale.BeginAnimation(ScaleTransform.ScaleYProperty, D(0.3, 2.4, 640, land + 130, quad));

            // labels rise in
            LockLabel.BeginAnimation(OpacityProperty, D(0, 1, 320, land + 80));
            LabelT.BeginAnimation(TranslateTransform.YProperty, D(14, 0, 380, land + 80, backOut));
            LockRegionLabel.BeginAnimation(OpacityProperty, D(0, 1, 320, land + 200));
        }

        private void PlayUnlockAnimation()
        {
            LockRegionLabel.Text = "";
            LockOverlay.Visibility = Visibility.Visible;

            LockScale.ScaleX = LockScale.ScaleY = 1.0;
            ShackleT.Y = 0;
            foreach (var b in new[] { ShackleBrush, BodyBorderBrush, KeyholeBrush, KeyholeBrush2 })
                b.Color = LockedColor;
            LockGlow.Opacity = 0.35; GlowScale.ScaleX = GlowScale.ScaleY = 1.0;
            Ring1.Opacity = Ring2.Opacity = DashRing.Opacity = 0;
            LockLabel.Opacity = 1; LabelT.Y = 0; LockRegionLabel.Opacity = 0;
            LockLabel.Text = "REGION UNLOCKED";

            var backOut = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.7 };
            var quad = new QuadraticEase { EasingMode = EasingMode.EaseOut };

            // shackle pops open + colour back to violet
            ShackleT.BeginAnimation(TranslateTransform.YProperty, D(0, -26, 380, 120, backOut));
            Flash(ShackleBrush, UnlockedColor, 260, 120);
            Flash(BodyBorderBrush, UnlockedColor, 260, 120);
            Flash(KeyholeBrush, UnlockedColor, 260, 120);
            Flash(KeyholeBrush2, UnlockedColor, 260, 120);
            LockGlow.BeginAnimation(OpacityProperty, D(0.35, 0, 400, 120, quad));

            // one timeline for the overlay: fade in, hold, fade out
            var overlay = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.HoldEnd };
            overlay.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            overlay.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(150))));
            overlay.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1700))));
            overlay.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2100)), quad));
            overlay.Completed += (_, _) =>
            {
                LockOverlay.Visibility = Visibility.Collapsed;
                LockLabel.Text = "REGION LOCKED";
            };
            LockOverlay.BeginAnimation(OpacityProperty, overlay);
        }

        #endregion

        private void ShowFirewall(Wpf.Ui.Controls.InfoBarSeverity severity, string title, string message)
        {
            FirewallBar.Severity = severity;
            FirewallBar.Title = title;
            FirewallBar.Message = message;
            FirewallBar.IsOpen = true;
        }

        private void Resolve_Click(object sender, RoutedEventArgs e)
        {
            string ip = IpBox.Text?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(ip))
                ip = "128.116.48.33";

            RegionFinder.Datacenter? dc = RegionFinder.Resolve(ip);

            if (dc is null)
            {
                LookupBar.Severity = Wpf.Ui.Controls.InfoBarSeverity.Error;
                LookupBar.Title = "Unknown";
                LookupBar.Message = $"{ip} isn't in the datacenter table. It may be a new Roblox range.";
            }
            else
            {
                LookupBar.Severity = Wpf.Ui.Controls.InfoBarSeverity.Success;
                LookupBar.Title = RegionFinder.FriendlyName(dc);
                LookupBar.Message = $"{ip} → {dc.City}, {dc.Region}, {dc.Country} ({dc.Cidr})";
            }

            LookupBar.IsOpen = true;
        }

        public string DatacenterCount => $"{RegionFinder.Table.Count} known datacenter ranges loaded.";
    }
}
