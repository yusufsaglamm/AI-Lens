namespace AILens.Core.Capture;

/// <summary>
/// Rectangular region of the virtual screen, in physical pixels.
/// Top-left of the primary monitor is always <c>(0,0)</c>.
/// </summary>
public readonly record struct ScreenRegion(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;
    public int Bottom => Y + Height;
}
