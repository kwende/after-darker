using AfterDarker.Core.Ne;

namespace AfterDarker.Core.Win16;

public sealed partial class Win16Api
{
    private const ushort InputHandle = 5, FileError = ushort.MaxValue;

    /// <summary>The guest has no USER windows. Only the absent dialog query has been observed.</summary>
    public bool IsWindow(ushort window) => window == 0 ? false :
        throw new NotSupportedException($"IsWindow for unknown HWND {window:X4}.");

    /// <summary>OF_READ on a single verified input. The guest never initiates host filesystem operations.</summary>
    public ushort OpenFile(FarPointer16 path, FarPointer16 info, ushort mode)
    {
        if (mode != 0) throw new NotSupportedException($"OpenFile mode {mode:X4}.");
        string name = ReadGuestName(path, "OpenFile path");
        // Watcom win16.h OFSTRUCT has an eight-byte prefix followed by 128 path bytes.
        byte[] record = new byte[136];
        record[0] = (byte)record.Length;
        if (State.InputFile is not { } input || !input.GuestPath.Equals(name, StringComparison.OrdinalIgnoreCase)
            || State.HasOpenFile)
        {
            record[2] = State.HasOpenFile ? (byte)4 : (byte)2;
            State.Memory.Write(info, record);
            return FileError;
        }
        record[1] = 1;
        System.Text.Encoding.ASCII.GetBytes(input.GuestPath, record.AsSpan(8));
        State.Memory.Write(info, record);
        State.InputPosition = 0;
        return InputHandle;
    }

    /// <summary>Copy at most the remaining bytes into a single guest segment, committing the cursor last.</summary>
    public ushort ReadFile(ushort handle, FarPointer16 destination, ushort count)
    {
        if (handle != InputHandle || State.InputPosition is not int position) return FileError;
        ReadOnlySpan<byte> bytes = State.InputFile!.Contents.Span;
        int copied = Math.Min(count, bytes.Length - position);
        if (copied <= 0) return 0;
        State.Memory.Write(destination, bytes.Slice(position, copied).ToArray());
        State.InputPosition = position + copied;
        return (ushort)copied;
    }

    /// <summary>_llseek takes a signed LONG displacement and returns a LONG absolute position or -1.</summary>
    public uint SeekFile(ushort handle, int distance, short origin)
    {
        if (handle != InputHandle || State.InputPosition is not int position) return uint.MaxValue;
        long start = origin switch { 0 => 0, 1 => position, 2 => State.InputFile!.Contents.Length, _ => -1 };
        long target = start + distance;
        if (start < 0 || target is < 0 or > int.MaxValue) return uint.MaxValue;
        State.InputPosition = (int)target;
        return (uint)target;
    }

    /// <summary>Release the single input handle. A second close fails.</summary>
    public ushort CloseFile(ushort handle)
    {
        if (handle != InputHandle || !State.HasOpenFile) return FileError;
        State.InputPosition = null;
        return 0;
    }
}
