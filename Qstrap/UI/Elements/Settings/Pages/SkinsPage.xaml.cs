using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Qstrap.Models;

namespace Qstrap.UI.Elements.Settings.Pages
{
    /// <summary>
    /// Colourway picker. Each card is a live miniature of the home screen so you
    /// can see exactly what you're getting before applying it.
    /// </summary>
    public partial class SkinsPage
    {
        public SkinsPage()
        {
            InitializeComponent();
            BuildCards();
        }

        private void BuildCards()
        {
            SkinHost.Children.Clear();
            string active = App.Settings.Prop.Skin;

            foreach (QstrapSkin skin in QstrapSkins.All)
                SkinHost.Children.Add(BuildCard(skin, skin.Name.Equals(active, StringComparison.OrdinalIgnoreCase)));
        }

        private Button BuildCard(QstrapSkin skin, bool isActive)
        {
            Color accent = QstrapSkins.Parse(skin.Accent);

            // mini home-screen preview: backdrop + a 2x4 grid of tinted tiles
            var swatchGrid = new UniformGrid { Rows = 2, Columns = 4, Margin = new Thickness(14, 14, 14, 10) };
            for (int i = 0; i < 8; i++)
            {
                Color tint = QstrapSkins.TileColor(skin, i);
                swatchGrid.Children.Add(new Border
                {
                    Width = 30,
                    Height = 30,
                    Margin = new Thickness(3),
                    CornerRadius = new CornerRadius(9),
                    Background = new SolidColorBrush(Color.FromArgb(0xE0, tint.R, tint.G, tint.B)),
                    BorderBrush = new SolidColorBrush(Color.FromArgb(0x50, 255, 255, 255)),
                    BorderThickness = new Thickness(1)
                });
            }

            var name = new TextBlock
            {
                Text = skin.Name,
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                Margin = new Thickness(16, 0, 16, 0)
            };

            var desc = new TextBlock
            {
                Text = skin.Description,
                FontSize = 11,
                Opacity = 0.72,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(16, 1, 16, 12)
            };

            var stack = new StackPanel();
            stack.Children.Add(swatchGrid);
            stack.Children.Add(name);
            stack.Children.Add(desc);

            if (isActive)
            {
                stack.Children.Add(new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(0x38, accent.R, accent.G, accent.B)),
                    BorderBrush = new SolidColorBrush(accent),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Margin = new Thickness(16, 0, 16, 12),
                    Padding = new Thickness(8, 3, 8, 3),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Child = new TextBlock
                    {
                        Text = "ACTIVE",
                        FontSize = 10,
                        FontWeight = FontWeights.Bold,
                        Foreground = new SolidColorBrush(accent)
                    }
                });
            }

            var card = new Border
            {
                Width = 210,
                CornerRadius = new CornerRadius(18),
                Background = new SolidColorBrush(QstrapSkins.Parse(skin.Background)),
                BorderBrush = new SolidColorBrush(isActive
                    ? accent
                    : Color.FromArgb(0x33, 255, 255, 255)),
                BorderThickness = new Thickness(isActive ? 2 : 1),
                Child = stack,
                Effect = new DropShadowEffect
                {
                    BlurRadius = 20,
                    ShadowDepth = 5,
                    Direction = 270,
                    Opacity = 0.5,
                    Color = Colors.Black
                }
            };

            var button = new Button
            {
                Style = (Style)Resources["SkinCard"],
                Tag = skin.Name,
                Content = card,
                ToolTip = skin.Description
            };
            System.Windows.Automation.AutomationProperties.SetName(button, $"{skin.Name} skin");
            button.Click += Skin_Click;
            return button;
        }

        private void Skin_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button b || b.Tag is not string name)
                return;

            App.Settings.Prop.Skin = name;
            App.Settings.Save();

            // recolour the whole app immediately, not just the home grid
            QstrapSkins.ApplyAccent(QstrapSkins.Current);
            BuildCards();

            SkinBar.Title = $"{name} applied";
            SkinBar.Message = "Accent updated — head back Home to see the full look.";
            SkinBar.IsOpen = true;
        }
    }
}
