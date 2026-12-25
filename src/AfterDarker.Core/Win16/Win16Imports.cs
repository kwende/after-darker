using AfterDarker.Core.Ne;

namespace AfterDarker.Core.Win16;

/// <summary>Far calls share a four-byte return address. Argument order and cleanup depend on the binding.</summary>
public enum Win16CallingConvention { Pascal, Cdecl }

/// <summary>
/// Import identities and ABI metadata, separate from Win16Api implementations.
/// This is the currently supported subset, not a complete Windows registry.
/// Drawing is opt-in; unsupported imports fail by name if reached.
/// </summary>
public static class Win16Imports
{
    /// <summary>Typed implementation identity; unsupported services retain a symbolic name without a guessed ABI.</summary>
    public enum Handler
    {
        Unsupported,
        LocalInit,
        LocalAlloc,
        LocalFree,
        LocalLock,
        LocalUnlock,
        GetVersion, GlobalAlloc, GlobalFree, GlobalWire, GlobalUnWire,
        GlobalLock,
        GlobalUnlock,
        FindResource, LoadResource, LockResource, FreeResource,
        GetObject, CreateRectRgn, CombineRgn, FillRgn,
        Environment,
        Ticks,
        SetRect, CopyRect, UnionRect, ScrollDC,
        PtInRect,
        GetStockObject,
        FillRect,
        InvertRect,
        CreatePen,
        SelectObject,
        DeleteObject,
        MoveTo,
        LineTo,
        Ellipse,
        Rectangle,
        CreateSolidBrush,
        GetWindowOrg,
        OffsetRect,
        InflateRect,
        IntersectRect,
        EqualRect,
        SetROP2,
        SetWindowOrg,
        FrameRect,
        SetPixel,
        BitBlt,
        CreateCompatibleDC, CreateCompatibleBitmap, DeleteDC, PatBlt, IsRectEmpty, Polygon, LoadBitmap,
        CreateRectRgnIndirect, CreateEllipticRgnIndirect, SelectClipRgn,
        SetTextColor, SetBkColor, SetBkMode,
        SoundOpen, SoundClose, SoundAsyncCapability, SoundLoadResource, SoundLoadFile, SoundSetMode, SoundPlay, SoundFree,
        CreatePolygonRgn, GetRgnBox, LPtoDP, OffsetRgn, RectInRegion, FrameRgn, Polyline,
        SetPolyFillMode, TextOut, GetAsyncKeyState, GetWinFlags, LoadLibrary, FreeLibrary, GlobalSize, GlobalHandle, GetModuleFileName,
        CreatePalette, LockSegment, UnlockSegment, GetDeviceCaps, GetPrivateProfileString, GetDC, ReleaseDC,
        SelectPalette, Wsprintf, SetStretchBltMode, StretchDIBits, SetTextAlign, GetTextExtent, CreateBitmap,
        GetBitmapBits, SetBitmapBits, CreateDIBitmap, IsWindow, OpenFile, ReadFile, SeekFile, CloseFile, GlobalReAlloc, RealizePalette, GetPaletteEntries, SetPaletteEntries,
        AnimatePalette, Pie
    }
    /// <summary>One NE import bound to our synthetic code address and its known ABI.</summary>
    /// <param name="Import">Original module/ordinal or module/name identity.</param>
    /// <param name="Name">Human-readable symbol used in diagnostics.</param>
    /// <param name="Address">Host-chosen guest gateway address patched into the loaded DLL.</param>
    /// <param name="Implementation">Which supported C# service should run.</param>
    /// <param name="ArgumentBytes">Size of the fixed parameters, excluding any variable arguments. Null when unknown.</param>
    /// <param name="ReturnLayout">Register representation of the result; null when unknown.</param>
    public sealed record ImportEntry(NeImport Import, string Name, FarPointer16 Address,
        Handler Implementation, int? ArgumentBytes, Win16ReturnLayout? ReturnLayout)
    {
        /// <summary>Controls word order and which side removes the arguments.</summary>
        public Win16CallingConvention CallingConvention { get; init; } = Win16CallingConvention.Pascal;
        /// <summary>Only a variadic binding can request words beyond the fixed signature.</summary>
        public bool IsVariadic { get; init; }
    }
    /// <summary>A service result before it is written to guest registers.</summary>
    /// <param name="Value">Word, DWORD or packed far pointer; ignored for void signatures.</param>
    /// <param name="Cx">Optional extra result: GlobalLock's selector or LocalAlloc's handle.</param>
    public sealed record Reply(uint Value, ushort? Cx = null);

