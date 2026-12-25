namespace AfterDarker.Core.Rendering;

public sealed partial class PixelSurface
{
    // BITMAP16 rows are top-down and WORD-aligned. Unlike a DIB there is no header or color table.
    internal static int BitmapStride(int width, int depth) => ((width * depth + 15) / 16) * 2;

    /// <summary>Pack a prefix of the surface as BGR triples or high-bit-first mask bits. Padding reads as zero.</summary>
    internal byte[] ExportBitmapBits(bool monochrome, int length)
    {
        byte[] packed = new byte[length];
        int stride = BitmapStride(Width, monochrome ? 1 : 24);
        for (int row = 0, rgb = 0; row < length; row += stride)
        {
            for (int x = 0; x < Width; x++, rgb += 3)
            {
                if (monochrome)
                {
                    int index = row + x / 8;
                    if (index >= length) return packed;
                    if ((pixels[rgb] | pixels[rgb + 1] | pixels[rgb + 2]) != 0)
                        packed[index] |= (byte)(0x80 >> (x % 8));
                }
                else
                {
                    int index = row + x * 3;
                    for (int channel = 0; channel < 3 && index + channel < length; channel++)
                        packed[index + channel] = pixels[rgb + 2 - channel];
                }
            }
        }
        return packed;
    }

    /// <summary>Replace the specified bytes only, even if the prefix ends inside a pixel. Ignore padding.</summary>
    internal void ImportBitmapBits(bool monochrome, ReadOnlySpan<byte> packed)
    {
        int stride = BitmapStride(Width, monochrome ? 1 : 24);
        bool changed = false;
        for (int row = 0, rgb = 0; row < packed.Length; row += stride)
        {
            for (int x = 0; x < Width; x++, rgb += 3)
            {
                if (monochrome)
                {
                    int index = row + x / 8;
                    if (index >= packed.Length) break;
                    byte value = (packed[index] & (0x80 >> (x % 8))) != 0 ? (byte)255 : (byte)0;
                    for (int channel = 0; channel < 3; channel++)
                        Replace(rgb + channel, value);
                }
                else
                {
                    int index = row + x * 3;
                    for (int channel = 0; channel < 3 && index + channel < packed.Length; channel++)
                        Replace(rgb + 2 - channel, packed[index + channel]);
                }
            }
        }
        if (changed && Revision < long.MaxValue) Revision++;

        void Replace(int index, byte value)
        {
            changed |= pixels[index] != value;
            pixels[index] = value;
        }
    }
}
