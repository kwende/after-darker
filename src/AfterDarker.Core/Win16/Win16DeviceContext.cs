using AfterDarker.Core.Rendering;

namespace AfterDarker.Core.Win16;

/// <summary>Persistent drawing state behind one guest HDC handle.</summary>
/// <remarks>
/// The supported subset uses MM_TEXT coordinates with a window origin and copied region clipping,
/// solid/null pens and brushes. Memory DCs select separately owned color or monochrome bitmaps.
/// Selecting objects or moving the current point changes state without drawing pixels.
/// See docs/win16-implementations.md; this is not a native Windows device context.
/// </remarks>
internal sealed class Win16DeviceContext(PixelSurface? display, bool isMemory = false)
{
    /// <summary>Device inherited at DC creation. Selecting a bitmap changes only the drawing target.</summary>
    public PixelSurface? Display { get; } = display;
    private PixelSurface? selectedSurface = isMemory ? null : display;
    private readonly PixelSurface defaultMonochromePixel = new(1, 1);
    /// <summary>Device-coordinate clip copied from a region; null means the full destination.</summary>
    public RasterClipRegion? Clip { get; set; }
    /// <summary>Draw synchronously with this DC's clip, without attaching clipping state to the bitmap.</summary>
    public T Draw<T>(Func<PixelSurface, T> operation)
    {
        if (IsMonochrome) throw new NotSupportedException("General drawing into monochrome bitmaps is unsupported.");
        return Surface.WithDrawingState(Clip, PaletteEntries, IsMemory ? (ushort)0 : Palette.Handle, operation);
    }
    /// <summary>Copy a decoded DIB without admitting arbitrary color drawing into a mask.</summary>
    public int CopyDib(DecodedBitmap image, short x, short y)
    {
        // DIB indices can run either way. AQUA's mask palette uses zero for white.
        // Validate all decoded colors before the first write, including clipped pixels.
        if (IsMonochrome)
        {
            if (image.SourceBitsPerPixel != 1)
                throw new NotSupportedException("Monochrome StretchDIBits requires a one-bit source.");
            for (int i = 0; i < image.Rgb.Length; i += 3)
            {
                byte level = image.Rgb[i];
                if (level is not (0 or 255) || image.Rgb[i + 1] != level || image.Rgb[i + 2] != level)
                    throw new NotSupportedException("Monochrome StretchDIBits requires black and white pixels.");
            }
        }
        return Surface.WithClip(Clip, target => target.CopyDib(image, x - WindowOrigin.X, y - WindowOrigin.Y));
    }

    /// <summary>A fresh memory DC starts with GDI's one-bit stock bitmap.</summary>
    public bool IsMonochrome { get; private set; } = isMemory;
    /// <summary>Each DC starts at left/top alignment with no current-position update.</summary>
    public TextAlignment16 TextAlignment { get; set; }
    /// <summary>Color used for zero bits when expanding a monochrome blit source.</summary>
    public uint TextColor { get; set; }
    /// <summary>Color used for one bits when expanding a monochrome blit source.</summary>
    public uint BackgroundColor { get; set; } = 0xFFFFFF;
    /// <summary>OPAQUE (2) initially, or TRANSPARENT (1); retained independently of BitBlt.</summary>
    public ushort BackgroundMode { get; set; } = 2;
    /// <summary>Stretching starts at BLACKONWHITE (1). This belongs to the DC across bitmap selections.</summary>
    public ushort StretchBltMode { get; set; } = 1;
    /// <summary>Polygon uses ALTERNATE (1) initially. WINDING (2) counts signed edge crossings.</summary>
    public ushort PolygonFillMode { get; set; } = 1;
    /// <summary>The narrow default-bitmap operation observed before Punch Out selects its owned bitmap.</summary>
    public int DrawRectangle(Rectangle16 rectangle, Win16Pen? pen, uint? brush)
    {
        if (IsMonochrome && selectedSurface is not null)
            throw new NotSupportedException("Rectangle on an owned monochrome bitmap is unsupported.");
        if (selectedSurface is null && (pen?.Color is not (null or 0 or 0xFFFFFF) || brush is not (null or 0 or 0xFFFFFF)))
            throw new NotSupportedException("Default monochrome Rectangle supports black/white objects only.");
        return (selectedSurface ?? defaultMonochromePixel).WithDrawingState(Clip, PaletteEntries,
            IsMemory ? (ushort)0 : Palette.Handle, destination =>
            destination.Rectangle(rectangle, pen?.Color ?? 0, pen?.Width ?? 0, brush, Mix, WindowOrigin));
    }
    /// <summary>True for a guest-created DC which accepts bitmap selection; host display DCs do not.</summary>
    public bool IsMemory { get; } = isMemory;
    /// <summary>Selected bitmap identity, including the default stock placeholder for a memory DC.</summary>
    public ushort SelectedBitmap { get; private set; } = isMemory ? Win16Drawing.DefaultBitmapHandle : (ushort)0;
    /// <summary>Selected owned pixels; default-bitmap access is limited to DrawRectangle.</summary>
    public PixelSurface Surface => selectedSurface ?? throw new NotSupportedException(
        "Select a color bitmap before drawing into a memory DC; default monochrome bitmap rendering is unsupported.");
    /// <summary>Change only bitmap selection; drawing attributes remain owned by this DC.</summary>
    public void SelectBitmap(ushort handle, PixelSurface? bitmapSurface, bool monochrome)
    {
        SelectedBitmap = handle;
        selectedSurface = bitmapSurface;
        IsMonochrome = monochrome;
    }
    /// <summary>Logical coordinate mapped to device pixel (0,0) in the supported MM_TEXT mode.</summary>
    public Point16 WindowOrigin { get; set; } = new(0, 0);
    /// <summary>Boolean combination used by pen strokes and filled shapes, initially ordinary copy.</summary>
    public RasterMix Mix { get; set; } = RasterMix.CopyPen;
    /// <summary>Guest handle of the selected pen; a selected owned pen cannot be deleted.</summary>
    public ushort SelectedPen { get; set; } = Win16Drawing.BlackPenHandle;
    /// <summary>Each DC starts with the stock palette, independent of its source DC or selected bitmap.</summary>
    public (ushort Handle, bool ForceBackground) Palette { get; set; } = (Win16Drawing.DefaultPaletteHandle, false);
    /// <summary>Live entries of the selected logical palette. Memory bitmaps keep resolved RGB only.</summary>
    public ReadOnlyMemory<PaletteEntry16> PaletteEntries { get; set; } = Win16Drawing.DefaultEntries;
    /// <summary>Brush selection is independent of the pen; a new DC begins with the stock white brush.</summary>
    public ushort SelectedBrush { get; set; } = Win16Drawing.WhiteBrushHandle;
    /// <summary>Current horizontal coordinate used as the next LineTo starting point.</summary>
    public short CurrentX { get; set; }
    /// <summary>Current vertical coordinate used as the next LineTo starting point.</summary>
    public short CurrentY { get; set; }
}
