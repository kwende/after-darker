using AfterDarker.Core.Ne;

namespace AfterDarker.Core.Win16;

/// <summary>
/// Start here to read the Windows implementations. Each method receives ordinary
/// C# arguments and returns an ordinary value. No opcodes, stack frames, import
/// ordinals, register writes, NE parsing, or tutorial logic belong in this class.
///
/// One instance per emulated process: heaps, handles, and clocks must not leak
/// between guests. Win16ApiState holds that state and the host's chosen inputs.
/// These methods implement only the documented subset, not all of Windows.
/// </summary>
public sealed partial class Win16Api(Win16ApiState state)
{
    /// <summary>Shared by images in one guest. Each session has independent Windows state.</summary>
    public Win16ApiState State { get; } = state;

    /// <summary>Copy the mapped image's guest path and return the character count excluding the NUL.</summary>
    /// <remarks>Our paths are ASCII. Reserve one byte of the caller's capacity for the terminator.
    /// The module can query itself before it is visible to LoadLibrary. See docs/win16-implementations.md.</remarks>
    public ushort GetModuleFileName(ushort instance, FarPointer16 destination, short capacity)
    {
        if (capacity <= 0 || State.ResourcesFor(instance)?.GuestPath is not { } path) return 0;
        int length = Math.Min(path.Length, capacity - 1);
        byte[] result = new byte[length + 1];
        System.Text.Encoding.ASCII.GetBytes(path.AsSpan(0, length), result);
        State.Memory.Write(destination, result);
        return (ushort)length;
    }

    /// <summary>Read the configured file setting or fall back to the caller's default.</summary>
    /// <remarks>Validate the guest strings without opening any host path.
    /// See docs/win16-implementations.md for the Win16 truncation result.</remarks>
    public ushort GetPrivateProfileString(FarPointer16 section, FarPointer16 key, FarPointer16 defaultValue,
        FarPointer16 destination, short capacity, FarPointer16 fileName)
    {
        if (capacity <= 0) return 0;
        if (section == default || key == default)
            throw new NotSupportedException("Private profile enumeration is not supported.");

        Span<byte> bytes = stackalloc byte[GuestStringCapacity];
        string group = ReadGuestName(section, "Profile section");
        string name = ReadGuestName(key, "Profile key");
        string file = ReadGuestName(fileName, "Profile filename");
        // Snapshot the value before writing, including when the buffers overlap.
        int length = State.InputFile is { } input && input.Matches(file, group, name)
            ? System.Text.Encoding.ASCII.GetBytes(input.GuestPath, bytes)
            : defaultValue == default ? 0 : ReadGuestString(defaultValue, "Profile default", bytes);
        int copied = Math.Min(length, capacity - 1);
        bytes[copied] = 0;
        State.Memory.Write(destination, bytes[..(copied + 1)].ToArray());
        // The Windows 3.0 SDK specifies nSize on truncation of a single value.
        return (ushort)Math.Min(length, capacity);
    }

    private const int GuestStringCapacity = 255;

    private string ReadGuestName(FarPointer16 name, string field)
    {
        Span<byte> bytes = stackalloc byte[GuestStringCapacity];
        int length = ReadGuestString(name, field, bytes);
        return System.Text.Encoding.Latin1.GetString(bytes[..length]);
    }

    /// <summary>Read a bounded NUL-terminated byte string without wrapping its segment offset.</summary>
    private int ReadGuestString(FarPointer16 source, string field, Span<byte> bytes)
    {
        if (source.Selector == 0) throw new InvalidDataException($"{field} requires a non-null selector.");
        for (int i = 0; i < bytes.Length && source.Offset + i < 65536; i++)
        {
            byte value = State.Memory.Read(new(source.Selector, (ushort)(source.Offset + i)), 1)[0];
            if (value == 0) return i;
            bytes[i] = value;
        }
        throw new InvalidDataException($"{field} is not terminated within the supported guest bounds.");
    }

