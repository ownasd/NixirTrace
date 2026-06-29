using System;
using System.IO;
using Newtonsoft.Json;

namespace Nixirtrace.Core
{
    public class AppSettings
    {
        public string FirebaseUrl { get; set; } = "https://nix-traceability-default-rtdb.firebaseio.com/";
        public string IrValidationCode { get; set; } = "irl";
        public string IndicationValidationCode { get; set; } = "IND";
        public string CameraValidationCode { get; set; } = "CAM";
        public string AdminPassword { get; set; } = "admin123";
        public int MinQrLength { get; set; } = 5;
        public int MaxQrLength { get; set; } = 50;
    }

    public static class SettingsManager
    {
        public static AppSettings Current { get; private set; } = new AppSettings();
        private static readonly string SettingsFile;

        static SettingsManager()
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nixirtrace");
            Directory.CreateDirectory(dir);
            SettingsFile = Path.Combine(dir, "settings.json");
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(SettingsFile))
                {
                    var loaded = JsonConvert.DeserializeObject<AppSettings>(File.ReadAllText(SettingsFile));
                    if (loaded != null) Current = loaded;
                }
            }
            catch { }
        }

        public static void Save()
        {
            try
            {
                File.WriteAllText(SettingsFile, JsonConvert.SerializeObject(Current, Formatting.Indented));
            }
            catch { }
        }
    }
}
