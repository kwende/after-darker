using AfterDarker.Core.Ne;

namespace AfterDarker.Core.Win16;

public sealed partial class Win16Api
{
    /// <summary>Write the tight pixel bounds, including an all-zero RECT for NULLREGION.</summary>
    public ushort GetRgnBox(ushort region, FarPointer16 destination)
    {
        ushort complexity = Drawing.GetRgnBox(region, out var rectangle);
        if (complexity != 0) WriteRectangle(destination, rectangle);
        return complexity;
    }

    /// <summary>Translate the owned geometry without changing any copied DC clip.</summary>
    public ushort OffsetRgn(ushort region, short dx, short dy) => Drawing.OffsetRgn(region, dx, dy);

    /// <summary>GDI #181 (RectInRegionOld) tests the region against a signed RECT.</summary>
    public bool RectInRegion(ushort region, FarPointer16 rectangle) =>
        Drawing.RectInRegion(region, ReadRectangle(rectangle));

    /// <summary>Allocate a region from four signed coordinates.</summary>
    public ushort CreateRectRgn(short left, short top, short right, short bottom) =>
        Drawing.CreateRegion(new(left, top, right, bottom), false);
    /// <summary>Intersect or subtract two rectangular or polygonal regions.</summary>
    public ushort CombineRgn(ushort destination, ushort first, ushort second, ushort mode) =>
        Drawing.CombineRgn(destination, first, second, mode);
    /// <summary>Fill an owned region with the explicit brush.</summary>
    public ushort FillRgn(ushort hdc, ushort region, ushort brush) => Drawing.FillRgn(hdc, region, brush);
    /// <summary>Paint the interior border with the caller's brush and signed thicknesses.</summary>
    public bool FrameRgn(ushort hdc, ushort region, ushort brush, short width, short height) =>
        Drawing.FrameRgn(hdc, region, brush, width, height);

    /// <summary>Read a checked signed RECT and allocate a rectangular region.</summary>
    public ushort CreateRectRgnIndirect(FarPointer16 rectangle) => Drawing.CreateRegion(ReadRectangle(rectangle), false);
    /// <summary>Read a checked signed RECT and allocate an elliptic region.</summary>
    public ushort CreateEllipticRgnIndirect(FarPointer16 rectangle) => Drawing.CreateRegion(ReadRectangle(rectangle), true);
    /// <summary>Copy device-coordinate clipping geometry into a DC, or clear it with handle zero.</summary>
    public ushort SelectClipRgn(ushort hdc, ushort region) => Drawing.SelectClipRgn(hdc, region);
}
