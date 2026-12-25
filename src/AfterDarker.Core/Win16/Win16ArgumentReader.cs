using AfterDarker.Core.Ne;

namespace AfterDarker.Core.Win16;

/// <summary>Turns convention-ordered words into typed C# arguments without accessing the CPU.</summary>
/// <remarks>
/// Parameters arrive in source order. A two-word value arrives high first after reversing
/// Pascal pushes, low first when reading a C stack upwards. See docs/runtime-code-map.md.
/// </remarks>
internal sealed class Win16ArgumentReader(IReadOnlyList<ushort> words, Win16CallingConvention convention)
{
    private int nextWordIndex;

    /// <summary>Read a handle, flag, or unsigned 16-bit value.</summary>
    public ushort ReadWord() => words[nextWordIndex++];

    /// <summary>Interpret the next word as a signed coordinate or integer without changing its bits.</summary>
    public short ReadSignedWord() => unchecked((short)ReadWord());

    private (ushort High, ushort Low) ReadPair()
    {
        ushort first = ReadWord(), second = ReadWord();
        return convention == Win16CallingConvention.Cdecl ? (second, first) : (first, second);
    }

    /// <summary>Combine selector and offset words into a guest address, never a native pointer.</summary>
    public FarPointer16 ReadFarPointer()
    {
        var (selector, offset) = ReadPair();
        return new FarPointer16(selector, offset);
    }

    /// <summary>Combine high and low words into one 32-bit value such as COLORREF.</summary>
    public uint ReadDoubleWord()
    {
        var (highWord, lowWord) = ReadPair();
        return ((uint)highWord << 16) | lowWord;
    }

    /// <summary>Read a by-value POINT with X in its low word and Y in its high word.</summary>
    public Point16 ReadPoint()
    {
        var (y, x) = ReadPair();
        return new Point16(unchecked((short)x), unchecked((short)y));
    }
}
