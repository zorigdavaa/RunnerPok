using ZPackage;

/// <summary>Menu sounds, taken from the clips already set on the SoundManager.</summary>
public static class MenuSound
{
    public static void Reward() => Play(x => x.unlock);
    public static void Coin() => Play(x => x.coin);

    static void Play(System.Func<SoundManager, SoundManager.Sound> pick)
    {
        var manager = SoundManager.Instance;
        if (!manager) return;
        var sound = pick(manager);
        if (sound != null && sound.clip) manager.PlaySound(sound);
    }
}