    /// <summary>The guest has no input queue. Neither down nor pressed-since-last-poll is set.</summary>
    /// <remarks>The host retains exclusive responsibility for handling real input and exiting playback.</remarks>
    public ushort GetAsyncKeyState(short virtualKey) => 0;
    /// <summary>Borrow a common display context for the guest screen (NULL HWND).</summary>
    public ushort GetDC(ushort hwnd) => Drawing.GetDC(hwnd);
    /// <summary>Release a common context acquired by GetDC for the same target.</summary>
    public bool ReleaseDC(ushort hwnd, ushort hdc) => Drawing.ReleaseDC(hwnd, hdc);
    /// <summary>Query a Win16 display capability using a signed device index.</summary>
    public short GetDeviceCaps(ushort hdc, short index) => Drawing.GetDeviceCaps(hdc, index);
    /// <summary>Return the DC's logical origin as a packed signed Y:X coordinate pair.</summary>
    public uint GetWindowOrg(ushort hdc) => Drawing.GetWindowOrg(hdc);
    /// <summary>Choose the logical coordinate at device pixel zero, returning the previous packed origin.</summary>
    public uint SetWindowOrg(ushort hdc, short horizontal, short vertical) => Drawing.SetWindowOrg(hdc, horizontal, vertical);
    /// <summary>Choose how pen/brush colors combine with existing pixels, returning the previous ROP2 mode.</summary>
    public ushort SetROP2(ushort hdc, ushort mode) => Drawing.SetROP2(hdc, mode);

    /// <summary>Create a supported solid pen; color is a Win16 COLORREF, not an ARGB pixel.</summary>
    public ushort CreatePen(short style, short width, uint color) => Drawing.CreatePen(style, width, color);
    /// <summary>Create an owned solid brush from an RGB or PALETTERGB COLORREF.</summary>
    public ushort CreateSolidBrush(uint color) => Drawing.CreateSolidBrush(color);
    /// <summary>Select a pen or brush, returning the previous handle of the same kind.</summary>
    public ushort SelectObject(ushort hdc, ushort handle) => Drawing.SelectObject(hdc, handle);
    /// <summary>Draw with the selected pen and brush; all four coordinates are signed Win16 words.</summary>
    public bool Ellipse(ushort hdc, short left, short top, short right, short bottom) =>
        Drawing.Ellipse(hdc, new(left, top, right, bottom));
    /// <summary>Fill the counterclockwise sector between two radial points.</summary>
    public bool Pie(ushort hdc, Rectangle16 bounds, Point16 start, Point16 end) =>
        Drawing.Pie(hdc, bounds, start, end);
    /// <summary>Fill/outline a rectangle with the selected objects, preserving the current point.</summary>
    public bool Rectangle(ushort hdc, short left, short top, short right, short bottom) =>
        Drawing.Rectangle(hdc, new(left, top, right, bottom));
    /// <summary>Delete an owned GDI object, including a logical palette. Stock objects remain host-owned.</summary>
    public bool DeleteObject(ushort handle) => Drawing.DeleteObject(handle);
    /// <summary>Move the HDC current point; return its previous coordinates packed as Y:X.</summary>
    public uint MoveTo(ushort hdc, short x, short y) => Drawing.MoveTo(hdc, x, y);
    /// <summary>Draw a line with the selected pen and advance the HDC current point.</summary>
    public bool LineTo(ushort hdc, short x, short y) => Drawing.LineTo(hdc, x, y);

    /// <summary>Return the Windows version configured by the host.</summary>
    public uint GetVersion() => State.WindowsVersion;

    /// <summary>KERNEL #132 returns the guest's Windows configuration, zero-extended to DX:AX.</summary>
    public uint GetWinFlags() => State.WindowsFlags;

    /// <summary>Write the signed corners verbatim into guest memory; Win16's return type is void.</summary>
    public void SetRect(FarPointer16 destination, short left, short top, short right, short bottom)
        => State.Memory.Write(destination, new Rectangle16(left, top, right, bottom).Encode());

    /// <summary>Return a permanent guest brush, pen or default palette without consuming an owned-object slot.</summary>
    public ushort GetStockObject(short index) => index switch
    {
        Win16Drawing.DefaultPaletteIndex => Win16Drawing.DefaultPaletteHandle,
        Win16Drawing.BlackBrushIndex => Win16Drawing.BlackBrushHandle,
        Win16Drawing.WhiteBrushIndex => Win16Drawing.WhiteBrushHandle,
        Win16Drawing.BlackPenIndex => Win16Drawing.BlackPenHandle,
        Win16Drawing.WhitePenIndex => Win16Drawing.WhitePenHandle,
        Win16Drawing.NullPenIndex => Win16Drawing.NullPenHandle,
        Win16Drawing.NullBrushIndex => Win16Drawing.NullBrushHandle,
        _ => throw new NotSupportedException($"Unsupported stock object {index}.")
    };

