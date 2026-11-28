using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;

namespace BoxingTimer
{
    public static class StorageManager
    {
        private static readonly string BaseDir = AppDomain.CurrentDomain.BaseDirectory;
        private static readonly string ConfigPath = Path.Combine(BaseDir, "boxing_timer_config.json");
        private static readonly string PresetsPath = Path.Combine(BaseDir, "boxing_timer_presets.json");

        public static AppConfig CurrentConfig { get; set; } = AppConfig.CreateDefault();
        public static Dictionary<string, AppConfig> Presets { get; set; } = new Dictionary<string, AppConfig>();
        public static string LastLoadedPreset { get; set; } = null;
        public static bool PresetDirty { get; set; } = false;

        private static DataContractJsonSerializerSettings JsonSettings => new DataContractJsonSerializerSettings
        {
            UseSimpleDictionaryFormat = true
        };

        public static T Deserialize<T>(string json)
        {
            using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                var serializer = new DataContractJsonSerializer(typeof(T), JsonSettings);
                return (T)serializer.ReadObject(ms);
            }
        }

        public static string Serialize<T>(T obj)
        {
            using (var ms = new MemoryStream())
            {
                var serializer = new DataContractJsonSerializer(typeof(T), JsonSettings);
                serializer.WriteObject(ms, obj);
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public static T Clone<T>(T obj) => Deserialize<T>(Serialize(obj));

        public static void Load()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    CurrentConfig = Deserialize<AppConfig>(File.ReadAllText(ConfigPath, Encoding.UTF8));
                }
                if (File.Exists(PresetsPath))
                {
                    Presets = Deserialize<Dictionary<string, AppConfig>>(File.ReadAllText(PresetsPath, Encoding.UTF8))
                              ?? new Dictionary<string, AppConfig>();
                }
            }
            catch
            {
                CurrentConfig = AppConfig.CreateDefault();
                Presets = new Dictionary<string, AppConfig>();
            }
            CurrentConfig.EnsureDefaults();
            foreach (var kv in Presets) kv.Value?.EnsureDefaults();
        }

        public static void Save(bool skipDirty = false)
        {
            try
            {
                File.WriteAllText(ConfigPath, Serialize(CurrentConfig), Encoding.UTF8);
                File.WriteAllText(PresetsPath, Serialize(Presets), Encoding.UTF8);
            }
            catch { }

            if (!skipDirty && !string.IsNullOrEmpty(LastLoadedPreset) && !PresetDirty)
            {
                PresetDirty = true;
            }
        }

        public static string ExportFullBackupJson()
        {
            var pkg = new ExportPackage
            {
                Config = CurrentConfig,
                Presets = Presets,
                ExportType = "FULL_BACKUP"
            };
            return Serialize(pkg);
        }

        public static string ExportSinglePresetJson(string name)
        {
            var pkg = new ExportPackage
            {
                Config = Presets[name],
                ExportType = "SINGLE_PRESET",
                PresetName = name
            };
            return Serialize(pkg);
        }

        public static bool IsValidConfig(AppConfig cfg)
        {
            if (cfg == null || cfg.Phases == null || cfg.Phases.Count == 0) return false;
            foreach (var p in cfg.Phases)
            {
                if (p == null || p.Dur <= 0) return false;
            }
            return true;
        }
    }
}