    /// <summary>Resolve known imports to distinct gateway entries; no guest code or services execute here.</summary>
    /// <remarks>See docs/win16-implementations.md for adding a signature and its implementation.</remarks>
    public static IReadOnlyList<ImportEntry> BindImports(NeImage image, ushort gateway, bool enableDrawing = false)
        => BindImports(image.Imports, gateway, enableDrawing);

    /// <summary>Bind explicit import identities, also used by source-authored guest conformance programs.</summary>
    public static IReadOnlyList<ImportEntry> BindImports(IEnumerable<NeImport> imports, ushort gateway, bool enableDrawing = false, bool trapUnknown = false)
    {
        // Ordinals/signatures: Wine 10.0 krnl386.exe16.spec, user.exe16.spec and gdi.exe16.spec.
        // Each synthetic address is OUR choice; its selector is a code gateway.
        // Unsupported entries deliberately have no guessed marshaling contract.
        var definitions = new (string Module, ushort Ordinal, string Name, Handler Handler, int? Bytes, Win16ReturnLayout? Return)[]
        {
            ("KERNEL", 4, "LocalInit", Handler.LocalInit, 6, Win16ReturnLayout.WordInAx),
            ("KERNEL", 18, "GlobalLock", Handler.GlobalLock, 2, Win16ReturnLayout.DwordInDxAx),
            ("KERNEL", 19, "GlobalUnlock", Handler.GlobalUnlock, 2, Win16ReturnLayout.WordInAx),
            ("KERNEL", 131, "GetDOSEnvironment", Handler.Environment, 0, Win16ReturnLayout.DwordInDxAx),
            ("USER", 13, "GetTickCount", Handler.Ticks, 0, Win16ReturnLayout.DwordInDxAx),
            ("WIN87EM", 1, "__FPMATH", Handler.Unsupported, null, null),
            ("KERNEL", 60, "FindResource", Handler.FindResource, 10, Win16ReturnLayout.WordInAx),
            ("KERNEL", 61, "LoadResource", Handler.LoadResource, 4, Win16ReturnLayout.WordInAx),
            ("KERNEL", 62, "LockResource", Handler.LockResource, 2, Win16ReturnLayout.DwordInDxAx),
            ("KERNEL", 63, "FreeResource", Handler.FreeResource, 2, Win16ReturnLayout.WordInAx),
            ("GDI", 40, "FillRgn", enableDrawing ? Handler.FillRgn : Handler.Unsupported, 6, Win16ReturnLayout.WordInAx),
            ("GDI", 47, "CombineRgn", enableDrawing ? Handler.CombineRgn : Handler.Unsupported, 8, Win16ReturnLayout.WordInAx),
            ("GDI", 64, "CreateRectRgn", enableDrawing ? Handler.CreateRectRgn : Handler.Unsupported, 8, Win16ReturnLayout.WordInAx),
            ("GDI", 82, "GetObject", enableDrawing ? Handler.GetObject : Handler.Unsupported, 8, Win16ReturnLayout.WordInAx),
            ("KERNEL", 1, "FatalExit", Handler.Unsupported, null, null),
            ("KERNEL", 115, "OutputDebugString", Handler.Unsupported, null, null),
            ("KERNEL", 137, "FatalAppExit", Handler.Unsupported, null, null),
            ("GDI", 1, "SetBkColor", enableDrawing ? Handler.SetBkColor : Handler.Unsupported, 6, Win16ReturnLayout.DwordInDxAx),
            ("GDI", 2, "SetBkMode", enableDrawing ? Handler.SetBkMode : Handler.Unsupported, 4, Win16ReturnLayout.WordInAx),
            ("GDI", 9, "SetTextColor", enableDrawing ? Handler.SetTextColor : Handler.Unsupported, 6, Win16ReturnLayout.DwordInDxAx),
            ("GDI", 33, "TextOut", enableDrawing ? Handler.TextOut : Handler.Unsupported, 12, Win16ReturnLayout.WordInAx),
            ("GDI", 87, "GetStockObject", enableDrawing ? Handler.GetStockObject : Handler.Unsupported, 2, Win16ReturnLayout.WordInAx),
            ("GDI", 346, "SetTextAlign", enableDrawing ? Handler.SetTextAlign : Handler.Unsupported, 4, Win16ReturnLayout.WordInAx),
            ("USER", 72, "SetRect", enableDrawing ? Handler.SetRect : Handler.Unsupported, 12, Win16ReturnLayout.Void),
            ("USER", 81, "FillRect", enableDrawing ? Handler.FillRect : Handler.Unsupported, 8, Win16ReturnLayout.WordInAx),
            ("USER", 82, "InvertRect", enableDrawing ? Handler.InvertRect : Handler.Unsupported, 6, Win16ReturnLayout.Void),
            ("GDI", 61, "CreatePen", enableDrawing ? Handler.CreatePen : Handler.Unsupported, 8, Win16ReturnLayout.WordInAx),
            ("GDI", 45, "SelectObject", enableDrawing ? Handler.SelectObject : Handler.Unsupported, 4, Win16ReturnLayout.WordInAx),
            ("GDI", 69, "DeleteObject", enableDrawing ? Handler.DeleteObject : Handler.Unsupported, 2, Win16ReturnLayout.WordInAx),
            ("GDI", 20, "MoveTo", enableDrawing ? Handler.MoveTo : Handler.Unsupported, 6, Win16ReturnLayout.DwordInDxAx),
            ("GDI", 19, "LineTo", enableDrawing ? Handler.LineTo : Handler.Unsupported, 6, Win16ReturnLayout.WordInAx),
            // Geometry needs checked memory, but does not require a drawing surface.
            ("USER", 76, "PtInRect", Handler.PtInRect, 8, Win16ReturnLayout.WordInAx),
            // Hard Rain reaches Ellipse. Fade Away's Radar path still does not.
            ("GDI", 24, "Ellipse", enableDrawing ? Handler.Ellipse : Handler.Unsupported, 10, Win16ReturnLayout.WordInAx),
            ("GDI", 27, "Rectangle", enableDrawing ? Handler.Rectangle : Handler.Unsupported, 10, Win16ReturnLayout.WordInAx),
            // Gravity constructs its masks with PATCOPY; other PatBlt operations remain guarded.
            ("GDI", 29, "PatBlt", enableDrawing ? Handler.PatBlt : Handler.Unsupported, 14, Win16ReturnLayout.WordInAx),
            ("KERNEL", 5, "LocalAlloc", Handler.LocalAlloc, 4, Win16ReturnLayout.WordInAx),
            ("KERNEL", 7, "LocalFree", Handler.LocalFree, 2, Win16ReturnLayout.WordInAx),
            ("KERNEL", 8, "LocalLock", Handler.LocalLock, 2, Win16ReturnLayout.DwordInDxAx),
            ("KERNEL", 9, "LocalUnlock", Handler.LocalUnlock, 2, Win16ReturnLayout.WordInAx),
            // Wine 10.0 user.exe16.spec maps both clock ordinals to GetTickCount.
            ("USER", 15, "GetCurrentTime", Handler.Ticks, 0, Win16ReturnLayout.DwordInDxAx),
            ("GDI", 66, "CreateSolidBrush", enableDrawing ? Handler.CreateSolidBrush : Handler.Unsupported, 4, Win16ReturnLayout.WordInAx),
            ("GDI", 97, "GetWindowOrg", enableDrawing ? Handler.GetWindowOrg : Handler.Unsupported, 2, Win16ReturnLayout.DwordInDxAx),
            ("GDI", 11, "SetWindowOrg", enableDrawing ? Handler.SetWindowOrg : Handler.Unsupported, 6, Win16ReturnLayout.DwordInDxAx),
            ("GDI", 4, "SetROP2", enableDrawing ? Handler.SetROP2 : Handler.Unsupported, 4, Win16ReturnLayout.WordInAx),
            ("USER", 83, "FrameRect", enableDrawing ? Handler.FrameRect : Handler.Unsupported, 8, Win16ReturnLayout.WordInAx),
            ("GDI", 31, "SetPixel", enableDrawing ? Handler.SetPixel : Handler.Unsupported, 10, Win16ReturnLayout.DwordInDxAx),
            ("GDI", 34, "BitBlt", enableDrawing ? Handler.BitBlt : Handler.Unsupported, 20, Win16ReturnLayout.WordInAx),
            ("GDI", 35, "StretchBlt", Handler.Unsupported, null, null),
            // Win16 OffsetRect/InflateRect return void (unlike the Win32 BOOL declarations).
            ("USER", 77, "OffsetRect", Handler.OffsetRect, 8, Win16ReturnLayout.Void),
            ("USER", 78, "InflateRect", Handler.InflateRect, 8, Win16ReturnLayout.Void),
            ("USER", 79, "IntersectRect", Handler.IntersectRect, 12, Win16ReturnLayout.WordInAx),
            // Watcom win16.h: CopyRect returns void, unlike modern Windows BOOL.
            ("USER", 74, "CopyRect", Handler.CopyRect, 8, Win16ReturnLayout.Void),
            ("USER", 80, "UnionRect", Handler.UnionRect, 12, Win16ReturnLayout.WordInAx),
            ("USER", 221, "ScrollDC", enableDrawing ? Handler.ScrollDC : Handler.Unsupported, 20, Win16ReturnLayout.WordInAx),
            ("USER", 244, "EqualRect", Handler.EqualRect, 8, Win16ReturnLayout.WordInAx),
            ("GDI", 52, "CreateCompatibleDC", enableDrawing ? Handler.CreateCompatibleDC : Handler.Unsupported, 2, Win16ReturnLayout.WordInAx),
            ("GDI", 48, "CreateBitmap", enableDrawing ? Handler.CreateBitmap : Handler.Unsupported, 12, Win16ReturnLayout.WordInAx),
            ("GDI", 51, "CreateCompatibleBitmap", enableDrawing ? Handler.CreateCompatibleBitmap : Handler.Unsupported, 6, Win16ReturnLayout.WordInAx),
            ("GDI", 68, "DeleteDC", enableDrawing ? Handler.DeleteDC : Handler.Unsupported, 2, Win16ReturnLayout.WordInAx),
            ("USER", 75, "IsRectEmpty", Handler.IsRectEmpty, 4, Win16ReturnLayout.WordInAx),
            ("GDI", 36, "Polygon", enableDrawing ? Handler.Polygon : Handler.Unsupported, 8, Win16ReturnLayout.WordInAx),
            ("KERNEL", 88, "lstrcpy", Handler.Unsupported, null, null),
            ("USER", 175, "LoadBitmap", enableDrawing ? Handler.LoadBitmap : Handler.Unsupported, 6, Win16ReturnLayout.WordInAx),
            ("GDI", 44, "SelectClipRgn", enableDrawing ? Handler.SelectClipRgn : Handler.Unsupported, 4, Win16ReturnLayout.WordInAx),
            ("GDI", 55, "CreateEllipticRgnIndirect", enableDrawing ? Handler.CreateEllipticRgnIndirect : Handler.Unsupported, 4, Win16ReturnLayout.WordInAx),
            ("GDI", 65, "CreateRectRgnIndirect", enableDrawing ? Handler.CreateRectRgnIndirect : Handler.Unsupported, 4, Win16ReturnLayout.WordInAx),
            ("KERNEL", 3, "GetVersion", Handler.GetVersion, 0, Win16ReturnLayout.DwordInDxAx),
            ("KERNEL", 15, "GlobalAlloc", Handler.GlobalAlloc, 6, Win16ReturnLayout.WordInAx),
            ("KERNEL", 17, "GlobalFree", Handler.GlobalFree, 2, Win16ReturnLayout.WordInAx),
            ("KERNEL", 111, "GlobalWire", Handler.GlobalWire, 2, Win16ReturnLayout.DwordInDxAx),
            ("KERNEL", 112, "GlobalUnWire", Handler.GlobalUnWire, 2, Win16ReturnLayout.WordInAx),
            ("GDI", 63, "CreatePolygonRgn", enableDrawing ? Handler.CreatePolygonRgn : Handler.Unsupported, 8, Win16ReturnLayout.WordInAx),
            ("GDI", 134, "GetRgnBox", enableDrawing ? Handler.GetRgnBox : Handler.Unsupported, 6, Win16ReturnLayout.WordInAx),
            ("GDI", 99, "LPtoDP", enableDrawing ? Handler.LPtoDP : Handler.Unsupported, 8, Win16ReturnLayout.WordInAx),
            ("GDI", 101, "OffsetRgn", enableDrawing ? Handler.OffsetRgn : Handler.Unsupported, 6, Win16ReturnLayout.WordInAx),
            ("GDI", 181, "RectInRegionOld", enableDrawing ? Handler.RectInRegion : Handler.Unsupported, 6, Win16ReturnLayout.WordInAx),
            ("GDI", 41, "FrameRgn", enableDrawing ? Handler.FrameRgn : Handler.Unsupported, 10, Win16ReturnLayout.WordInAx),
            ("GDI", 37, "Polyline", enableDrawing ? Handler.Polyline : Handler.Unsupported, 8, Win16ReturnLayout.WordInAx),
            ("GDI", 6, "SetPolyFillMode", enableDrawing ? Handler.SetPolyFillMode : Handler.Unsupported, 4, Win16ReturnLayout.WordInAx),
            ("USER", 249, "GetAsyncKeyState", Handler.GetAsyncKeyState, 2, Win16ReturnLayout.WordInAx),
            ("GDI", 367, "AnimatePalette", enableDrawing ? Handler.AnimatePalette : Handler.Unsupported, 10, Win16ReturnLayout.Void),
            ("GDI", 26, "Pie", enableDrawing ? Handler.Pie : Handler.Unsupported, 18, Win16ReturnLayout.WordInAx),
            ("USER", 6, "PostQuitMessage", Handler.Unsupported, null, null),
            ("KERNEL", 132, "GetWinFlags", Handler.GetWinFlags, 0, Win16ReturnLayout.DwordInDxAx),
            ("KERNEL", 95, "LoadLibrary", Handler.LoadLibrary, 4, Win16ReturnLayout.WordInAx),
            ("KERNEL", 96, "FreeLibrary", Handler.FreeLibrary, 2, Win16ReturnLayout.Void),
            ("KERNEL", 20, "GlobalSize", Handler.GlobalSize, 2, Win16ReturnLayout.DwordInDxAx),
            // Imported by WIN87EM but unused on its observed x87 path. Never guess the ABI.
            ("KERNEL", 171, "AllocDStoCSAlias", Handler.Unsupported, null, null),
            ("KERNEL", 176, "FreeSelector", Handler.Unsupported, null, null),
            ("KERNEL", 21, "GlobalHandle", Handler.GlobalHandle, 2, Win16ReturnLayout.DwordInDxAx),
            ("KERNEL", 49, "GetModuleFileName", Handler.GetModuleFileName, 8, Win16ReturnLayout.WordInAx),
            ("GDI", 360, "CreatePalette", enableDrawing ? Handler.CreatePalette : Handler.Unsupported, 4, Win16ReturnLayout.WordInAx),
            ("KERNEL", 23, "LockSegment", Handler.LockSegment, 2, Win16ReturnLayout.WordInAx),
            ("KERNEL", 24, "UnlockSegment", Handler.UnlockSegment, 2, Win16ReturnLayout.WordInAx),
            ("KERNEL", 25, "GlobalCompact", Handler.Unsupported, null, null),
            ("GDI", 80, "GetDeviceCaps", enableDrawing ? Handler.GetDeviceCaps : Handler.Unsupported, 4, Win16ReturnLayout.WordInAx),
            ("KERNEL", 128, "GetPrivateProfileString", Handler.GetPrivateProfileString, 22, Win16ReturnLayout.WordInAx),
            ("USER", 66, "GetDC", enableDrawing ? Handler.GetDC : Handler.Unsupported, 2, Win16ReturnLayout.WordInAx),
            ("USER", 68, "ReleaseDC", enableDrawing ? Handler.ReleaseDC : Handler.Unsupported, 4, Win16ReturnLayout.WordInAx),
            ("USER", 282, "SelectPalette", enableDrawing ? Handler.SelectPalette : Handler.Unsupported, 6, Win16ReturnLayout.WordInAx),
            ("USER", 283, "RealizePalette", enableDrawing ? Handler.RealizePalette : Handler.Unsupported, 2, Win16ReturnLayout.WordInAx),
            ("USER", 420, "_wsprintf", Handler.Wsprintf, 8, Win16ReturnLayout.WordInAx),
            ("GDI", 7, "SetStretchBltMode", enableDrawing ? Handler.SetStretchBltMode : Handler.Unsupported, 4, Win16ReturnLayout.WordInAx),
            ("GDI", 439, "StretchDIBits", enableDrawing ? Handler.StretchDIBits : Handler.Unsupported, 32, Win16ReturnLayout.WordInAx),
            ("GDI", 91, "GetTextExtent", enableDrawing ? Handler.GetTextExtent : Handler.Unsupported, 8, Win16ReturnLayout.DwordInDxAx),
            ("GDI", 74, "GetBitmapBits", enableDrawing ? Handler.GetBitmapBits : Handler.Unsupported, 10, Win16ReturnLayout.DwordInDxAx),
            ("GDI", 106, "SetBitmapBits", enableDrawing ? Handler.SetBitmapBits : Handler.Unsupported, 10, Win16ReturnLayout.DwordInDxAx),
            ("GDI", 364, "SetPaletteEntries", enableDrawing ? Handler.SetPaletteEntries : Handler.Unsupported, 10, Win16ReturnLayout.WordInAx),
            ("GDI", 363, "GetPaletteEntries", enableDrawing ? Handler.GetPaletteEntries : Handler.Unsupported, 10, Win16ReturnLayout.WordInAx),
            ("USER", 47, "IsWindow", Handler.IsWindow, 2, Win16ReturnLayout.WordInAx),
            ("KERNEL", 74, "OpenFile", Handler.OpenFile, 10, Win16ReturnLayout.WordInAx),
            ("KERNEL", 82, "_lread", Handler.ReadFile, 8, Win16ReturnLayout.WordInAx),
            ("KERNEL", 84, "_llseek", Handler.SeekFile, 8, Win16ReturnLayout.DwordInDxAx),
            ("KERNEL", 81, "_lclose", Handler.CloseFile, 2, Win16ReturnLayout.WordInAx),
            ("KERNEL", 16, "GlobalReAlloc", Handler.GlobalReAlloc, 8, Win16ReturnLayout.WordInAx),
            ("GDI", 442, "CreateDIBitmap", enableDrawing ? Handler.CreateDIBitmap : Handler.Unsupported, 20, Win16ReturnLayout.WordInAx),
        };
        // Recovered AD_SND.H uses named FAR PASCAL exports. Every BOOL/HSOUND
        // return is a WORD; a resource name is a far pointer, not a host string.
        var soundDefinitions = new (string Name, Handler Handler, int Bytes)[]
        {
            ("ADWOPENSOUND", Handler.SoundOpen, 0), ("ADWCLOSESOUND", Handler.SoundClose, 2),
            ("ADWSOUNDASYNCCAP", Handler.SoundAsyncCapability, 0),
            ("ADWLOADSOUNDRESOURCE", Handler.SoundLoadResource, 6),
            ("ADWSETSOUNDMODE", Handler.SoundSetMode, 4), ("ADWPLAYSOUND", Handler.SoundPlay, 2),
            ("ADWFREESOUND", Handler.SoundFree, 2), ("ADWLOADSOUNDFILE", Handler.SoundLoadFile, 4)
        };
        const int firstGatewayOffset = 0x100, gatewaySpacing = 0x10;
        int nextTrap = definitions.Length + soundDefinitions.Length;
        ImportEntry Trap(NeImport import) => new(import, $"{import.Module}!{import.Name ?? $"#{import.Ordinal}"}",
            new(gateway, checked((ushort)(firstGatewayOffset + nextTrap++ * gatewaySpacing))),
            Handler.Unsupported, null, null);
        return Array.AsReadOnly(imports.Distinct().Select(import =>
        {
            if (string.Equals(import.Module, "AD_SND", StringComparison.OrdinalIgnoreCase))
            {
                int soundIndex = Array.FindIndex(soundDefinitions, definition => import.Ordinal is null &&
                    string.Equals(definition.Name, import.Name, StringComparison.OrdinalIgnoreCase));
                if (soundIndex < 0 && trapUnknown) return Trap(import);
                if (soundIndex < 0) throw new NotSupportedException($"Unrecognized AD_SND import {import.Name ?? $"#{import.Ordinal}"}.");
                var sound = soundDefinitions[soundIndex];
                return new ImportEntry(import, $"AD_SND!{sound.Name}",
                    new(gateway, (ushort)(firstGatewayOffset + (definitions.Length + soundIndex) * gatewaySpacing)),
                    sound.Handler, sound.Bytes, Win16ReturnLayout.WordInAx);
            }
            int index = Array.FindIndex(definitions, definition => import.Name is null && definition.Ordinal == import.Ordinal &&
                string.Equals(definition.Module, import.Module, StringComparison.OrdinalIgnoreCase));
            // The embedded saver shares the whole application's import table.
            // Unused application services get unique traps with no guessed ABI.
            if (index < 0 && trapUnknown) return Trap(import);
            if (index < 0) throw new NotSupportedException($"Unrecognized Win16 import {import.Module}!{import.Name ?? $"#{import.Ordinal}"}.");
            var definition = definitions[index];
            var entry = new ImportEntry(import, $"{definition.Module}!{definition.Name} (#{definition.Ordinal})",
                new(gateway, (ushort)(firstGatewayOffset + index * gatewaySpacing)), definition.Handler, definition.Bytes, definition.Return);
            return definition.Handler == Handler.Wsprintf
                ? entry with { CallingConvention = Win16CallingConvention.Cdecl, IsVariadic = true }
                : entry;
        }).ToArray());
    }

}
