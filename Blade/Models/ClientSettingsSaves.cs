using System;
using System.IO;
using System.Text.Json;
using Blade;

public static class BladeRobloxSettingsManager // lowk didnt know what tf to name this file
{
    public class BladeRobloxSettings
    {
        public int MemoryCleanerIntervalSeconds { get; set; }
    }

    private static readonly string FolderPath = Paths.Base;

    private static readonly string FilePath =
        Path.Combine(FolderPath, "BladeRobloxSaves.json");

    public static BladeRobloxSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath))
                return new BladeRobloxSettings();

            string json = File.ReadAllText(FilePath);
            return JsonSerializer.Deserialize<BladeRobloxSettings>(json)
                   ?? new BladeRobloxSettings();
        }
        catch
        {
            return new BladeRobloxSettings();
        }
    }

    public static void Save(BladeRobloxSettings settings)
    {
        try
        {
            if (!Directory.Exists(FolderPath))
                Directory.CreateDirectory(FolderPath);

            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };

            string json = JsonSerializer.Serialize(settings, options);
            File.WriteAllText(FilePath, json);
        }
        catch
        {
        }
    }
}
