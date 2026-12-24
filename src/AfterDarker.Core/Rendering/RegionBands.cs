using System.Runtime.InteropServices;
using AfterDarker.Core.Win16;

namespace AfterDarker.Core.Rendering;

/// <summary>Assemble disjoint, left-to-right spans in successive horizontal bands.</summary>
/// <remarks>Merge vertically only if the entire band's coverage is unchanged.
/// This keeps every horizontal query within a single band, even around holes.</remarks>
internal sealed class RegionBands
{
    private readonly List<Rectangle16> strips = [];
    private int lastBand;

    internal void Append(ReadOnlySpan<Rectangle16> row)
    {
        if (row.IsEmpty) return;
        if (ExtendsBand(row))
        {
            for (int i = lastBand; i < strips.Count; i++)
                strips[i] = strips[i] with { Bottom = row[0].Bottom };
            return;
        }
        if (strips.Count + row.Length > 65_536)
            throw new NotSupportedException("Exceeded the region rectangle budget.");
        lastBand = strips.Count;
        strips.AddRange(row);
    }

    private bool ExtendsBand(ReadOnlySpan<Rectangle16> row)
    {
        if (strips.Count - lastBand != row.Length || strips[lastBand].Bottom != row[0].Top) return false;
        for (int i = 0; i < row.Length; i++)
            if (strips[lastBand + i].Left != row[i].Left || strips[lastBand + i].Right != row[i].Right) return false;
        return true;
    }

    internal Rectangle16[] ToArray() => strips.ToArray();

    /// <summary>Split vertically at either input's band boundaries, then keep overlaps or gaps.</summary>
    internal static Rectangle16[] Combine(IReadOnlyList<Rectangle16> source, IReadOnlyList<Rectangle16> mask, bool intersect)
    {
        var result = new RegionBands();
        var row = new List<Rectangle16>();
        int first = 0, cut = 0, work = 0;
        short y = source[0].Top;
        while (y < source[^1].Bottom)
        {
            short bottom = source[^1].Bottom;
            int end = BandEnd(source, ref first, y, ref bottom);
            int cutEnd = BandEnd(mask, ref cut, y, ref bottom);
            work += end - first + cutEnd - cut;
            if (work > 1_048_576) throw new NotSupportedException("CombineRgn exceeded the band scan budget.");

            row.Clear();
            int j = cut;
            for (int i = first; i < end; i++)
            {
                short x = source[i].Left, right = source[i].Right;
                while (j < cutEnd && mask[j].Left < right)
                {
                    var interval = mask[j];
                    if (intersect && x < interval.Right)
                        row.Add(new(Math.Max(x, interval.Left), y, Math.Min(right, interval.Right), bottom));
                    if (!intersect && x < interval.Left) row.Add(new(x, y, interval.Left, bottom));
                    x = Math.Max(x, interval.Right);
                    if (x >= right) break; // This cut may still cover a later source interval.
                    j++;
                }
                if (!intersect && x < right) row.Add(new(x, y, right, bottom));
            }
            result.Append(CollectionsMarshal.AsSpan(row));
            y = bottom;
        }
        return result.ToArray();
    }

    // Return an empty interval across a vertical gap. The next boundary always advances y.
    private static int BandEnd(IReadOnlyList<Rectangle16> input, ref int start, short y, ref short bottom)
    {
        while (start < input.Count && input[start].Bottom <= y) start++;
        if (start == input.Count) return start;
        if (input[start].Top > y)
        {
            bottom = Math.Min(bottom, input[start].Top);
            return start;
        }
        bottom = Math.Min(bottom, input[start].Bottom);
        int end = start + 1;
        while (end < input.Count && input[end].Top == input[start].Top) end++;
        return end;
    }
}
