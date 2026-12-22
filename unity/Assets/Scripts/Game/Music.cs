using UnityEngine;

// The music tracks (Resources/Music): the chill one loops all the time; while a boss is alive the boss
// track takes over, until the boss falls or you wake up in the village.
public partial class Game
{
    AudioSource calm, fight; float calmK = 1, fightK, calmHold; bool fighting, calmPaused;

    void MusicSetup()
    {
        var g = new GameObject("Music"); calm = MusicSource(g, "background"); fight = MusicSource(g, "boss");
        calm.Play();
    }
    static AudioSource MusicSource(GameObject g, string name)
    {
        var a = g.AddComponent<AudioSource>(); a.clip = Resources.Load<AudioClip>("Music/" + name);
        a.loop = true; a.playOnAwake = false; a.spatialBlend = 0; a.volume = 0; a.priority = 0; return a;
    }
    static bool BossFight()
    {
        if (bs != null && !bs.dead) return true;
        foreach (var b in beasts) if (b.boss && !b.dead) return true;
        return false;
    }
    // the winning jingle, with a moment of room before the chill track comes back
    void Victory() { Sfx("victory"); calmHold = 3; }

    void MusicPlay(float dt)
    {
        bool f = BossFight();
        if (f && !fighting) { fight.Stop(); fight.Play(); calmHold = 0; }
        fighting = f; calmHold -= dt;
        calmK = Mathf.MoveTowards(calmK, f || calmHold > 0 ? 0 : 1, dt * (f ? 3 : .8f));
        fightK = f ? 1 : Mathf.MoveTowards(fightK, 0, dt * 4);
        // the chill track picks up where it left off
        if (calmK <= 0 && !calmPaused) { calm.Pause(); calmPaused = true; }
        else if (calmK > 0 && calmPaused) { calm.UnPause(); calmPaused = false; }
        if (fightK <= 0 && fight.isPlaying) fight.Stop();
        float v = Synth.muted || !Application.isFocused ? 0 : Mathf.Clamp01(Settings.music * Settings.master * 5);
        calm.volume = v * calmK * .35f; fight.volume = v * fightK * .9f;
    }
}
