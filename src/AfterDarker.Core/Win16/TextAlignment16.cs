using AfterDarker.Core.Rendering;

namespace AfterDarker.Core.Win16;

/// <summary>Win16 TA_* is three independent fields. The zero value is left, top, no update.</summary>
/// <remarks>See docs/win16-implementations.md#text-layout. Keep full-width math until raster clipping.</remarks>
internal readonly record struct TextAlignment16(ushort Flags)
{
    private const int HorizontalMask = 6, Right = 2, Center = 6;
    private const int VerticalMask = 24, Bottom = 8, Baseline = 24;
    private const int Update = 1;

    public bool IsValid => (Flags & ~(HorizontalMask | VerticalMask | Update)) == 0 &&
        (Flags & HorizontalMask) is 0 or Right or Center &&
        (Flags & VerticalMask) is 0 or Bottom or Baseline;

    public bool UseCurrentPosition => (Flags & Update) != 0;

    public (int Left, int Top) TopLeft(int x, int y, int width)
    {
        int horizontal = (Flags & HorizontalMask) switch { Right => width, Center => width / 2, _ => 0 };
        int vertical = (Flags & VerticalMask) switch
        {
            Bottom => StatusFont.Height,
            Baseline => StatusFont.Baseline,
            _ => 0
        };
        return (x - horizontal, y - vertical);
    }

    // TA_UPDATECP advances to the opposite edge. Centering leaves the anchor fixed.
    public int Advance(int width) => (Flags & HorizontalMask) switch { Right => -width, Center => 0, _ => width };
}
