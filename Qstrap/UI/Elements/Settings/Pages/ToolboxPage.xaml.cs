using System.Diagnostics;
using System.IO;
using System.Windows;
using Qstrap.Models;

namespace Qstrap.UI.Elements.Settings.Pages
{
    /// <summary>
    /// Extras that solve real problems: share your setup as a code, repair a stuck
    /// Roblox install, and manage the boot video.
    /// </summary>
    public partial class ToolboxPage
    {
        private bool _loading;

        public ToolboxPage()
        {
            InitializeComponent();
            LoadState();
        }

        private void LoadState()
        {
            _loading = true;

            SplashToggle.IsChecked = App.Settings.Prop.ShowBootSplash;
            StatLaunches.Text = App.Settings.Prop.LaunchCount.ToString();
            StatLast.Text = string.IsNullOrWhiteSpace(App.Settings.Prop.LastPlayed)
                ? "Never"
                : App.Settings.Prop.LastPlayed;
            StatFlagCount.Text = App.FastFlags.Prop.Count.ToString();

            RefreshVideoStatus();

            _loading = false;
        }

        private void RefreshVideoStatus()
        {
            string? video = Boot.BootSplash.FindBootVideo();

            if (video is null)
            {
                VideoStatus.Text = "No boot video installed — Blade shows its animated logo instead.";
                RemoveVideoButton.IsEnabled = false;
            }
            else
            {
                var info = new FileInfo(video);
                VideoStatus.Text = $"Playing {info.Name} ({info.Length / 1024 / 1024} MB) on startup.";
                RemoveVideoButton.IsEnabled = true;
            }
        }

        #region Share codes

