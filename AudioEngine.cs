using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace BoxingTimer
{
    public static class AudioEngine
    {
        private static readonly Dictionary<string, byte[]> WavBuffers = new Dictionary<string, byte[]>();
        private static CancellationTokenSource _scheduledCts = new CancellationTokenSource();
        private static readonly object _lock = new object();

        [DllImport("winmm.dll", SetLastError = true)]
        private static extern bool PlaySound(byte[] pszSound, IntPtr hmod, uint fdwSound);

        private const uint SND_ASYNC = 0x0001;
        private const uint SND_MEMORY = 0x0004;
        private const uint SND_NODEFAULT = 0x0002;

        public static void RegenerateBuffers()
        {
            var cfg = StorageManager.CurrentConfig;
            lock (_lock)
            {
                WavBuffers["gong"] = BuildWav(cfg.Audio.Gong.Freq, cfg.Audio.Gong.Type, 1.0, cfg.Volume, cfg.Audio.Gong.Vol);
                WavBuffers["tick"] = BuildWav(cfg.Audio.Tick.Freq, cfg.Audio.Tick.Type, 0.15, cfg.Volume, cfg.Audio.Tick.Vol);
                WavBuffers["sprint"] = BuildWav(cfg.Audio.Sprint.Freq, cfg.Audio.Sprint.Type, 0.8, cfg.Volume, cfg.Audio.Sprint.Vol);
                WavBuffers["warning"] = BuildWav(1000, "sine", 0.15, cfg.Volume, 1.0);
            }
        }

        private static byte[] BuildWav(int freq, string waveType, double durSec, double masterVol, double channelVol)
        {
            int sampleRate = 44100;
            int numSamples = (int)Math.Ceiling(sampleRate * durSec);
            short[] samples = new short[numSamples];

            double gain = Math.Pow(masterVol, 2) * Math.Pow(channelVol, 2);
            if (gain > 1.0) gain = 1.0;

            for (int i = 0; i < numSamples; i++)
            {
                double t = (double)i / sampleRate;
                double raw = 0.0;
                switch (waveType)
                {
                    case "square":
                        raw = Math.Sin(2.0 * Math.PI * freq * t) > 0 ? 1.0 : -1.0;
                        break;
                    case "sine":
                        raw = Math.Sin(2.0 * Math.PI * freq * t);
                        break;
                    case "sawtooth":
                        raw = 2.0 * ((freq * t) % 1.0) - 1.0;
                        break;
                    case "triangle":
                        raw = 2.0 * Math.Abs(2.0 * ((freq * t) % 1.0) - 1.0) - 1.0;
                        break;
                }

                // Envelope anti-click identico alla PWA (10ms fade-in/out)
                double env = t < 0.01 ? t / 0.01 : (t > durSec - 0.01 ? (durSec - t) / 0.01 : 1.0);
                if (env < 0) env = 0;

                double val = raw * env * gain * 32000.0;
                if (val > 32767) val = 32767;
                if (val < -32768) val = -32768;
                samples[i] = (short)val;
            }

            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                int byteRate = sampleRate * 2;
                int dataSize = numSamples * 2;

                bw.Write(new[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + dataSize);
                bw.Write(new[] { 'W', 'A', 'V', 'E' });
                bw.Write(new[] { 'f', 'm', 't', ' ' });
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(sampleRate);
                bw.Write(byteRate);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(new[] { 'd', 'a', 't', 'a' });
                bw.Write(dataSize);

                for (int i = 0; i < numSamples; i++)
                    bw.Write(samples[i]);

                return ms.ToArray();
            }
        }

        private static void PlayBuffer(string name)
        {
            byte[] buf;
            lock (_lock)
            {
                if (!WavBuffers.ContainsKey(name)) RegenerateBuffers();
                buf = WavBuffers[name];
            }
            PlaySound(buf, IntPtr.Zero, SND_MEMORY | SND_ASYNC | SND_NODEFAULT);
        }

        public static void StopAllScheduled()
        {
            lock (_lock)
            {
                _scheduledCts.Cancel();
                _scheduledCts = new CancellationTokenSource();
            }
            PlaySound(null, IntPtr.Zero, 0);
        }

        public static void Gong() => PlayBuffer("gong");
        public static void Tick() => PlayBuffer("tick");
        public static void Sprint() => PlayBuffer("sprint");

        public static void Warning()
        {
            CancellationToken token;
            lock (_lock) token = _scheduledCts.Token;

            PlayBuffer("warning");
            System.Threading.Tasks.Task.Delay(500, token).ContinueWith(t => { if (!t.IsCanceled) PlayBuffer("warning"); });
            System.Threading.Tasks.Task.Delay(1000, token).ContinueWith(t => { if (!t.IsCanceled) PlayBuffer("warning"); });
        }

        public static void TickCountdown()
        {
            CancellationToken token;
            lock (_lock) token = _scheduledCts.Token;

            PlayBuffer("tick");
            System.Threading.Tasks.Task.Delay(1000, token).ContinueWith(t => { if (!t.IsCanceled) PlayBuffer("tick"); });
            System.Threading.Tasks.Task.Delay(2000, token).ContinueWith(t => { if (!t.IsCanceled) PlayBuffer("tick"); });
        }
    }
}
