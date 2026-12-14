namespace AetherDesktop.Core.Personalization;

public readonly record struct GameMode(bool Manual, bool Automatic, bool Fullscreen)
{
    public bool Active => Manual || (Automatic && Fullscreen);
    public Visuals Effective(Visuals style) => Active ? style with { Motion = 0, Paused = true } : style;
}
