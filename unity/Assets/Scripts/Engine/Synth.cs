using System.Collections.Generic;
using UnityEngine;

// A tiny Web Audio stand-in: oscillators and filtered noise with the same exponential envelopes the
// web game uses (gain from 0.0001 up to vol in 6 ms, then down to 0.0001), slow two-oscillator pads,
// four buses (music, amb, fx, ui), a master gain and a soft compressor. Mixed in OnAudioFilterRead.
public class Synth : MonoBehaviour
{
    public static Synth I;
    public const int MUSIC = 0, AMB = 1, FX = 2, UI = 3;
    public static float master = .2f; public static bool muted; public static readonly float[] bus = { .5f, .7f, .9f, .8f };

    class Voice
    {
        public int kind, wave, bus; public double f0, f1, start, dur, end, phase, phase2; public float vol;
        public int ft; public float b0, b1, b2, a1, a2, x1, x2, y1, y2;
    }
    readonly List<Voice> live = new List<Voice>(), pend = new List<Voice>();
    readonly object gate = new object();
    double sr = 48000, now; float env = 0; uint rng = 2463534242;

    void Awake() { I = this; sr = AudioSettings.outputSampleRate; }

    // seconds of audio already mixed; new sounds are scheduled a little ahead of it
    double Now { get { return now / sr + .03; } }

    // wave: 0 sine, 1 triangle, 2 square, 3 sawtooth
    public static int Wave(string t) { return t == "triangle" ? 1 : t == "square" ? 2 : t == "sawtooth" ? 3 : 0; }
    public void Tone(float f, float dur, float vol, int wave, float to, float delay, int b)
    {
        if (vol <= 0) return; double t = Now + delay;
        Add(new Voice { kind = 0, wave = wave, f0 = f, f1 = to <= 0 ? f : to, start = t, dur = dur, end = t + dur + .02, vol = vol, bus = b });
    }
    // type: lowpass, highpass, bandpass (q as in Web Audio)
    public void Hiss(float f, float dur, float vol, string type, float delay, float q, int b)
    {
        if (vol <= 0) return; double t = Now + delay; var v = new Voice { kind = 1, start = t, dur = dur, end = t + dur + .02, vol = vol, bus = b };
        Biquad(v, type, f, q); Add(v);
    }
    public void Pad(float f, float dur, float vol, float delay)
    {
        if (vol <= 0) return; double t = Now + delay;
        Add(new Voice { kind = 2, f0 = f, start = t, dur = dur, end = t + dur + .1, vol = vol, bus = MUSIC });
    }
    void Add(Voice v) { lock (gate) { if (pend.Count < 256) pend.Add(v); } }

    void Biquad(Voice v, string type, float f, float q)
    {
        float w = 2 * Mathf.PI * Mathf.Clamp(f, 10, (float)sr * .49f) / (float)sr, cs = Mathf.Cos(w), sn = Mathf.Sin(w);
        if (type == "bandpass")
        {
            float al = sn / (2 * Mathf.Max(.0001f, q)), a0 = 1 + al;
            v.b0 = al / a0; v.b1 = 0; v.b2 = -al / a0; v.a1 = -2 * cs / a0; v.a2 = (1 - al) / a0;
        }
        else
        {
            float ql = Mathf.Pow(10, q / 20), al = sn / (2 * ql), a0 = 1 + al;
            if (type == "highpass") { v.b0 = (1 + cs) / 2 / a0; v.b1 = -(1 + cs) / a0; v.b2 = v.b0; }
            else { v.b0 = (1 - cs) / 2 / a0; v.b1 = (1 - cs) / a0; v.b2 = v.b0; }
            v.a1 = -2 * cs / a0; v.a2 = (1 - al) / a0;
        }
    }

    static double Osc(int wave, double ph)
    {
        double p = ph - System.Math.Floor(ph);
        switch (wave)
        {
            case 1: return p < .25 ? p * 4 : p < .75 ? 2 - p * 4 : p * 4 - 4;
            case 2: return p < .5 ? 1 : -1;
            case 3: return 2 * p - 1;
            default: return System.Math.Sin(p * 2 * System.Math.PI);
        }
    }
    static double Ramp(double a, double b, double u) { return a * System.Math.Pow(b / a, u < 0 ? 0 : u > 1 ? 1 : u); }

    void OnAudioFilterRead(float[] data, int ch)
    {
        lock (gate) { live.AddRange(pend); pend.Clear(); }
        int n = data.Length / ch; float m = muted ? 0 : master;
        for (int i = 0; i < n; i++)
        {
            double t = (now + i) / sr; float s = 0;
            for (int k = 0; k < live.Count; k++)
            {
                var v = live[k]; if (t < v.start || t > v.end) continue;
                double u = t - v.start, g;
                if (v.kind == 2) g = u < v.dur * .4 ? Ramp(.0001, v.vol, u / (v.dur * .4)) : Ramp(v.vol, .0001, (u - v.dur * .4) / (v.dur * .6));
                else g = u < .006 ? Ramp(.0001, System.Math.Max(.0002, v.vol), u / .006) : Ramp(System.Math.Max(.0002, v.vol), .0001, (u - .006) / System.Math.Max(.001, v.dur - .006));
                double x;
                if (v.kind == 0) { double f = Ramp(v.f0, v.f1, u / v.dur); v.phase += f / sr; x = Osc(v.wave, v.phase); }
                else if (v.kind == 2) { v.phase += v.f0 / sr; v.phase2 += v.f0 * 1.003 / sr; x = Osc(0, v.phase) + .35 * Osc(1, v.phase2); }
                else
                {
                    rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; float w = rng / 2147483648f - 1;
                    float y = v.b0 * w + v.b1 * v.x1 + v.b2 * v.x2 - v.a1 * v.y1 - v.a2 * v.y2; v.x2 = v.x1; v.x1 = w; v.y2 = v.y1; v.y1 = y; x = y;
                }
                s += (float)(x * g) * bus[v.bus];
            }
            s *= m;
            // a soft compressor: follow the level and pull loud passages down, then clip gently
            float a = Mathf.Abs(s); env = a > env ? env + (a - env) * .02f : env * .99995f;
            if (env > .25f) s *= .25f / env + (1 - .25f / env) * .08f;
            s = (float)System.Math.Tanh(s * 1.2f);
            for (int c = 0; c < ch; c++) data[i * ch + c] += s;
        }
        now += n;
        live.RemoveAll(v => (now / sr) > v.end);
    }
}
