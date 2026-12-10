using System;
using System.Collections.Generic;
using UnityEngine;

// UN//CUT – procedural sound. UncutSynth renders room tone, the wall clock and tension music in real time;
// UncutSfx builds short effect clips once at start-up. No audio files needed.
namespace Uncut
{
    [RequireComponent(typeof(AudioSource))]
    public class UncutSynth : MonoBehaviour
    {
        // Written from the main thread, read on the audio thread.
        public volatile float tension;      // 0..1 – rises towards the deadline
        public volatile bool musicOn = true;
        public volatile bool ambienceOn = true;
        public volatile float masterVolume = 0.9f;
        public volatile bool calm = true;    // intro / ending: softer music without the pulse

        int sampleRate;
        double time;
        float brown;
        float musicGain, pulseGain;
        readonly System.Random rng = new System.Random(7);

        void Awake()
        {
            sampleRate = AudioSettings.outputSampleRate;
            var src = GetComponent<AudioSource>();
            // A silent looping clip keeps the source playing, so OnAudioFilterRead is called continuously.
            src.clip = AudioClip.Create("uncut-silence", sampleRate, 1, sampleRate, false);
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0;
            src.volume = 1;
            src.Play();
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            double dt = 1.0 / sampleRate;
            float ten = Mathf.Clamp01(tension);
            bool music = musicOn, amb = ambienceOn, isCalm = calm;
            float master = masterVolume;
            double bpm = 56 + ten * 52;
            double beat = 60.0 / bpm;
            float targetMusic = music ? 1f : 0f;
            float targetPulse = music && !isCalm ? 1f : 0f;

            for (int i = 0; i < data.Length; i += channels)
            {
                // Smooth fades instead of clicks when toggling.
                musicGain += (targetMusic - musicGain) * 0.00005f;
                pulseGain += (targetPulse - pulseGain) * 0.00003f;
                double s = 0;

                if (amb)
                {
                    float white = (float)(rng.NextDouble() * 2 - 1);
                    brown = (brown + 0.02f * white) / 1.02f;
                    s += brown * 0.32;                                   // room tone
                    s += Math.Sin(2 * Math.PI * 50 * time) * 0.0015;     // mains hum
                    double sec = time % 1.0;                              // wall clock
                    if (sec < 0.006) s += Math.Sin(2 * Math.PI * 2600 * sec) * (1 - sec / 0.006) * 0.035;
                }

                if (musicGain > 0.0001f)
                {
                    double lfo = 0.6 + 0.4 * Math.Sin(2 * Math.PI * 0.05 * time);
                    double pad = Math.Sin(2 * Math.PI * 110 * time) + 0.8 * Math.Sin(2 * Math.PI * 110.7 * time)
                        + 0.55 * Math.Sin(2 * Math.PI * 130.81 * time) + 0.45 * Math.Sin(2 * Math.PI * 164.81 * time)
                        + 0.25 * Math.Sin(2 * Math.PI * 220.4 * time);
                    s += pad * 0.0055 * lfo * (0.8 + 0.5 * ten) * musicGain;

                    if (pulseGain > 0.0001f)
                    {
                        double bp = time % beat;
                        double env = Math.Exp(-bp * 9);
                        s += Math.Sin(2 * Math.PI * (46 + 38 * Math.Exp(-bp * 30)) * bp) * env * (0.025 + 0.07 * ten) * pulseGain;
                        if (ten > 0.5)
                        {
                            double half = (time + beat / 2) % beat;
                            s += Math.Sin(2 * Math.PI * 1760 * half) * Math.Exp(-half * 70) * 0.014 * ((ten - 0.5) / 0.5) * pulseGain;
                        }
                    }
                }

                float v = (float)(s * master);
                for (int c = 0; c < channels; c++) data[i + c] += v;
                time += dt;
            }
        }
    }

    public static class UncutSfx
    {
        const int Rate = 44100;

