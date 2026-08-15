using System;
using System.IO;
using System.Text.Json;
using Qstrap;

public static class QstrapRobloxSettingsManager // lowk didnt know what tf to name this file
{
    public class QstrapRobloxSettings
    {
        public int MemoryCleanerIntervalSeconds { get; set; }
    }

    private static readonly string FolderPath = Paths.Base;

    private static readonly string FilePath =
        Path.Combine(FolderPath, "QstrapRobloxSaves.json");

    public static QstrapRobloxSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath))
                return new QstrapRobloxSettings();

            string json = File.ReadAllText(FilePath);
            return JsonSerializer.Deserialize<QstrapRobloxSettings>(json)
                   ?? new QstrapRobloxSettings();
        }
        catch
        {
            return new QstrapRobloxSettings();
        }
    }

    public static void Save(QstrapRobloxSettings settings)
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
