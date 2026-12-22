using System.Collections.Generic;
using UnityEngine;

// Recorded sounds from the free itch.io packs (Resources/Sfx, CC0). Snd.Play tries these first and falls back
// to the synthesized sounds, so a missing clip never means silence. Variants are named name_1, name_2, ...
public class Clips : MonoBehaviour
{
    static Clips I;
    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    static readonly Dictionary<string, List<AudioClip>> sets = new Dictionary<string, List<AudioClip>>();
    static readonly Dictionary<string, int> last = new Dictionary<string, int>();
    AudioSource[] pool; int next;
    static float voiceT;

    static void Ensure()
    {
        if (I != null) return;
        var g = new GameObject("Clips"); DontDestroyOnLoad(g); I = g.AddComponent<Clips>();
        I.pool = new AudioSource[16];
        for (int i = 0; i < I.pool.Length; i++) { var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0; I.pool[i] = a; }
    }

    static AudioClip Get(string n)
    {
        if (!cache.TryGetValue(n, out var c)) cache[n] = c = Resources.Load<AudioClip>("Sfx/" + n);
        return c;
    }

    // all clips called prefix_1, prefix_2, ... that exist
    static List<AudioClip> Set(string prefix)
    {
        if (sets.TryGetValue(prefix, out var l)) return l;
        l = new List<AudioClip>();
        for (int i = 1; i < 16; i++) { var c = Get(prefix + "_" + i); if (c == null) break; l.Add(c); }
        sets[prefix] = l; return l;
    }

    static float Bus(string bus) { return bus == "ui" ? Settings.ui : bus == "amb" ? Settings.amb : Settings.fx; }

    static bool Go(AudioClip c, float vol, float pitch, string bus)
    {
        if (c == null || Synth.muted || vol <= 0 || !Application.isFocused) return c != null;
        Ensure();
        float v = Mathf.Clamp01(vol * Bus(bus) * Settings.master * 5f);
        if (v <= 0) return true;
        var a = I.pool[I.next]; I.next = (I.next + 1) % I.pool.Length;
        a.pitch = pitch; a.volume = v; a.clip = c; a.Play();
        return true;
    }

    // one named clip
    public static bool One(string name, float vol = 1, float pitch = 1, string bus = "fx") { return Go(Get(name), vol, pitch, bus); }

    // a random variant, never the same twice in a row
    public static bool Var(string prefix, float vol = 1, float pitch = 1, string bus = "fx")
    {
        var l = Set(prefix); if (l.Count == 0) return false;
        int i = Random.Range(0, l.Count); if (l.Count > 1 && last.TryGetValue(prefix, out var p) && p == i) i = (i + 1) % l.Count;
        last[prefix] = i; return Go(l[i], vol, pitch, bus);
    }

    // short effort sounds of the main character; a cooldown keeps them from piling up
    public static void Voice(float chance = 1, float vol = .8f)
    {
        if (Time.time < voiceT || Random.value > chance) return;
        var c = Get("voice_" + Random.Range(0, 11)); if (c == null) return;
        voiceT = Time.time + c.length + Random.Range(.6f, 1.6f);
        Go(c, vol, Random.Range(.96f, 1.04f), "fx");
    }
}
