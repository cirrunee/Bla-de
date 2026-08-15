using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Qstrap.Models;
using Qstrap.RobloxInterfaces;
using WpfSymbolIcon = Wpf.Ui.Controls.SymbolIcon;

namespace Qstrap.UI.Elements.Settings.Pages
{
    /// <summary>
    /// BLADE dashboard: launch hero, live status of what is actually applied, and
    /// shortcuts into the pages that change it.
    /// </summary>
    public partial class HomePage
    {
        private record QuickAction(string Tag, string Label, string Caption, Wpf.Ui.Common.SymbolRegular Icon);

        private static readonly QuickAction[] Actions =
        {
            new("Presets",   "Profiles",   "Performance presets", Wpf.Ui.Common.SymbolRegular.Flash24),
            new("MyFlags",   "My Flags",   "Add your own",        Wpf.Ui.Common.SymbolRegular.Flag24),
            new("Region",    "Region",     "Server tools",        Wpf.Ui.Common.SymbolRegular.Globe24),
            new("Skins",     "Appearance", "Colourways",          Wpf.Ui.Common.SymbolRegular.Color24),
            new("Launcher",  "Launcher",   "Startup behaviour",   Wpf.Ui.Common.SymbolRegular.Rocket24),
        };

        public HomePage()
        {
            InitializeComponent();
            Loaded += (_, _) =>
            {
                ApplySkin();
                RefreshStatus();
                BuildActions();
            };
        }

        private void ApplySkin()
        {
            QstrapSkin skin = QstrapSkins.Current;
            Color accent = QstrapSkins.Parse(skin.Accent);

            HeroA.Color = Color.FromArgb(0x4C, accent.R, accent.G, accent.B);
            HeroB.Color = Color.FromArgb(0x00, accent.R, accent.G, accent.B);
            StreakBrush.Color = accent;
        }

        private void RefreshStatus()
        {
            // profile
            string profileKey = App.Settings.Prop.ActiveProfile;
            FlagPreset? profile = FlagPresets.All.FirstOrDefault(p => p.Key == profileKey);
            StatProfile.Text = profile?.Name ?? "None";

            // fps target
            try
            {
                int cap = RobloxSettings.GetFramerateCap();
                StatFps.Text = cap <= 0 ? "Default" : cap > 240 ? "Unlimited" : cap.ToString();
            }
            catch
            {
                StatFps.Text = "Default";
            }

            // region
            StatRegion.Text = App.Settings.Prop.RegionLockEnabled &&
                              !string.IsNullOrWhiteSpace(App.Settings.Prop.RegionLockTarget)
                ? App.Settings.Prop.RegionLockTarget.Split(',')[0]
                : "Auto";

            // flag count
            int flags = App.FastFlags.Prop.Count;
            StatFlags.Text = flags.ToString();

            HeroSubtitle.Text = profile is null
                ? "No performance profile applied yet — open Profiles to pick one."
                : $"{profile.Name} applied · {flags} flag{(flags == 1 ? "" : "s")} active.";
        }

        private void BuildActions()
        {
            ActionHost.Children.Clear();
            Color accent = QstrapSkins.Parse(QstrapSkins.Current.Accent);

            foreach (QuickAction action in Actions)
            {
                var icon = new WpfSymbolIcon
                {
                    Symbol = action.Icon,
                    FontSize = 20,
                    Foreground = new SolidColorBrush(accent),
                    VerticalAlignment = VerticalAlignment.Center
                };

                var text = new StackPanel { Margin = new Thickness(11, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                text.Children.Add(new TextBlock
                {
                    Text = action.Label,
                    FontSize = 13.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Brushes.White
                });
                text.Children.Add(new TextBlock
                {
                    Text = action.Caption,
                    FontSize = 10.5,
                    Opacity = 0.5,
                    Foreground = Brushes.White,
                    Margin = new Thickness(0, 2, 0, 0)
                });

                var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(16, 0, 0, 0) };
                row.Children.Add(icon);
                row.Children.Add(text);

                var button = new Button
                {
                    Style = (Style)Resources["QuickAction"],
                    Tag = action.Tag,
                    Content = row
                };
                System.Windows.Automation.AutomationProperties.SetName(button, action.Label);
                button.Click += Action_Click;
                ActionHost.Children.Add(button);
            }
        }

        private void Launch_Click(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this)?.DataContext is ViewModels.Settings.MainWindowViewModel vm)
                vm.SaveAndLaunchSettings();
        }

        private void Action_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag is not string tag)
                return;

            Type? pageType = tag switch
            {
                "Presets" => typeof(BladeballPresetsPage),
                "MyFlags" => typeof(FastFlagEditorPage),
                "Region" => typeof(RegionPage),
                "Skins" => typeof(SkinsPage),
                "Launcher" => typeof(BehaviourPage),
                _ => null
            };

            if (pageType is not null && Window.GetWindow(this) is MainWindow window)
                window.Navigate(pageType);
        }
    }
}
