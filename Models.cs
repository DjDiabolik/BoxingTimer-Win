using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace BoxingTimer
{
    [DataContract]
    public class AppConfig
    {
        [DataMember(Name = "phases")]
        public List<PhaseConfig> Phases { get; set; } = new List<PhaseConfig>();

        [DataMember(Name = "theme")]
        public ThemeConfig Theme { get; set; } = new ThemeConfig();

        [DataMember(Name = "audio")]
        public AudioSettings Audio { get; set; } = new AudioSettings();

        [DataMember(Name = "volume")]
        public double Volume { get; set; } = 0.7;

        [DataMember(Name = "voiceEnabled")]
        public bool VoiceEnabled { get; set; } = false;

        [DataMember(Name = "window", EmitDefaultValue = false)]
        public WindowConfig Window { get; set; }

        public static AppConfig CreateDefault()
        {
            return new AppConfig
            {
                Phases = new List<PhaseConfig>
                {
                    new PhaseConfig
                    {
                        Type = "fight",
                        Dur = 180,
                        Label = "",
                        Random = new RandomConfig { Active = false, Min = 5, Max = 10 },
                        TickEnd = new ToggleConfig { Active = false }
                    },
                    new PhaseConfig
                    {
                        Type = "rest",
                        Dur = 60,
                        Label = "",
                        Random = new RandomConfig { Active = false, Min = 5, Max = 10 },
                        Warning = new ToggleConfig { Active = true }
                    }
                },
                Theme = ThemeConfig.CreateDefault(),
                Audio = AudioSettings.CreateDefault(),
                Volume = 0.7,
                VoiceEnabled = false
            };
        }

        public void EnsureDefaults()
        {
            if (Theme == null) Theme = ThemeConfig.CreateDefault();
            if (string.IsNullOrWhiteSpace(Theme.Fight)) Theme.Fight = "#2e7d32";
            if (string.IsNullOrWhiteSpace(Theme.Rest)) Theme.Rest = "#d32f2f";

            if (Audio == null) Audio = AudioSettings.CreateDefault();
            if (Audio.Gong == null) Audio.Gong = new SoundChannelConfig { Type = "square", Freq = 200, Vol = 1.0 };
            if (Audio.Tick == null) Audio.Tick = new SoundChannelConfig { Type = "square", Freq = 800, Vol = 1.0 };
            if (Audio.Sprint == null) Audio.Sprint = new SoundChannelConfig { Type = "square", Freq = 600, Vol = 1.0 };

            if (Phases == null || Phases.Count == 0)
            {
                Phases = CreateDefault().Phases;
            }

            foreach (var p in Phases)
            {
                if (p.Dur < 1) p.Dur = 1;
                if (p.Type == "rest" && p.Warning == null) p.Warning = new ToggleConfig { Active = false };
                if (p.Type == "fight")
                {
                    if (p.Random == null) p.Random = new RandomConfig { Active = false, Min = 5, Max = 10 };
                    if (p.TickEnd == null) p.TickEnd = new ToggleConfig { Active = false };
                }
            }
        }
    }

    [DataContract]
    public class WindowConfig
    {
        [DataMember(Name = "mainW")]
        public int MainW { get; set; }

        [DataMember(Name = "mainH")]
        public int MainH { get; set; }

        [DataMember(Name = "mainX", EmitDefaultValue = false)]
        public int? MainX { get; set; }

        [DataMember(Name = "mainY", EmitDefaultValue = false)]
        public int? MainY { get; set; }

        [DataMember(Name = "settingsW")]
        public int SettingsW { get; set; }

        [DataMember(Name = "settingsH")]
        public int SettingsH { get; set; }
    }

    [DataContract]
    public class PhaseConfig
    {
        [DataMember(Name = "type")]
        public string Type { get; set; } = "fight";

        [DataMember(Name = "dur")]
        public int Dur { get; set; } = 60;

        [DataMember(Name = "label")]
        public string Label { get; set; } = "";

        [DataMember(Name = "random", EmitDefaultValue = false)]
        public RandomConfig Random { get; set; }

        [DataMember(Name = "tickEnd", EmitDefaultValue = false)]
        public ToggleConfig TickEnd { get; set; }

        [DataMember(Name = "warning", EmitDefaultValue = false)]
        public ToggleConfig Warning { get; set; }
    }

    [DataContract]
    public class RandomConfig
    {
        [DataMember(Name = "active")]
        public bool Active { get; set; }

        [DataMember(Name = "min")]
        public int Min { get; set; } = 5;

        [DataMember(Name = "max")]
        public int Max { get; set; } = 10;
    }

    [DataContract]
    public class ToggleConfig
    {
        [DataMember(Name = "active")]
        public bool Active { get; set; }
    }

    [DataContract]
    public class ThemeConfig
    {
        [DataMember(Name = "fight")]
        public string Fight { get; set; } = "#2e7d32";

        [DataMember(Name = "rest")]
        public string Rest { get; set; } = "#d32f2f";

        public static ThemeConfig CreateDefault() => new ThemeConfig { Fight = "#2e7d32", Rest = "#d32f2f" };
    }

    [DataContract]
    public class AudioSettings
    {
        [DataMember(Name = "gong")]
        public SoundChannelConfig Gong { get; set; }

        [DataMember(Name = "tick")]
        public SoundChannelConfig Tick { get; set; }

        [DataMember(Name = "sprint")]
        public SoundChannelConfig Sprint { get; set; }

        public static AudioSettings CreateDefault() => new AudioSettings
        {
            Gong = new SoundChannelConfig { Type = "square", Freq = 200, Vol = 1.0 },
            Tick = new SoundChannelConfig { Type = "square", Freq = 800, Vol = 1.0 },
            Sprint = new SoundChannelConfig { Type = "square", Freq = 600, Vol = 1.0 }
        };
    }

    [DataContract]
    public class SoundChannelConfig
    {
        [DataMember(Name = "type")]
        public string Type { get; set; } = "square";

        [DataMember(Name = "freq")]
        public int Freq { get; set; } = 440;

        [DataMember(Name = "vol")]
        public double Vol { get; set; } = 1.0;
    }

    [DataContract]
    public class ExportPackage
    {
        [DataMember(Name = "config")]
        public AppConfig Config { get; set; }

        [DataMember(Name = "presets", EmitDefaultValue = false)]
        public Dictionary<string, AppConfig> Presets { get; set; }

        [DataMember(Name = "exportType")]
        public string ExportType { get; set; }

        [DataMember(Name = "presetName", EmitDefaultValue = false)]
        public string PresetName { get; set; }
    }
}
