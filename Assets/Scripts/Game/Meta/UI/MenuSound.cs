using ZPackage;

/// <summary>Menu sounds, taken from the clips already set on the SoundManager.</summary>
public static class MenuSound
{
    public static void Reward() => Play(x => x.unlock);
    public static void Coin() => Play(x => x.coin);
    public static void Win() => Play(x => x.win);

    /// <summary>One step of a number counting up; share runs from 0 to 1 and raises the pitch.</summary>
    public static void Count(float share)
    {
        if (SoundManager.Instance) SoundManager.Instance.Play(SoundManager.Instance.tick, 0.35f, 1f + 0.5f * share, 0.06f);
    }

    static void Play(System.Func<SoundManager, SoundManager.Sound> pick)
    {
        var manager = SoundManager.Instance;
        if (!manager) return;
        var sound = pick(manager);
        if (sound != null && sound.clip) manager.PlaySound(sound);
    }
}
