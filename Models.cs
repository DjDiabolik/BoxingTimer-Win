using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace BoxingTimer
{
    [DataContract]
    public class AppConfig
    {
        [DataMember(Name = "phases", Order = 0)]
        public List<PhaseConfig> Phases { get; set; } = new List<PhaseConfig>();

        [DataMember(Name = "theme", Order = 1)]
        public ThemeConfig Theme { get; set; } = new ThemeConfig();

        [DataMember(Name = "audio", Order = 2)]
        public AudioSettings Audio { get; set; } = new AudioSettings();

        [DataMember(Name = "volume", Order = 3)]
        public double Volume { get; set; } = 0.7;

        [DataMember(Name = "voiceEnabled", Order = 4)]
        public bool VoiceEnabled { get; set; } = false;

        [DataMember(Name = "window", Order = 5, EmitDefaultValue = false)]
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
        [DataMember(Name = "type", Order = 0)]
        public string Type { get; set; } = "fight";

        [DataMember(Name = "dur", Order = 1)]
        public int Dur { get; set; } = 60;

        [DataMember(Name = "label", Order = 2)]
        public string Label { get; set; } = "";

        [DataMember(Name = "random", Order = 3, EmitDefaultValue = false)]
        public RandomConfig Random { get; set; }

        [DataMember(Name = "tickEnd", Order = 4, EmitDefaultValue = false)]
        public ToggleConfig TickEnd { get; set; }

        [DataMember(Name = "warning", Order = 5, EmitDefaultValue = false)]
        public ToggleConfig Warning { get; set; }
    }

    [DataContract]
    public class RandomConfig
    {
        [DataMember(Name = "active", Order = 0)]
        public bool Active { get; set; }

        [DataMember(Name = "min", Order = 1)]
        public int Min { get; set; } = 5;

        [DataMember(Name = "max", Order = 2)]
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
        [DataMember(Name = "gong", Order = 0)]
        public SoundChannelConfig Gong { get; set; }

        [DataMember(Name = "tick", Order = 1)]
        public SoundChannelConfig Tick { get; set; }

        [DataMember(Name = "sprint", Order = 2)]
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
        [DataMember(Name = "type", Order = 0)]
        public string Type { get; set; } = "square";

        [DataMember(Name = "freq", Order = 1)]
        public int Freq { get; set; } = 440;

        [DataMember(Name = "vol", Order = 2)]
        public double Vol { get; set; } = 1.0;
    }

    [DataContract]
    public class ExportPackage
    {
        [DataMember(Name = "config", Order = 0)]
        public AppConfig Config { get; set; }

        [DataMember(Name = "presets", Order = 1, EmitDefaultValue = false)]
        public Dictionary<string, AppConfig> Presets { get; set; }

        [DataMember(Name = "exportType", Order = 2)]
        public string ExportType { get; set; }

        [DataMember(Name = "presetName", Order = 3, EmitDefaultValue = false)]
        public string PresetName { get; set; }
    }
}
