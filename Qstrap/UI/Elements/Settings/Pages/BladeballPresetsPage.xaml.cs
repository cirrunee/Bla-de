using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Qstrap.Models;
using WpfSymbolIcon = Wpf.Ui.Controls.SymbolIcon;

namespace Qstrap.UI.Elements.Settings.Pages
{
    /// <summary>Ten profiles composed only from Roblox's local allowlist.</summary>
    public partial class BladeballPresetsPage
    {
        private string? _activeKey;

        public BladeballPresetsPage()
        {
            InitializeComponent();
            BuildPresetCards();
            HighlightCurrentFps();
        }

        private void HighlightCurrentFps()
        {
            string current = RobloxSettings.GetFramerateCap().ToString();
            foreach (object child in FpsPanel.Children)
            {
                if (child is Wpf.Ui.Controls.Button button && button.Tag as string == current)
                {
                    Highlight(FpsPanel, button);
                    break;
                }
            }
        }

        private void BuildPresetCards()
        {
            PresetHost.Children.Clear();
            foreach (FlagPreset preset in FlagPresets.All)
                PresetHost.Children.Add(BuildCard(preset));
        }

        private Button BuildCard(FlagPreset preset)
        {
            bool isActive = preset.Key == _activeKey;
            Color tint = (Color)ColorConverter.ConvertFromString(preset.Tint);

            var iconBadge = new Border
            {
                Width = 44,
                Height = 44,
                CornerRadius = new CornerRadius(13),
                VerticalAlignment = VerticalAlignment.Top,
                Background = new SolidColorBrush(Color.FromArgb(0xD8, tint.R, tint.G, tint.B)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(0x55, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Child = new WpfSymbolIcon
                {
                    Symbol = preset.Icon,
                    FontSize = 22,
                    Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };

            var text = new StackPanel { Margin = new Thickness(12, 1, 0, 0) };
            text.Children.Add(new TextBlock
            {
                Text = preset.Name,
                FontSize = 14.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White
            });
            text.Children.Add(new TextBlock
            {
                Text = preset.Tagline,
                FontSize = 11.5,
                Opacity = 0.72,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 3, 0, 0)
            });
            text.Children.Add(new TextBlock
            {
                Text = $"{preset.Flags.Count} supported controls",
                FontSize = 10.5,
                Opacity = 0.48,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 6, 0, 0)
            });

            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(iconBadge);
            var textHost = new Grid { Width = 196 };
            textHost.Children.Add(text);
            row.Children.Add(textHost);

            var card = new Border
            {
                Width = 272,
                Padding = new Thickness(14),
                CornerRadius = new CornerRadius(16),
                Background = new SolidColorBrush(Color.FromArgb(
                    isActive ? (byte)0xF2 : (byte)0xE4,
                    (byte)(tint.R * 0.18 + 12),
                    (byte)(tint.G * 0.18 + 12),
                    (byte)(tint.B * 0.18 + 16))),
                BorderBrush = new SolidColorBrush(isActive
                    ? Color.FromArgb(0xFF, tint.R, tint.G, tint.B)
                    : Color.FromArgb(0x30, 255, 255, 255)),
                BorderThickness = new Thickness(isActive ? 1.6 : 1),
                Child = row,
                Effect = new DropShadowEffect
                {
                    BlurRadius = 16,
                    ShadowDepth = 4,
                    Direction = 270,
                    Opacity = 0.36,
                    Color = Colors.Black
                }
            };

            var button = new Button
            {
                Style = (Style)Resources["PresetCard"],
                Tag = preset.Key,
                Content = card,
                ToolTip = preset.Tagline
            };
            System.Windows.Automation.AutomationProperties.SetName(button, preset.Name);
            button.Click += Preset_Click;
            return button;
        }

        private void Preset_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag is not string key)
                return;

            FlagPreset? preset = FlagPresets.All.FirstOrDefault(p => p.Key == key);
            if (preset is null)
                return;

            foreach (string flag in FlagPresets.ManagedFlags)
                App.FastFlags.SetValue(flag, null);

            foreach (var pair in preset.Flags)
                App.FastFlags.SetValue(pair.Key, pair.Value);

            App.FastFlags.Save();
            bool uncapped = preset.Key == "maxfps";
            if (uncapped)
                RobloxSettings.SetUncapped(true);

            _activeKey = key;
            App.Settings.Prop.ActiveProfile = key;
            App.Settings.Save();
            BuildPresetCards();
            HighlightCurrentFps();

            StatusBar.Severity = Wpf.Ui.Controls.InfoBarSeverity.Success;
            Notify($"{preset.Name} applied - {preset.Flags.Count} supported controls written{(uncapped ? " and FPS set to Unlimited" : "")}. Relaunch Roblox to use them.");
        }

        private void Fps_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Wpf.Ui.Controls.Button button ||
                button.Tag is not string tag ||
                !int.TryParse(tag, out int fps))
                return;

            Highlight(FpsPanel, button);
            if (fps > 240)
                RobloxSettings.SetUncapped(true);
            else
                RobloxSettings.SetFramerateCap(fps);

            App.FastFlags.SetValue("DFIntTaskSchedulerTargetFps", null);
            App.FastFlags.SetValue("FFlagGameBasicSettingsFramerateCap5", null);
            App.FastFlags.Save();

            StatusBar.Severity = Wpf.Ui.Controls.InfoBarSeverity.Success;
            Notify(fps > 240
                ? "Roblox frame-rate target set to Unlimited."
                : $"Roblox frame-rate target set to {fps} FPS.");
        }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            foreach (string flag in FlagPresets.ManagedFlags)
                App.FastFlags.SetValue(flag, null);

            App.FastFlags.Save();
            _activeKey = null;
            App.Settings.Prop.ActiveProfile = "";
            App.Settings.Save();
            BuildPresetCards();

            StatusBar.Severity = Wpf.Ui.Controls.InfoBarSeverity.Informational;
            StatusBar.Title = "Reset";
            StatusBar.Message = "All Qstrap-managed overrides were removed.";
            StatusBar.IsOpen = true;
        }

        private void Notify(string message)
        {
            StatusBar.Title = "Applied";
            StatusBar.Message = message;
            StatusBar.IsOpen = true;
        }

        private static void Highlight(Panel panel, Wpf.Ui.Controls.Button selected)
        {
            foreach (object child in panel.Children)
                if (child is Wpf.Ui.Controls.Button button)
                    button.Appearance = Wpf.Ui.Common.ControlAppearance.Secondary;

            selected.Appearance = Wpf.Ui.Common.ControlAppearance.Primary;
        }
    }
}
