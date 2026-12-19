using Sachiel.Models;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;


namespace Sachiel.Services
{
    public class AppSettingsService
    {
        private readonly string _configDirectory;
        private readonly string _configPath;

        public string? ExportFolder { get; set; }
        public DateOnly? LastDate { get; set; }
        public Local? LastLocal { get; set; }
        public string? Version { get; set; }

        public AppSettingsService()
        {
            _configDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Config");
            _configPath = Path.Combine(_configDirectory, "settings.json");
        }
        private class AppSettings
        {
            public string? ExportFolder { get; set; }
            public DateOnly? LastDate { get; set; }
            public Local? LastLocal { get; set; }
            public string? Version { get; set; }
        }

        public void Load()
        {
            try
            {
                if (!File.Exists(_configPath)) return;
                string json = File.ReadAllText(_configPath);
                AppSettings? settings = JsonSerializer.Deserialize<AppSettings>(json);
                if (settings != null)
                {
                    ExportFolder = settings.ExportFolder;
                    LastDate = settings.LastDate;
                    LastLocal = settings.LastLocal;
                    Version = settings.Version;
    }
            }
            catch
            {
                ExportFolder = null;
                LastDate = null;
                LastLocal = null;
                Version = null;
            }
        }

        public bool Save()
        {
            try
            {
                Directory.CreateDirectory(_configDirectory);
                AppSettings settings = new() { ExportFolder = ExportFolder, LastDate = LastDate, LastLocal = LastLocal };
                string json = JsonSerializer.Serialize(settings, _jsonOptions);
                File.WriteAllText(_configPath, json);
                return true;
            }
            catch
            {
                return false;
            }
        }
        private static readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

    }
}