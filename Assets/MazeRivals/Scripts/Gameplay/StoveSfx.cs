using UnityEngine;

// Suara kompor yang dibuat lewat kode (tanpa file): desis peringatan, whoosh api menyala, dan letupan saat bola terbakar.
public static class StoveSfx
{
    const int Rate = 44100;
    static AudioClip _hiss, _ignite, _burn, _boom;

    public static void PlayWarning() => Play(ref _hiss, MakeHiss, 0.35f, 1f);
    public static void PlayFlyby() => Play(ref _ignite, MakeIgnite, 0.35f, 1.5f);
    public static void PlayIgnite() => Play(ref _ignite, MakeIgnite, 0.6f, 1f);
    public static void PlayExplosion() => Play(ref _boom, MakeBoom, 0.9f, 1f);
    public static void PlayBurn() => Play(ref _burn, MakeBurn, 0.7f, 1f);

    delegate AudioClip Maker();

    static void Play(ref AudioClip cache, Maker make, float volume, float pitch)
    {
        if (cache == null) cache = make();
        var am = AudioManager.Instance;
        if (am != null) am.PlayClip(cache, SoundBus.Sfx, volume, pitch);
    }

    static AudioClip Make(string name, float seconds, System.Func<float, float, float> gen)
    {
        int n = (int)(Rate * seconds);
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            data[i] = Mathf.Clamp(gen(t, t / seconds), -1f, 1f);
        }
        var clip = AudioClip.Create(name, n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip MakeHiss()
    {
        var rng = new System.Random(11);
        float lp = 0f;
        return Make("kompor_desis", 1.0f, (t, k) =>
        {
            float noise = (float)(rng.NextDouble() * 2 - 1);
            lp += (noise - lp) * 0.55f;                         // desis (noise agak tinggi)
            float tick = (Mathf.Repeat(t * 4f, 1f) < 0.06f) ? 0.5f : 0f;   // klik pemantik
            return (noise - lp) * 0.4f * Mathf.Sin(k * Mathf.PI) + tick * (float)(rng.NextDouble() * 2 - 1) * 0.5f;
        });
    }

    static AudioClip MakeIgnite()
    {
        var rng = new System.Random(23);
        float lp = 0f;
        return Make("kompor_whoosh", 0.7f, (t, k) =>
        {
            float noise = (float)(rng.NextDouble() * 2 - 1);
            float cut = Mathf.Lerp(0.04f, 0.5f, Mathf.Sqrt(k));   // nada makin terang
            lp += (noise - lp) * cut;
            float env = Mathf.Clamp01(k * 12f) * Mathf.Pow(1f - k, 1.5f);
            float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(120f, 50f, k) * t) * Mathf.Exp(-k * 8f) * 0.6f;
            return lp * 1.8f * env + thump;
        });
    }

    static AudioClip MakeBoom()
    {
        var rng = new System.Random(51);
        float lp = 0f;
        return Make("kompor_ledakan", 1.2f, (t, k) =>
        {
            float noise = (float)(rng.NextDouble() * 2 - 1);
            lp += (noise - lp) * Mathf.Lerp(0.5f, 0.05f, Mathf.Min(1f, k * 2f));   // gemuruh makin dalam
            float env = Mathf.Exp(-k * 4f);
            float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(90f, 35f, Mathf.Min(1f, k * 2.5f)) * t) * Mathf.Exp(-k * 5f);
            return lp * 1.6f * env + sub * 0.9f + noise * 0.5f * Mathf.Exp(-k * 25f);
        });
    }

    static AudioClip MakeBurn()
    {
        var rng = new System.Random(37);
        float lp = 0f;
        return Make("kompor_hangus", 0.9f, (t, k) =>
        {
            float noise = (float)(rng.NextDouble() * 2 - 1);
            lp += (noise - lp) * 0.2f;
            float crackle = (rng.NextDouble() < 0.012) ? (float)(rng.NextDouble() * 2 - 1) : 0f;   // letupan kecil
            float env = Mathf.Exp(-k * 3.5f);
            float boom = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(160f, 60f, Mathf.Min(1f, k * 3f)) * t) * Mathf.Exp(-k * 9f) * 0.7f;
            return lp * 0.9f * env + crackle * 1.2f * env + boom;
        });
    }
}