    /// <summary>Test a signed point against a guest RECT, including left/top and excluding right/bottom.</summary>
    /// <remarks>Empty or inverted rectangles contain no point. This reads checked guest memory without changing it.</remarks>
    public bool PtInRect(FarPointer16 rectangleAddress, Point16 point)
    {
        Rectangle16 rectangle = Rectangle16.Decode(State.Memory.Read(rectangleAddress, Rectangle16.ByteCount));
        return point.X >= rectangle.Left && point.X < rectangle.Right &&
            point.Y >= rectangle.Top && point.Y < rectangle.Bottom;
    }

    /// <summary>Read a guest RECT and fill it with an explicit solid brush, preserving selected objects.</summary>
    public short FillRect(ushort hdc, FarPointer16 rectangle, ushort brush)
    {
        return Drawing.FillRect(hdc, ReadRectangle(rectangle), brush);
    }

    /// <summary>Read a guest RECT and paint its inside border using the explicit solid brush.</summary>
    public short FrameRect(ushort hdc, FarPointer16 rectangle, ushort brush) => Drawing.FrameRect(hdc, ReadRectangle(rectangle), brush);
    /// <summary>Write one logical pixel directly, returning its RGB COLORREF or CLR_INVALID.</summary>
    public uint SetPixel(ushort hdc, short horizontal, short vertical, uint color) => Drawing.SetPixel(hdc, horizontal, vertical, color);
    /// <summary>Copy a source DC region with its explicit raster operation; selected objects and ROP2 are unaffected.</summary>
    public bool BitBlt(ushort destinationHdc, short destinationX, short destinationY, short width, short height,
        ushort sourceHdc, short sourceX, short sourceY, uint rasterOperation) =>
        Drawing.BitBlt(destinationHdc, destinationX, destinationY, width, height, sourceHdc, sourceX, sourceY, rasterOperation);

    /// <summary>Invert RGB bits. Inverting the same pixels twice restores them; Win16 returns void.</summary>
    public void InvertRect(ushort hdc, FarPointer16 rectangle)
        => Drawing.Paint(hdc, Rectangle16.Decode(State.Memory.Read(rectangle, Rectangle16.ByteCount)), invert: true);

    private Win16Drawing Drawing => State.Drawing ?? throw new NotSupportedException("No drawing surface was supplied.");

    /// <summary>
    /// Validate the loader's reservation, publish the local heap and take the initial DGROUP lock.
    /// Memory is already mapped; this call establishes ownership, not an OS allocation.
    /// </summary>
    public bool LocalInit(ushort dataSelector, ushort start, ushort bytes)
    {
        // Supported DLLs request LocalInit(DS, 0, heapBytes). The loader has
        // already allocated a zero-filled tail after the data segment's static
        // storage. A successful reply is justified only for that exact request.
        LocalHeapReservation? reserved = State.ReservationFor(dataSelector);
        if (reserved is null || State.LocalHeapFor(dataSelector) is not null || start != 0 ||
            bytes == 0 || bytes != reserved.Length)
            throw new NotSupportedException("LocalInit request does not match the prepared data-segment heap reservation.");
        if (State.Memory.Read(reserved.Start, bytes).Any(b => b != 0))
            throw new InvalidOperationException("LocalInit reservation is not zero-filled.");

        // Tutorial 06 can exercise the DLL's own failure path without changing
        // guest machine code. A failed initialization publishes no usable heap.
        if (!State.LocalInitSucceeds) return false;
        State.InitializeHeap(reserved);
        return true;
    }

    /// <summary>Take an additional lock on an initialized DGROUP. Return its selector or zero on failure.</summary>
    public ushort LockSegment(ushort dataSelector, ushort segment) =>
        State.LockDataSegment(ResolveSegment(dataSelector, segment));

    /// <summary>Release a segment lock. False means the final lock was released.</summary>
    /// <remarks>The loader keeps the segment mapped regardless of its lock count.</remarks>
    public bool UnlockSegment(ushort dataSelector, ushort segment) =>
        State.UnlockDataSegment(ResolveSegment(dataSelector, segment));

    // Win16 LockData/UnlockData pass FFFFh for the calling image's current DS.
    private static ushort ResolveSegment(ushort dataSelector, ushort segment) =>
        segment == ushort.MaxValue ? dataSelector : segment;

