using AfterDarker.Core.Rendering;

namespace AfterDarker.Core.Win16;

public sealed partial class Win16Drawing
{
    private const ushort FirstRegion = 0x700, RegionCapacity = 256;
    private readonly Dictionary<ushort, RasterClipRegion> regions = [];
    private const ushort HostRegion = FirstRegion + RegionCapacity;
    private RasterClipRegion? drawingArea;

    /// <summary>The host owns this region throughout the session. Only guest handles can be mutated or freed.</summary>
    public ushort RegisterDrawingArea(ushort hdc)
    {
        if (drawingArea is not null) throw new InvalidOperationException("Drawing area already registered.");
        var surface = RequireDeviceContext(hdc).Surface;
        drawingArea = new(new(0, 0, (short)surface.Width, (short)surface.Height), false);
        return HostRegion;
    }

    private RasterClipRegion? ReadRegion(ushort handle) =>
        handle == HostRegion ? drawingArea : regions.GetValueOrDefault(handle);

    /// <summary>Owned region handles; a copied DC clip is not a live region handle.</summary>
    public int LiveRegionCount => regions.Count;
    /// <summary>Maximum concurrent owned regions.</summary>
    public int PeakRegionCount { get; private set; }

    /// <summary>Create bounded immutable region geometry, independent of any bitmap or DC.</summary>
    public ushort CreateRegion(Rectangle16 rectangle, bool elliptic) => RegisterRegion(new(rectangle, elliptic));

    /// <summary>Build full logical coverage, including points outside the current display.</summary>
    public ushort CreatePolygonRgn(IReadOnlyList<Point16> points, short fillMode)
    {
        if (points.Count < 2 || fillMode is not (1 or 2)) return 0;
        return RegisterRegion(RasterClipRegion.FromPolygon(points, winding: fillMode == 2));
    }

    /// <summary>Return ERROR, NULLREGION, SIMPLEREGION or COMPLEXREGION and its pixel extents.</summary>
    public ushort GetRgnBox(ushort region, out Rectangle16 bounds)
    {
        bounds = default;
        if (ReadRegion(region) is not { } geometry) return 0;
        if (!geometry.IsEmpty) bounds = geometry.Bounds;
        return geometry.Complexity;
    }

    /// <summary>Replace the handle's geometry atomically, preserving copies selected into DCs.</summary>
    public ushort OffsetRgn(ushort region, short dx, short dy)
    {
        if (!regions.TryGetValue(region, out var geometry)) return 0;
        var moved = geometry.Offset(dx, dy);
        if (moved is null) return 0;
        regions[region] = moved;
        return moved.Complexity;
    }

    /// <summary>Test actual coverage. A rectangle can lie entirely inside a hole in the region.</summary>
    public bool RectInRegion(ushort region, Rectangle16 rectangle) =>
        ReadRegion(region)?.Intersects(rectangle) ?? false;

    private ushort RegisterRegion(RasterClipRegion geometry)
    {
        for (ushort handle = FirstRegion; handle < FirstRegion + RegionCapacity; handle++)
        {
            if (!regions.TryAdd(handle, geometry)) continue;
            PeakRegionCount = Math.Max(PeakRegionCount, regions.Count);
            return handle;
        }
        throw new InvalidOperationException("Guest region capacity exhausted (256 objects).");
    }

    /// <summary>Copy region geometry into the DC; zero removes its explicit clip.</summary>
    /// <returns>NULLREGION (1), SIMPLEREGION (2), COMPLEXREGION (3), or ERROR (0).</returns>
    public ushort SelectClipRgn(ushort hdc, ushort region)
    {
        Win16DeviceContext context = RequireDeviceContext(hdc);
        if (region == 0) { context.Clip = null; return 2; }
        if (ReadRegion(region) is not { } geometry) return 0;
        context.Clip = geometry with { };
        return geometry.Complexity;
    }

    /// <summary>RGN_AND and RGN_DIFF read both inputs before replacing even an aliased destination.</summary>
    public ushort CombineRgn(ushort destination, ushort first, ushort second, ushort mode)
    {
        if (mode is not (1 or 4)) throw new NotSupportedException($"Unsupported CombineRgn mode {mode}.");
        if (!regions.ContainsKey(destination) || ReadRegion(first) is not { } source ||
            ReadRegion(second) is not { } removed) return 0;
        var result = source.Combine(removed, intersect: mode == 1);
        regions[destination] = result;
        return result.Complexity;
    }

    /// <summary>Paint each component through normal DC clipping and brush resolution.</summary>
    public ushort FillRgn(ushort hdc, ushort region, ushort brush)
    {
        if (ReadRegion(region) is not { } geometry) return 0;
        if (geometry.Elliptic)
        {
            PaintRegion("FillRgn", hdc, geometry, brush, 0, 0);
            return 1;
        }
        if (geometry.Strips is { } strips)
        {
            foreach (var rectangle in strips) FillRect(hdc, rectangle, brush);
        }
        else if (!geometry.IsEmpty) FillRect(hdc, geometry.Bounds, brush);
        return 1;
    }

    /// <summary>Draw a bounded inside frame with independent horizontal and vertical thickness.</summary>
    public bool FrameRgn(ushort hdc, ushort region, ushort brush, short width, short height)
    {
        if (width <= 0 || height <= 0 || ReadRegion(region) is not { } geometry) return false;
        if (width > 256 || height > 256) throw new NotSupportedException("FrameRgn thickness exceeds 256 pixels.");
        PaintRegion("FrameRgn", hdc, geometry, brush, width, height);
        return true;
    }

    private void PaintRegion(string name, ushort hdc, RasterClipRegion geometry, ushort brush, int dx, int dy)
    {
        Win16DeviceContext context = RequireDeviceContext(hdc);
        int changed = brush == NullBrushHandle ? 0 : context.Draw(surface =>
            surface.PaintRegion(geometry, ResolveBrushColor(brush), context.WindowOrigin, dx, dy));
        RecordOperation(name, hdc, geometry.Bounds, changed);
    }
}