        static AudioClip Make(string name, float seconds, Func<double, double> f)
        {
            int n = Mathf.CeilToInt(Rate * seconds);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp((float)f(i / (double)Rate), -1f, 1f);
            var clip = AudioClip.Create("uncut-" + name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static double Sin(double hz, double t) => Math.Sin(2 * Math.PI * hz * t);
        static double Tri(double hz, double t) => 2 * Math.Abs(2 * ((t * hz) % 1) - 1) - 1;

        public static Dictionary<string, AudioClip> Build()
        {
            var rng = new System.Random(3);
            double Noise() => rng.NextDouble() * 2 - 1;
            var clips = new Dictionary<string, AudioClip>();

            clips["click"] = Make("click", 0.05f, t => (Sin(1900, t) * 0.5 + Noise() * 0.15) * Math.Exp(-t * 120) * 0.5);
            clips["tick"] = Make("tick", 0.06f, t => Sin(560, t) * Math.Exp(-t * 60) * 0.35);

            double lp = 0;
            clips["whoosh"] = Make("whoosh", 0.6f, t =>
            {
                double k = 0.02 + 0.25 * Math.Sin(Math.PI * t / 0.6);
                lp += (Noise() - lp) * k;
                return lp * Math.Sin(Math.PI * t / 0.6) * 0.55;
            });

            double a = 0, b = 0;
            clips["paper"] = Make("paper", 0.32f, t =>
            {
                double n = Noise();
                a += (n - a) * 0.35; b += (n - b) * 0.05;
                double crackle = rng.NextDouble() < 0.02 ? Noise() * 2 : 0;
                return ((a - b) + crackle * 0.3) * Math.Sin(Math.PI * Math.Min(1, t / 0.32)) * 0.35;
            });

            clips["pin"] = Make("pin", 0.25f, t => (Sin(2100, t) + 0.6 * Sin(3170, t) + 0.3 * Sin(4720, t)) * Math.Exp(-t * 22) * 0.18 + Noise() * Math.Exp(-t * 300) * 0.2);
            clips["type"] = Make("type", 0.08f, t => (Noise() * Math.Exp(-t * 90) * 0.5 + Sin(170, t) * Math.Exp(-t * 50) * 0.4));
            clips["buzz"] = Make("buzz", 0.62f, t =>
            {
                bool on = t < 0.24 || (t > 0.34 && t < 0.58);
                return on ? (Math.Sign(Sin(150, t)) * 0.25 + Sin(300, t) * 0.15) * (0.6 + 0.4 * Sin(30, t)) * 0.45 : 0;
            });
            clips["notify"] = Make("notify", 0.3f, t => (t < 0.11 ? Sin(880, t) * Math.Exp(-t * 18) : Sin(1320, t) * Math.Exp(-(t - 0.11) * 14)) * 0.3);
            clips["success"] = Make("success", 0.45f, t =>
            {
                double s = 0;
                double[] notes = { 523.25, 659.25, 783.99 };
                for (int i = 0; i < 3; i++) { double st = t - i * 0.07; if (st > 0) s += Sin(notes[i], st) * Math.Exp(-st * 7); }
                return s * 0.18;
            });
            clips["fail"] = Make("fail", 0.4f, t => (t < 0.14 ? Tri(330, t) : Tri(247, t)) * Math.Exp(-(t % 0.14) * 9) * 0.22);
            clips["stamp"] = Make("stamp", 0.4f, t => Sin(68, t) * Math.Exp(-t * 14) * 0.7 + Noise() * Math.Exp(-t * 60) * 0.35);
            clips["alert"] = Make("alert", 0.75f, t =>
            {
                double seg = t % 0.25;
                return (seg < 0.16 ? Sin(t < 0.25 || t > 0.5 ? 440 : 330, t) : 0) * Math.Exp(-seg * 6) * 0.25;
            });
            clips["publish"] = Make("publish", 0.55f, t =>
            {
                double s = 0;
                double[] notes = { 392, 523.25, 659.25, 783.99 };
                for (int i = 0; i < 4; i++) { double st = t - i * 0.08; if (st > 0) s += Sin(notes[i], st) * Math.Exp(-st * 6); }
                return s * 0.15;
            });
            clips["evidence"] = clips["success"];
            return clips;
        }
    }
}
