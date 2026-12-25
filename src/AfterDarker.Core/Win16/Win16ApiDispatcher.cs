using AfterDarker.Core.Ne;
using AfterDarker.Core.AfterDark;

namespace AfterDarker.Core.Win16;

/// <summary>Adapts decoded argument words to named Windows methods and packs their results.</summary>
/// <remarks>
/// Import metadata lives in Win16Imports; behavior lives in Win16Api and its state objects.
/// No register mutation, stack cleanup, or instruction execution belongs here.
/// See docs/win16-implementations.md for this division of responsibilities.
/// </remarks>
public static class Win16ApiDispatcher
{
    /// <summary>Invoke exactly the service described by a known binding using its fixed argument words.</summary>
    public static Win16Imports.Reply Invoke(Win16Api api, Win16Imports.ImportEntry entry,
        IReadOnlyList<ushort> argumentWords, Win16CallContext context = default)
    {
        if (entry.Implementation == Win16Imports.Handler.Unsupported)
        {
            throw new NotSupportedException($"{entry.Name} reached outside the supported service set.");
        }
        if (argumentWords.Count * sizeof(ushort) != entry.ArgumentBytes)
        {
            throw new ArgumentException($"Wrong argument count for {entry.Name}.");
        }

        var arguments = new Win16ArgumentReader(argumentWords, entry.CallingConvention);
        switch (entry.Implementation)
        {
            case Win16Imports.Handler.Wsprintf:
                return new(api.Wsprintf(arguments.ReadFarPointer(), arguments.ReadFarPointer(),
                    context.ReadVariableWord ?? throw new InvalidOperationException("Missing wsprintf argument reader.")));
            case Win16Imports.Handler.GetAsyncKeyState:
                return new(api.GetAsyncKeyState(arguments.ReadSignedWord()));
            case Win16Imports.Handler.SetStretchBltMode:
                return new(api.SetStretchBltMode(arguments.ReadWord(), arguments.ReadSignedWord()));
            case Win16Imports.Handler.SetPolyFillMode:
                return new(api.SetPolyFillMode(arguments.ReadWord(), arguments.ReadSignedWord()));
            case Win16Imports.Handler.SetTextAlign:
                return new(api.SetTextAlign(arguments.ReadWord(), arguments.ReadWord()));
            case Win16Imports.Handler.GetTextExtent:
                return new(api.GetTextExtent(arguments.ReadWord(), arguments.ReadFarPointer(), arguments.ReadSignedWord()));
            case Win16Imports.Handler.TextOut:
                return BooleanResult(api.TextOut(arguments.ReadWord(), arguments.ReadSignedWord(),
                    arguments.ReadSignedWord(), arguments.ReadFarPointer(), arguments.ReadSignedWord()));
            case Win16Imports.Handler.SetTextColor:
                return new(api.SetTextColor(arguments.ReadWord(), arguments.ReadDoubleWord()));
            case Win16Imports.Handler.SetBkColor:
                return new(api.SetBkColor(arguments.ReadWord(), arguments.ReadDoubleWord()));
            case Win16Imports.Handler.SetBkMode:
                return new(api.SetBkMode(arguments.ReadWord(), arguments.ReadWord()));
            case Win16Imports.Handler.FindResource:
                return new(api.FindResource(arguments.ReadWord(), arguments.ReadFarPointer(), arguments.ReadFarPointer()));
            case Win16Imports.Handler.LoadResource:
                return new(api.LoadResource(arguments.ReadWord(), arguments.ReadWord()));
            case Win16Imports.Handler.LockResource:
                return new(PackFarPointer(api.LockResource(arguments.ReadWord())));
            case Win16Imports.Handler.FreeResource:
                return new(api.FreeResource(arguments.ReadWord()));
            case Win16Imports.Handler.GetObject:
                return new(api.GetObject(arguments.ReadWord(), arguments.ReadSignedWord(), arguments.ReadFarPointer()));
            case Win16Imports.Handler.CreatePolygonRgn:
                return new(api.CreatePolygonRgn(arguments.ReadFarPointer(), arguments.ReadSignedWord(), arguments.ReadSignedWord()));
            case Win16Imports.Handler.GetRgnBox:
                return new(api.GetRgnBox(arguments.ReadWord(), arguments.ReadFarPointer()));
            case Win16Imports.Handler.LPtoDP:
                return BooleanResult(api.LPtoDP(arguments.ReadWord(), arguments.ReadFarPointer(), arguments.ReadSignedWord()));
            case Win16Imports.Handler.OffsetRgn:
                return new(api.OffsetRgn(arguments.ReadWord(), arguments.ReadSignedWord(), arguments.ReadSignedWord()));
            case Win16Imports.Handler.RectInRegion:
                return BooleanResult(api.RectInRegion(arguments.ReadWord(), arguments.ReadFarPointer()));
            case Win16Imports.Handler.FrameRgn:
                return BooleanResult(api.FrameRgn(arguments.ReadWord(), arguments.ReadWord(), arguments.ReadWord(),
                    arguments.ReadSignedWord(), arguments.ReadSignedWord()));
            case Win16Imports.Handler.CreateRectRgn:
                return new(api.CreateRectRgn(arguments.ReadSignedWord(), arguments.ReadSignedWord(),
                    arguments.ReadSignedWord(), arguments.ReadSignedWord()));
            case Win16Imports.Handler.CombineRgn:
                return new(api.CombineRgn(arguments.ReadWord(), arguments.ReadWord(), arguments.ReadWord(), arguments.ReadWord()));
            case Win16Imports.Handler.FillRgn:
                return new(api.FillRgn(arguments.ReadWord(), arguments.ReadWord(), arguments.ReadWord()));
            case Win16Imports.Handler.CreateRectRgnIndirect:
                return new(api.CreateRectRgnIndirect(arguments.ReadFarPointer()));
            case Win16Imports.Handler.CreateEllipticRgnIndirect:
                return new(api.CreateEllipticRgnIndirect(arguments.ReadFarPointer()));
            case Win16Imports.Handler.SelectClipRgn:
                return new(api.SelectClipRgn(arguments.ReadWord(), arguments.ReadWord()));
            case Win16Imports.Handler.IsRectEmpty:
                return BooleanResult(api.IsRectEmpty(arguments.ReadFarPointer()));
            case Win16Imports.Handler.Polygon:
                return BooleanResult(api.Polygon(arguments.ReadWord(), arguments.ReadFarPointer(), arguments.ReadSignedWord()));
            case Win16Imports.Handler.Polyline:
                return BooleanResult(api.Polyline(arguments.ReadWord(), arguments.ReadFarPointer(), arguments.ReadSignedWord()));
            case Win16Imports.Handler.LoadBitmap:
                return new(api.LoadBitmap(arguments.ReadWord(), arguments.ReadFarPointer()));
            case Win16Imports.Handler.LocalAlloc:
                {
                    var flags = (LocalMemoryFlags)arguments.ReadWord();
                    ushort bytes = arguments.ReadWord();
                    ushort handle = api.LocalAlloc(context.DataSelector, flags, bytes);
                    // The Win16 reference also returns the handle in CX.
                    return new Win16Imports.Reply(handle, handle);
                }
            case Win16Imports.Handler.LocalLock:
                return new Win16Imports.Reply(PackFarPointer(api.LocalLock(context.DataSelector, arguments.ReadWord())));
            case Win16Imports.Handler.LocalUnlock:
                return new Win16Imports.Reply(api.LocalUnlock(context.DataSelector, arguments.ReadWord()));
            case Win16Imports.Handler.LocalFree:
                return new Win16Imports.Reply(api.LocalFree(context.DataSelector, arguments.ReadWord()));
            case Win16Imports.Handler.LocalInit:
                {
                    ushort dataSelector = arguments.ReadWord();
                    ushort heapStart = arguments.ReadWord();
                    ushort heapBytes = arguments.ReadWord();
                    return BooleanResult(api.LocalInit(dataSelector, heapStart, heapBytes));
                }
            case Win16Imports.Handler.LockSegment:
                return new(api.LockSegment(context.DataSelector, arguments.ReadWord()));
            case Win16Imports.Handler.UnlockSegment:
                return BooleanResult(api.UnlockSegment(context.DataSelector, arguments.ReadWord()));
            case Win16Imports.Handler.GetVersion:
                return new(api.GetVersion());
            case Win16Imports.Handler.GetWinFlags:
                return new(api.GetWinFlags());
            case Win16Imports.Handler.LoadLibrary:
                return new(api.LoadLibrary(arguments.ReadFarPointer()));
            case Win16Imports.Handler.FreeLibrary:
                api.FreeLibrary(arguments.ReadWord());
                return new(0);
            case Win16Imports.Handler.GlobalSize:
                return new(api.GlobalSize(arguments.ReadWord()));
            case Win16Imports.Handler.GetModuleFileName:
                return new(api.GetModuleFileName(arguments.ReadWord(), arguments.ReadFarPointer(), arguments.ReadSignedWord()));
            case Win16Imports.Handler.GetPrivateProfileString:
                return new(api.GetPrivateProfileString(arguments.ReadFarPointer(), arguments.ReadFarPointer(),
                    arguments.ReadFarPointer(), arguments.ReadFarPointer(), arguments.ReadSignedWord(), arguments.ReadFarPointer()));
            case Win16Imports.Handler.IsWindow:
                return BooleanResult(api.IsWindow(arguments.ReadWord()));
            case Win16Imports.Handler.OpenFile:
                return new(api.OpenFile(arguments.ReadFarPointer(), arguments.ReadFarPointer(), arguments.ReadWord()));
            case Win16Imports.Handler.ReadFile:
                return new(api.ReadFile(arguments.ReadWord(), arguments.ReadFarPointer(), arguments.ReadWord()));
            case Win16Imports.Handler.SeekFile:
                return new(api.SeekFile(arguments.ReadWord(), unchecked((int)arguments.ReadDoubleWord()), arguments.ReadSignedWord()));
            case Win16Imports.Handler.CloseFile:
                return new(api.CloseFile(arguments.ReadWord()));
            case Win16Imports.Handler.GlobalReAlloc:
                return new(api.GlobalReAlloc(arguments.ReadWord(), arguments.ReadDoubleWord(), (GlobalMemoryFlags)arguments.ReadWord()));
            case Win16Imports.Handler.GlobalAlloc:
                return new(api.GlobalAlloc((GlobalMemoryFlags)arguments.ReadWord(), arguments.ReadDoubleWord(),
                    context.CallerCodeSelector));
            case Win16Imports.Handler.GlobalFree:
                return new(api.GlobalFree(arguments.ReadWord()));
            case Win16Imports.Handler.GlobalHandle:
                return new(api.GlobalHandle(arguments.ReadWord()));
            case Win16Imports.Handler.GlobalWire:
                return new(PackFarPointer(api.GlobalWire(arguments.ReadWord())));
            case Win16Imports.Handler.GlobalUnWire:
                return BooleanResult(api.GlobalUnWire(arguments.ReadWord()));
            case Win16Imports.Handler.GlobalLock:
                {
                    ushort blockHandle = arguments.ReadWord();
                    FarPointer16 address = api.GlobalLock(blockHandle);
                    // Win16 GlobalLock supplies both DX:AX and the selector alone in CX.
                    return new Win16Imports.Reply(PackFarPointer(address), address.Selector);
                }
            case Win16Imports.Handler.GlobalUnlock:
                return new Win16Imports.Reply(api.GlobalUnlock(arguments.ReadWord()));
            case Win16Imports.Handler.Environment:
                return new Win16Imports.Reply(PackFarPointer(api.GetDOSEnvironment()));
            case Win16Imports.Handler.Ticks:
                return new Win16Imports.Reply(api.GetTickCount());
            case Win16Imports.Handler.CreatePen:
                {
                    short style = arguments.ReadSignedWord();
                    short width = arguments.ReadSignedWord();
                    uint colorReference = arguments.ReadDoubleWord();
                    return new Win16Imports.Reply(api.CreatePen(style, width, colorReference));
                }
            case Win16Imports.Handler.CreateSolidBrush:
                return new Win16Imports.Reply(api.CreateSolidBrush(arguments.ReadDoubleWord()));
            case Win16Imports.Handler.GetDC:
                return new(api.GetDC(arguments.ReadWord()));
            case Win16Imports.Handler.ReleaseDC:
                return BooleanResult(api.ReleaseDC(arguments.ReadWord(), arguments.ReadWord()));
            case Win16Imports.Handler.GetDeviceCaps:
                return new(unchecked((ushort)api.GetDeviceCaps(arguments.ReadWord(), arguments.ReadSignedWord())));
            case Win16Imports.Handler.GetWindowOrg:
                return new Win16Imports.Reply(api.GetWindowOrg(arguments.ReadWord()));
            case Win16Imports.Handler.SetWindowOrg:
                return new(api.SetWindowOrg(arguments.ReadWord(), arguments.ReadSignedWord(), arguments.ReadSignedWord()));
            case Win16Imports.Handler.SetROP2:
                return new(api.SetROP2(arguments.ReadWord(), arguments.ReadWord()));
            case Win16Imports.Handler.SetPixel:
                return new(api.SetPixel(arguments.ReadWord(), arguments.ReadSignedWord(), arguments.ReadSignedWord(), arguments.ReadDoubleWord()));
            case Win16Imports.Handler.StretchDIBits:
                return new(api.StretchDIBits(arguments.ReadWord(),
                    arguments.ReadSignedWord(), arguments.ReadSignedWord(), arguments.ReadSignedWord(), arguments.ReadSignedWord(),
                    arguments.ReadSignedWord(), arguments.ReadSignedWord(), arguments.ReadSignedWord(), arguments.ReadSignedWord(),
                    arguments.ReadFarPointer(), arguments.ReadFarPointer(), arguments.ReadWord(), arguments.ReadDoubleWord()));
            case Win16Imports.Handler.BitBlt:
                {
                    ushort destinationHdc = arguments.ReadWord();
                    short destinationX = arguments.ReadSignedWord(), destinationY = arguments.ReadSignedWord();
                    short width = arguments.ReadSignedWord(), height = arguments.ReadSignedWord();
                    ushort sourceHdc = arguments.ReadWord();
                    short sourceX = arguments.ReadSignedWord(), sourceY = arguments.ReadSignedWord();
                    uint operation = arguments.ReadDoubleWord();
                    return BooleanResult(api.BitBlt(destinationHdc, destinationX, destinationY, width, height,
                        sourceHdc, sourceX, sourceY, operation));
                }
            case Win16Imports.Handler.OffsetRect:
            case Win16Imports.Handler.InflateRect:
                {
                    FarPointer16 rectangle = arguments.ReadFarPointer();
                    short horizontal = arguments.ReadSignedWord(), vertical = arguments.ReadSignedWord();
                    if (entry.Implementation == Win16Imports.Handler.OffsetRect) api.OffsetRect(rectangle, horizontal, vertical);
                    else api.InflateRect(rectangle, horizontal, vertical);
                    return new(0);
                }
            case Win16Imports.Handler.CopyRect:
                api.CopyRect(arguments.ReadFarPointer(), arguments.ReadFarPointer());
                return new(0); // Win16 void result; preserve AX/DX.
            case Win16Imports.Handler.UnionRect:
                return BooleanResult(api.UnionRect(arguments.ReadFarPointer(), arguments.ReadFarPointer(), arguments.ReadFarPointer()));
            case Win16Imports.Handler.ScrollDC:
                return BooleanResult(api.ScrollDC(arguments.ReadWord(), arguments.ReadSignedWord(), arguments.ReadSignedWord(),
                    arguments.ReadFarPointer(), arguments.ReadFarPointer(), arguments.ReadWord(), arguments.ReadFarPointer()));
            case Win16Imports.Handler.IntersectRect:
                return BooleanResult(api.IntersectRect(arguments.ReadFarPointer(), arguments.ReadFarPointer(), arguments.ReadFarPointer()));
            case Win16Imports.Handler.EqualRect:
                return BooleanResult(api.EqualRect(arguments.ReadFarPointer(), arguments.ReadFarPointer()));
            case Win16Imports.Handler.SelectObject:
                {
                    ushort deviceContext = arguments.ReadWord();
                    ushort objectHandle = arguments.ReadWord();
                    return new Win16Imports.Reply(api.SelectObject(deviceContext, objectHandle));
                }
            case Win16Imports.Handler.CreatePalette:
                return new(api.CreatePalette(arguments.ReadFarPointer()));
            case Win16Imports.Handler.CreateDIBitmap:
                return new(api.CreateDIBitmap(arguments.ReadWord(), arguments.ReadFarPointer(), arguments.ReadDoubleWord(),
                    arguments.ReadFarPointer(), arguments.ReadFarPointer(), arguments.ReadWord()));
            case Win16Imports.Handler.AnimatePalette:
                api.AnimatePalette(arguments.ReadWord(), arguments.ReadWord(), arguments.ReadWord(), arguments.ReadFarPointer());
                return new(0); // Win16 void, unlike modern GDI.
            case Win16Imports.Handler.RealizePalette:
                return new(api.RealizePalette(arguments.ReadWord()));
            case Win16Imports.Handler.SetPaletteEntries:
                return new(api.SetPaletteEntries(arguments.ReadWord(), arguments.ReadWord(), arguments.ReadWord(), arguments.ReadFarPointer()));
            case Win16Imports.Handler.GetPaletteEntries:
                return new(api.GetPaletteEntries(arguments.ReadWord(), arguments.ReadWord(), arguments.ReadWord(), arguments.ReadFarPointer()));
            case Win16Imports.Handler.SelectPalette:
                return new(api.SelectPalette(arguments.ReadWord(), arguments.ReadWord(), arguments.ReadWord() != 0));
            case Win16Imports.Handler.DeleteObject:
                return BooleanResult(api.DeleteObject(arguments.ReadWord()));
            case Win16Imports.Handler.MoveTo:
                {
                    ushort deviceContext = arguments.ReadWord();
                    short destinationX = arguments.ReadSignedWord();
                    short destinationY = arguments.ReadSignedWord();
                    return new Win16Imports.Reply(api.MoveTo(deviceContext, destinationX, destinationY));
                }
            case Win16Imports.Handler.LineTo:
                {
                    ushort deviceContext = arguments.ReadWord();
                    short destinationX = arguments.ReadSignedWord();
                    short destinationY = arguments.ReadSignedWord();
                    return BooleanResult(api.LineTo(deviceContext, destinationX, destinationY));
                }
            case Win16Imports.Handler.Pie:
                return BooleanResult(api.Pie(arguments.ReadWord(),
                    new(arguments.ReadSignedWord(), arguments.ReadSignedWord(), arguments.ReadSignedWord(), arguments.ReadSignedWord()),
                    new(arguments.ReadSignedWord(), arguments.ReadSignedWord()),
                    new(arguments.ReadSignedWord(), arguments.ReadSignedWord())));
            case Win16Imports.Handler.Ellipse:
            case Win16Imports.Handler.Rectangle:
                {
                    ushort deviceContext = arguments.ReadWord();
                    short left = arguments.ReadSignedWord();
                    short top = arguments.ReadSignedWord();
                    short right = arguments.ReadSignedWord();
                    short bottom = arguments.ReadSignedWord();
                    return BooleanResult(entry.Implementation == Win16Imports.Handler.Ellipse
                        ? api.Ellipse(deviceContext, left, top, right, bottom)
                        : api.Rectangle(deviceContext, left, top, right, bottom));
                }
            case Win16Imports.Handler.SetRect:
                {
                    FarPointer16 destination = arguments.ReadFarPointer();
                    short left = arguments.ReadSignedWord();
                    short top = arguments.ReadSignedWord();
                    short right = arguments.ReadSignedWord();
                    short bottom = arguments.ReadSignedWord();
                    api.SetRect(destination, left, top, right, bottom);
                    return new Win16Imports.Reply(0); // Void: the register convention ignores Value.
                }
            case Win16Imports.Handler.CreateCompatibleDC:
                return new(api.CreateCompatibleDC(arguments.ReadWord()));
            case Win16Imports.Handler.GetBitmapBits:
                return new(api.GetBitmapBits(arguments.ReadWord(), unchecked((int)arguments.ReadDoubleWord()), arguments.ReadFarPointer()));
            case Win16Imports.Handler.SetBitmapBits:
                return new(api.SetBitmapBits(arguments.ReadWord(), arguments.ReadDoubleWord(), arguments.ReadFarPointer()));
            case Win16Imports.Handler.CreateBitmap:
                // The Win16 BYTE parameters each occupy a Pascal word. Only AL was set by AQUA.
                return new(api.CreateBitmap(arguments.ReadSignedWord(), arguments.ReadSignedWord(),
                    unchecked((byte)arguments.ReadWord()), unchecked((byte)arguments.ReadWord()), arguments.ReadFarPointer()));
            case Win16Imports.Handler.CreateCompatibleBitmap:
                return new(api.CreateCompatibleBitmap(arguments.ReadWord(), arguments.ReadWord(), arguments.ReadWord()));
            case Win16Imports.Handler.DeleteDC:
                return BooleanResult(api.DeleteDC(arguments.ReadWord()));
            case Win16Imports.Handler.PatBlt:
                return BooleanResult(api.PatBlt(arguments.ReadWord(), arguments.ReadSignedWord(), arguments.ReadSignedWord(),
                    arguments.ReadSignedWord(), arguments.ReadSignedWord(), arguments.ReadDoubleWord()));
            case Win16Imports.Handler.SoundOpen:
                return BooleanResult(UnavailableAfterDarkSound.Open());
            case Win16Imports.Handler.SoundAsyncCapability:
                return BooleanResult(UnavailableAfterDarkSound.HasAsyncPlayback());
            case Win16Imports.Handler.SoundLoadResource:
                return new(UnavailableAfterDarkSound.LoadResource(arguments.ReadWord(), arguments.ReadFarPointer()));
            case Win16Imports.Handler.SoundLoadFile:
                return new(UnavailableAfterDarkSound.LoadFile(arguments.ReadFarPointer()));
            case Win16Imports.Handler.SoundSetMode:
                return BooleanResult(UnavailableAfterDarkSound.SetMode(arguments.ReadWord(), arguments.ReadSignedWord()));
            case Win16Imports.Handler.SoundPlay:
                return BooleanResult(UnavailableAfterDarkSound.Play(arguments.ReadWord()));
            case Win16Imports.Handler.SoundFree:
                return BooleanResult(UnavailableAfterDarkSound.Free(arguments.ReadWord()));
            case Win16Imports.Handler.SoundClose:
                return BooleanResult(UnavailableAfterDarkSound.Close(arguments.ReadSignedWord()));
            case Win16Imports.Handler.GetStockObject:
                return new Win16Imports.Reply(api.GetStockObject(arguments.ReadSignedWord()));
            case Win16Imports.Handler.PtInRect:
                {
                    FarPointer16 rectangleAddress = arguments.ReadFarPointer();
                    Point16 point = arguments.ReadPoint();
                    return BooleanResult(api.PtInRect(rectangleAddress, point));
                }
            case Win16Imports.Handler.FillRect:
            case Win16Imports.Handler.FrameRect:
                {
                    ushort deviceContext = arguments.ReadWord();
                    FarPointer16 rectangle = arguments.ReadFarPointer();
                    ushort brushHandle = arguments.ReadWord();
                    short result = entry.Implementation == Win16Imports.Handler.FillRect
                        ? api.FillRect(deviceContext, rectangle, brushHandle) : api.FrameRect(deviceContext, rectangle, brushHandle);
                    return new Win16Imports.Reply(unchecked((ushort)result));
                }
            case Win16Imports.Handler.InvertRect:
                {
                    ushort deviceContext = arguments.ReadWord();
                    FarPointer16 rectangle = arguments.ReadFarPointer();
                    api.InvertRect(deviceContext, rectangle);
                    return new Win16Imports.Reply(0);
                }
            default:
                throw new NotSupportedException(entry.Name);
        }
    }

    /// <summary>Represent a Win16 BOOL as a nonzero/zero word value.</summary>
    private static Win16Imports.Reply BooleanResult(bool value) => new(value ? 1u : 0u);

    /// <summary>Pack a guest far pointer for DX:AX, with the selector in the high word.</summary>
    private static uint PackFarPointer(FarPointer16 pointer) => ((uint)pointer.Selector << 16) | pointer.Offset;
}
