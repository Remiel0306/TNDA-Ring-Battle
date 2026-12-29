using UnityEngine;

[DisallowMultipleComponent]
public sealed class RingAudio : MonoBehaviour
{
    public enum Cue { Wall, Paddle, Rotor, Power, Parry, Pocket, Split, Point, Lost }
    [Range(0,1)] public float volume = .55f;
    AudioSource source;
    readonly AudioClip[] clips = new AudioClip[9];
    readonly float[] next = new float[9];

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0;
        Tone(Cue.Wall, .065f, .18f, 310, 160);
        Tone(Cue.Paddle, .09f, .33f, 710, 350);
        Tone(Cue.Rotor, .13f, .25f, 370, 880);
        Tone(Cue.Power, .16f, .34f, 175, 690);
        Tone(Cue.Parry, .16f, .24f, 880, 880, 1320);
        Tone(Cue.Pocket, .42f, .31f, 640, 85);
        Tone(Cue.Split, .066f, .30f, 523, 523, 659, 784);
        Tone(Cue.Point, .14f, .34f, 659, 659, 784, 1047);
        Tone(Cue.Lost, .16f, .30f, 392, 392, 294, 196);
    }

    // Synthesize short arcade tones once. Each note has a soft attack and release.
    void Tone(Cue cue, float seconds, float level, float start, float end, params float[] tail)
    {
        const int rate = 44100;
        int count = Mathf.RoundToInt(seconds * rate);
        var data = new float[count * (tail.Length + 1)];
        for (int n = 0; n <= tail.Length; n++)
        {
            float phase = 0;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                float hz = n == 0 ? Mathf.Lerp(start, end, t) : tail[n - 1];
                phase += 2 * Mathf.PI * hz / rate;
                float envelope = Mathf.Min(1, i / 120f) * (1 - t) * (1 - t);
                data[n * count + i] = level * envelope * (Mathf.Sin(phase) + .18f * Mathf.Sin(2 * phase));
            }
        }
        var clip = AudioClip.Create(cue.ToString(), data.Length, 1, rate, false);
        clip.SetData(data, 0);
        clips[(int)cue] = clip;
    }

    public void Play(Cue cue)
    {
        int i = (int)cue;
        if (Time.time < next[i]) return;
        next[i] = Time.time + .045f;
        source.PlayOneShot(clips[i], volume * RingMenu.Volume);
    }

    void OnDestroy()
    {
        foreach (var clip in clips) if (clip) Destroy(clip);
    }
}
