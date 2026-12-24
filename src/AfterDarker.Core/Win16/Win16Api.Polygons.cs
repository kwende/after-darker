using System.Buffers.Binary;
using AfterDarker.Core.Ne;

namespace AfterDarker.Core.Win16;

public sealed partial class Win16Api
{
    /// <summary>Select ALTERNATE or WINDING on this DC and return its previous fill mode.</summary>
    public ushort SetPolyFillMode(ushort hdc, short mode) => Drawing.SetPolyFillMode(hdc, mode);

    /// <summary>Read a bounded array of signed POINT16 values before any drawing side effect.</summary>
    public bool Polygon(ushort hdc, FarPointer16 vertices, short count)
    {
        if (count < 2) return false;
        return Drawing.Polygon(hdc, ReadPoints(vertices, count));
    }

    /// <summary>Read an open sequence of signed points, preserving the DC's current position.</summary>
    public bool Polyline(ushort hdc, FarPointer16 vertices, short count) =>
        count >= 2 && Drawing.Polyline(hdc, ReadPoints(vertices, count));

    /// <summary>GDI #63 copies the caller's POINTs before its stack frame can be reused.</summary>
    public ushort CreatePolygonRgn(FarPointer16 vertices, short count, short fillMode)
    {
        if (count < 2 || fillMode is not (1 or 2)) return 0;
        return Drawing.CreatePolygonRgn(ReadPoints(vertices, count), fillMode);
    }

    /// <summary>Convert the full array in place under the supported unit-scale MM_TEXT mapping.</summary>
    public bool LPtoDP(ushort hdc, FarPointer16 vertices, short count)
    {
        if (count <= 0) return false;
        var points = ReadPoints(vertices, count);
        var origin = Drawing.WindowOrigin(hdc);
        var output = new byte[count * 4];
        for (int i = 0; i < points.Length; i++)
        {
            int x = points[i].X - origin.X, y = points[i].Y - origin.Y;
            if (x is < short.MinValue or > short.MaxValue || y is < short.MinValue or > short.MaxValue)
                return false;
            BinaryPrimitives.WriteInt16LittleEndian(output.AsSpan(i * 4), (short)x);
            BinaryPrimitives.WriteInt16LittleEndian(output.AsSpan(i * 4 + 2), (short)y);
        }
        State.Memory.Write(vertices, output);
        return true;
    }

    private Point16[] ReadPoints(FarPointer16 vertices, short count)
    {
        if (count > 256) throw new NotSupportedException("POINT arrays are limited to 256 entries.");
        byte[] bytes = State.Memory.Read(vertices, count * 4);
        var points = new Point16[count];
        for (int index = 0; index < count; index++)
            points[index] = new(BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(index * 4)),
                BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(index * 4 + 2)));
        return points;
    }
}