    /// <summary>Allocate from the heap selected by caller DS; return a Win16 handle or zero for exhaustion.</summary>
    public ushort LocalAlloc(ushort dataSelector, LocalMemoryFlags flags, ushort bytes)
        => GetLocalHeap(dataSelector).Allocate(flags, bytes);

    /// <summary>Resolve a local handle. AX is the near offset; DX carries the owning selector for Win16 compatibility.</summary>
    public FarPointer16 LocalLock(ushort dataSelector, ushort handle)
        => new(dataSelector, GetLocalHeap(dataSelector).Lock(handle));

    /// <summary>Release a movable lock; a zero result after the last lock is normal.</summary>
    public ushort LocalUnlock(ushort dataSelector, ushort handle) => GetLocalHeap(dataSelector).Unlock(handle);

    /// <summary>Return an allocation to the guest free list. The underlying mapped segment remains alive.</summary>
    public ushort LocalFree(ushort dataSelector, ushort handle) => GetLocalHeap(dataSelector).Free(handle);

    private Win16LocalHeap GetLocalHeap(ushort dataSelector)
    {
        if (State.ReservationFor(dataSelector) is null)
            throw new NotSupportedException($"No local heap belongs to caller DS={dataSelector:X4}.");
        Win16LocalHeap heap = State.LocalHeapFor(dataSelector) ??
            throw new InvalidOperationException("LocalInit has not established a local heap.");
        heap.RequireOwner(dataSelector);
        return heap;
    }

    /// <summary>Allocate a fixed or movable block of consecutive selectors for a DWORD byte count.</summary>
    public ushort GlobalAlloc(GlobalMemoryFlags flags, uint bytes, ushort callerCodeSelector = 0) =>
        State.Blocks.Allocate(flags, bytes, callerCodeSelector);

    /// <summary>Grow a movable block in place without changing its owner. Failure leaves the original allocation live.</summary>
    public ushort GlobalReAlloc(ushort handle, uint bytes, GlobalMemoryFlags flags) =>
        State.Blocks.Grow(handle, bytes, flags);

    /// <summary>KERNEL #20. Return the block length as a DWORD, or zero for an invalid handle.</summary>
    public uint GlobalSize(ushort handle) => State.Blocks.Size(handle);

    /// <summary>Release a guest-owned allocation. Failure returns the original handle.</summary>
    public ushort GlobalFree(ushort handle) => State.Blocks.Free(handle);

    /// <summary>Return the queried selector in the high word and its owning heap handle in the low word, or zero.</summary>
    public uint GlobalHandle(ushort selector)
    {
        ushort handle = State.Blocks.HandleFor(selector);
        return handle == 0 ? 0u : ((uint)selector << 16) | handle;
    }

    /// <summary>Hold a guest-owned block until GlobalUnWire.</summary>
    public FarPointer16 GlobalWire(ushort handle) => State.Blocks.Wire(handle);

    /// <summary>Release an explicit wire, returning true on the final release.</summary>
    public bool GlobalUnWire(ushort handle) => State.Blocks.Unwire(handle);

    /// <summary>Resolve a handle, taking a counted borrow only for resident host blocks.</summary>
    public FarPointer16 GlobalLock(ushort handle) => State.Blocks.Lock(handle);

    /// <summary>Release a resident borrow. Nondiscardable heap allocations return zero.</summary>
    public ushort GlobalUnlock(ushort handle) => State.Blocks.Unlock(handle);

    /// <summary>Return the guest address of our explicitly supplied empty environment.</summary>
    public FarPointer16 GetDOSEnvironment()
    {
        FarPointer16 address = State.Environment
            ?? throw new NotSupportedException("No guest DOS environment was supplied.");
        // Two NUL bytes describe an empty list of environment strings. This
        // address must be backed by memory: the guest reads through it directly.
        if (!State.Memory.Read(address, 2).SequenceEqual(new byte[2]))
            throw new NotSupportedException("Only a double-NUL empty DOS environment is supported.");
        return address;
    }

    /// <summary>Return the configured guest clock, deterministic or live.</summary>
    public uint GetTickCount()
    {
        uint result = State.Clock.GetTickCount();
        State.LastReturnedTick = result; // Observe the actual reply without reading/advancing time again.
        return result;
    }
}
