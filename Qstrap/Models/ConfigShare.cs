using System.IO;
using System.Text;
using System.Text.Json;

namespace Qstrap.Models
{
    /// <summary>
    /// Turns the user's current setup into a short shareable code and back again.
    /// Lets someone post their exact Blade config for others to paste in, instead
    /// of screenshotting a flag list.
    /// </summary>
    public static class ConfigShare
    {
        private const string Prefix = "BLADE1:";

        private sealed class Payload
        {
            public string Profile { get; set; } = "";
            public Dictionary<string, string> Flags { get; set; } = new();
        }

        public static string Export()
        {
            var payload = new Payload
            {
                Profile = App.Settings.Prop.ActiveProfile,
                Flags = App.FastFlags.Prop
                    .ToDictionary(pair => pair.Key, pair => pair.Value?.ToString() ?? "")
            };

            string json = JsonSerializer.Serialize(payload);
            byte[] raw = Encoding.UTF8.GetBytes(json);

            using var output = new MemoryStream();
            using (var gzip = new System.IO.Compression.GZipStream(output, System.IO.Compression.CompressionLevel.Optimal, true))
                gzip.Write(raw, 0, raw.Length);

            return Prefix + Convert.ToBase64String(output.ToArray());
        }

        /// <summary>Applies a share code. Returns how many flags were written.</summary>
        public static int Import(string code)
        {
            code = code.Trim();

            if (!code.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
                throw new FormatException("That doesn't look like a Blade share code.");

            byte[] compressed = Convert.FromBase64String(code[Prefix.Length..]);

            using var input = new MemoryStream(compressed);
            using var gzip = new System.IO.Compression.GZipStream(input, System.IO.Compression.CompressionMode.Decompress);
            using var reader = new StreamReader(gzip, Encoding.UTF8);

            Payload? payload = JsonSerializer.Deserialize<Payload>(reader.ReadToEnd())
                ?? throw new FormatException("The share code is empty or corrupted.");

            // Replace only Blade-managed flags so the user's own extras survive.
            foreach (string managed in FlagPresets.ManagedFlags)
                App.FastFlags.SetValue(managed, null);

            foreach (var pair in payload.Flags)
                App.FastFlags.SetValue(pair.Key, pair.Value);

            App.FastFlags.Save();

            App.Settings.Prop.ActiveProfile = payload.Profile;
            App.Settings.Save();

            return payload.Flags.Count;
        }
    }
}
