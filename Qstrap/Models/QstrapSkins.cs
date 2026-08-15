using System.Windows;
using System.Windows.Media;

namespace Qstrap.Models
{
    /// <summary>
    /// A colorway for the Qstrap home screen — background, accent and the family of
    /// tile tints are all derived from one base hue so every skin reads as a set.
    /// </summary>
    public record QstrapSkin(
        string Name,
        string Description,
        double BaseHue,
        string Background,
        string Accent,
        double Saturation = 0.60);

    public static class QstrapSkins
    {
        public static readonly QstrapSkin[] All =
        {
            new("Violet",   "The signature Qstrap look",       268, "#0B0A0F", "#7C5CFF"),
            new("Emerald",  "Cool greens, easy on the eyes",   152, "#070F0C", "#2FCF8F"),
            new("Crimson",  "Aggressive reds for ranked",      352, "#120708", "#FF4D6D"),
            new("Ocean",    "Deep blues, calm and clean",      201, "#060D14", "#2EA8E0"),
            new("Amber",    "Warm golds and sunset tones",      36, "#120D06", "#FFA62B"),
            new("Graphite", "Pure monochrome, zero noise",     220, "#0C0C0E", "#9AA3B2", 0.05),
        };

        /// <summary>Hue offsets that give each tile its own shade inside the skin's family.</summary>
        private static readonly double[] Spread = { -34, -20, -8, 4, 16, 28, 40, -44, 10, -14, 32 };

        public static QstrapSkin Current
        {
            get
            {
                string name = App.Settings.Prop.Skin;
                return All.FirstOrDefault(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) ?? All[0];
            }
        }

        public static Color TileColor(QstrapSkin skin, int index)
        {
            double hue = skin.BaseHue + Spread[index % Spread.Length];
            // gentle lightness variation so the grid has depth without going rainbow
            double light = 0.56 + ((index % 3) - 1) * 0.055;
            return FromHsl(hue, skin.Saturation, light);
        }

        public static Color Parse(string hex) => (Color)ColorConverter.ConvertFromString(hex);

        /// <summary>
        /// Push the skin's accent into the app-level resource dictionary so buttons,
        /// toggles and highlights all match the colourway instead of clashing.
        /// These are looked up as DynamicResource, so app-level entries win.
        /// </summary>
        public static void ApplyAccent(QstrapSkin skin)
        {
            Application? app = Application.Current;
            if (app is null)
                return;

            double sat = Math.Max(skin.Saturation, 0.10);
            Color accent = Parse(skin.Accent);
            Color lighter = FromHsl(skin.BaseHue, sat, 0.72);
            Color darker = FromHsl(skin.BaseHue, sat, 0.42);

            void Set(string key, object value) => app.Resources[key] = value;

            Set("SystemAccentColor", accent);
            Set("SystemAccentBrush", new SolidColorBrush(accent));
            Set("SystemAccentColorPrimary", accent);
            Set("SystemAccentColorSecondary", lighter);
            Set("SystemAccentColorTertiary", darker);
            Set("SystemAccentColorPrimaryBrush", new SolidColorBrush(accent));
            Set("SystemAccentColorSecondaryBrush", new SolidColorBrush(lighter));
            Set("SystemAccentColorTertiaryBrush", new SolidColorBrush(darker));
            Set("AccentFillColorDefaultBrush", new SolidColorBrush(accent));
            Set("AccentFillColorSecondaryBrush", new SolidColorBrush(lighter));
            Set("AccentTextFillColorPrimaryBrush", new SolidColorBrush(lighter));
            Set("AccentTextFillColorTertiaryBrush", new SolidColorBrush(accent));
            Set("ControlFillColorAccentBrush", new SolidColorBrush(accent));
        }

        /// <summary>HSL → RGB. h in degrees, s and l in 0..1.</summary>
        public static Color FromHsl(double h, double s, double l)
        {
            h = ((h % 360) + 360) % 360;
            double c = (1 - Math.Abs(2 * l - 1)) * s;
            double x = c * (1 - Math.Abs(h / 60 % 2 - 1));
            double m = l - c / 2;

            (double r, double g, double b) = h switch
            {
                < 60 => (c, x, 0d),
                < 120 => (x, c, 0d),
                < 180 => (0d, c, x),
                < 240 => (0d, x, c),
                < 300 => (x, 0d, c),
                _ => (c, 0d, x)
            };

            return Color.FromRgb(
                (byte)Math.Round((r + m) * 255),
                (byte)Math.Round((g + m) * 255),
                (byte)Math.Round((b + m) * 255));
        }
    }
}