        private void Export_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                CodeBox.Text = ConfigShare.Export();
                Notify(ShareBar, Wpf.Ui.Controls.InfoBarSeverity.Success, "Code ready",
                    "Hit Copy, then paste it anywhere you like.");
            }
            catch (Exception ex)
            {
                Notify(ShareBar, Wpf.Ui.Controls.InfoBarSeverity.Error, "Export failed", ex.Message);
            }
        }

        private void Copy_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(CodeBox.Text))
            {
                Notify(ShareBar, Wpf.Ui.Controls.InfoBarSeverity.Warning, "Nothing to copy",
                    "Press Export mine first.");
                return;
            }

            try
            {
                Clipboard.SetText(CodeBox.Text);
                Notify(ShareBar, Wpf.Ui.Controls.InfoBarSeverity.Success, "Copied",
                    "The share code is on your clipboard.");
            }
            catch (Exception ex)
            {
                Notify(ShareBar, Wpf.Ui.Controls.InfoBarSeverity.Error, "Copy failed", ex.Message);
            }
        }

        private void Import_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(CodeBox.Text))
            {
                Notify(ShareBar, Wpf.Ui.Controls.InfoBarSeverity.Warning, "Paste a code first",
                    "Drop a BLADE1:... code into the box above.");
                return;
            }

            try
            {
                int count = ConfigShare.Import(CodeBox.Text);
                StatFlagCount.Text = App.FastFlags.Prop.Count.ToString();

                Notify(ShareBar, Wpf.Ui.Controls.InfoBarSeverity.Success, "Config applied",
                    $"{count} flag{(count == 1 ? "" : "s")} written. Relaunch Roblox to use them.");
            }
            catch (Exception ex)
            {
                Notify(ShareBar, Wpf.Ui.Controls.InfoBarSeverity.Error, "Couldn't apply that code", ex.Message);
            }
        }

        #endregion

        #region Repair

        private void Repair_Click(object sender, RoutedEventArgs e)
        {
            int killed = 0;
            long freedBytes = 0;
            var problems = new List<string>();

            // 1. close stuck Roblox processes
            foreach (string name in new[] { "RobloxPlayerBeta", "RobloxCrashHandler" })
            {
                foreach (Process process in Process.GetProcessesByName(name))
                {
                    try
                    {
                        process.Kill(true);
                        process.WaitForExit(4000);
                        killed++;
                    }
                    catch (Exception ex)
                    {
                        problems.Add($"{name}: {ex.Message}");
                    }
                    finally
                    {
                        process.Dispose();
                    }
                }
            }

            // 2. clear Roblox's temp cache (it rebuilds itself)
            try
            {
                string cache = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Temp", "Roblox");

                if (Directory.Exists(cache))
                {
                    foreach (FileInfo file in new DirectoryInfo(cache).EnumerateFiles("*", SearchOption.AllDirectories))
                    {
                        try
                        {
                            freedBytes += file.Length;
                            file.Delete();
                        }
                        catch
                        {
                            freedBytes -= file.Length; // still in use — leave it
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                problems.Add($"cache: {ex.Message}");
            }

            string summary =
                $"Closed {killed} Roblox process{(killed == 1 ? "" : "es")} and freed {Math.Max(0, freedBytes) / 1024 / 1024} MB of cache.";

            if (problems.Count > 0)
                summary += $" Some items were in use and were skipped.";

            Notify(RepairBar, Wpf.Ui.Controls.InfoBarSeverity.Success, "Repair complete", summary);
            App.Logger.WriteLine("ToolboxPage::Repair", summary);
        }

        private void OpenFolder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo(Paths.Base) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Notify(RepairBar, Wpf.Ui.Controls.InfoBarSeverity.Error, "Couldn't open folder", ex.Message);
            }
        }

        #endregion

        #region Boot video

        private void Splash_Changed(object sender, RoutedEventArgs e)
        {
            if (_loading)
                return;

            App.Settings.Prop.ShowBootSplash = SplashToggle.IsChecked == true;
            App.Settings.Save();
        }

        private void ChooseVideo_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Choose a boot video",
                Filter = "Video files|*.mp4;*.webm;*.wmv;*.avi;*.mov|All files|*.*"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                // Remove any existing boot video first so only one can win.
                RemoveBootVideoFiles();

                string extension = Path.GetExtension(dialog.FileName).ToLowerInvariant();
                string destination = Path.Combine(Paths.Base, "boot" + extension);

                Directory.CreateDirectory(Paths.Base);
                File.Copy(dialog.FileName, destination, true);

                RefreshVideoStatus();
                Notify(VideoBar, Wpf.Ui.Controls.InfoBarSeverity.Success, "Boot video set",
                    "It plays the next time Blade starts. Use Preview to see it now.");
            }
            catch (Exception ex)
            {
                Notify(VideoBar, Wpf.Ui.Controls.InfoBarSeverity.Error, "Couldn't set that video", ex.Message);
            }
        }

        private void RemoveVideo_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                RemoveBootVideoFiles();
                RefreshVideoStatus();
                Notify(VideoBar, Wpf.Ui.Controls.InfoBarSeverity.Informational, "Boot video removed",
                    "Blade will show its animated logo instead.");
            }
            catch (Exception ex)
            {
                Notify(VideoBar, Wpf.Ui.Controls.InfoBarSeverity.Error, "Couldn't remove it", ex.Message);
            }
        }

        private void PreviewBoot_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                new Boot.BootSplash().ShowDialog();
            }
            catch (Exception ex)
            {
                Notify(VideoBar, Wpf.Ui.Controls.InfoBarSeverity.Error, "Preview failed", ex.Message);
            }
        }

        private static void RemoveBootVideoFiles()
        {
            foreach (string extension in new[] { ".mp4", ".webm", ".wmv", ".avi", ".mov" })
            {
                string path = Path.Combine(Paths.Base, "boot" + extension);
                if (File.Exists(path))
                    File.Delete(path);
            }
        }

        #endregion

        private static void Notify(Wpf.Ui.Controls.InfoBar bar, Wpf.Ui.Controls.InfoBarSeverity severity,
            string title, string message)
        {
            bar.Severity = severity;
            bar.Title = title;
            bar.Message = message;
            bar.IsOpen = true;
        }
    }
}
