using System.Buffers.Binary;
using AfterDarker.Core.Ne;
using AfterDarker.Core.Win16;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    [TestMethod]
    public void ProfileNamesOneReadOnlyFileAndPascalSeekHandlesNegativeDisplacements()
    {
        byte[] bytes = [10, 20, 30, 40];
        using var setup = new Probe(input: new("M.INI", "Group", "Map", "TEST.BMP", bytes));
        bytes[3] = 99; // The input owns a snapshot.
        setup.Guest.Write(new(Data, 0x300), "group\0"u8.ToArray());
        setup.Guest.Write(new(Data, 0x310), "MAP\0"u8.ToArray());
        setup.Guest.Write(new(Data, 0x320), "m.ini\0"u8.ToArray());
        var code = new List<byte> { 0xBA, 0xEF, 0xBE };
        setup.EmitCall(code, "IsWindow", 0);
        setup.EmitCall(code, "GetPrivateProfileString", Data, 0x300, Data, 0x310, 0, 0, Data, 0x340, 9, Data, 0x320);
        setup.EmitCall(code, "OpenFile", Data, 0x340, Data, 0x400, 0);
        setup.EmitCall(code, "_llseek", 5, 0xFFFF, 0xFFFE, 2);
        setup.EmitCall(code, "_lread", 5, Data, 0x500, 3);
        setup.EmitCall(code, "_lread", 5, Data, 0x510, 1);
        setup.EmitCall(code, "_llseek", 5, 0xFFFF, 0xFFFF, 0);
        setup.EmitCall(code, "_lclose", 5);
        setup.EmitCall(code, "_lclose", 5);
        setup.Run(code);
        CollectionAssert.AreEqual(new uint[] { 0, 8, 5, 2, 2, 0, uint.MaxValue, 0, 65535 },
            setup.Calls.Select(c => c.Returned).ToArray());
        Assert.AreEqual((ushort)0xBEEF, setup.Calls[2].After.Dx);
        Assert.AreEqual((ushort)0, setup.Calls[3].After.Dx);
        Assert.AreEqual(ushort.MaxValue, setup.Calls[6].After.Dx);
        Assert.AreEqual(ushort.MaxValue, setup.Calls[6].After.Ax);
        Assert.AreEqual((ushort)0x0188, setup.Word(0x400));
        CollectionAssert.AreEqual("TEST.BMP\0"u8.ToArray(), setup.Guest.Read(new(Data, 0x408), 9));
        CollectionAssert.AreEqual(new byte[] { 30, 40, 0 }, setup.Guest.Read(new(Data, 0x500), 3));
        Assert.IsFalse(setup.Services.State.HasOpenFile);
        AssertFamilyReturns(setup);
    }

    [TestMethod]
    public void GuestFileNeverResolvesHostNamesAndInvalidBuffersDoNotAdvanceTheCursor()
    {
        using var setup = new Probe(input: new("M.INI", "Group", "Map", "OK.BMP", [7, 8]));
        setup.Run([0x90]);
        var api = setup.Services;
        var name = new FarPointer16(Data, 0x300);
        var info = new FarPointer16(Data, 0x400);
        setup.Guest.Write(name, "..\\OK.BMP\0"u8.ToArray());
        Assert.AreEqual(ushort.MaxValue, api.OpenFile(name, info, 0));
        Assert.IsFalse(api.State.HasOpenFile);
        setup.Guest.Write(name, "ok.bmp\0"u8.ToArray());
        Assert.Throws<NotSupportedException>(() => api.OpenFile(name, info, 1));
        Assert.Throws<InvalidOperationException>(() => api.OpenFile(name, new(Data, 4095), 0));
        ushort handle = api.OpenFile(name, info, 0);
        Assert.AreNotEqual(ushort.MaxValue, handle);
        Assert.Throws<InvalidOperationException>(() => api.ReadFile(handle, new(Data, 4095), 2));
        Assert.AreEqual(0u, api.SeekFile(handle, 0, 1));
        Assert.AreEqual((ushort)2, api.ReadFile(handle, info, 2));
        Assert.AreEqual((ushort)0x0807, setup.Word(0x400));
        Assert.AreEqual((ushort)0, api.CloseFile(handle));
        Assert.AreEqual(ushort.MaxValue, api.ReadFile(handle, info, 2));
    }

    [TestMethod]
    public void MovableBufferGrowsPastAPageAndRetainsItsBytesAndSelector()
    {
        using var setup = new Probe();
        var code = new List<byte>();
        setup.EmitCall(code, "GlobalAlloc", 0x42, 0, 104);
        code.Add(0x50); // Save movable handle for GlobalReAlloc.
        code.Add(0x50);
        setup.EmitCall(code, "GlobalLock");
        code.AddRange([0x8E, 0xC2, 0x26, 0xC6, 0x06, 103, 0, 0x41]); // ES=DX, last original byte.
        setup.EmitCall(code, "GlobalReAlloc", 0, 12584, 0x42);
        code.AddRange([0x26, 0xC6, 0x06, 0x27, 0x31, 0x42]); // ES alias still works at the new limit.
        var end = setup.Run(code);
        var api = setup.Services;
        ushort handle = setup.Calls[0].After.Ax;
        Assert.AreEqual(handle, end.Ax);
        Assert.AreEqual(setup.Calls[1].After.Dx, end.Dx);
        CollectionAssert.AreEqual(new ushort[] { handle, 0, 12584, 0x42 }, setup.Calls[2].Arguments.ToArray());
        var ptr = api.GlobalLock(handle);
        Assert.AreEqual(end.Es, ptr.Selector);
        var data = setup.Guest.Read(ptr, 12584);
        Assert.AreEqual((byte)0x41, data[103]);
        Assert.IsFalse(data.AsSpan(104, data.Length - 105).ContainsAnyExcept((byte)0));
        Assert.AreEqual((byte)0x42, data[^1]);
        Assert.Throws<InvalidOperationException>(() => setup.Guest.Read(ptr, 12585));
        const GlobalMemoryFlags flags = GlobalMemoryFlags.ZeroInit | GlobalMemoryFlags.Movable;
        Assert.AreEqual((ushort)0, api.GlobalReAlloc(handle, 65537, flags));
        Assert.AreEqual(12584, api.State.Blocks.HeapSnapshot().LiveBytes);
        Assert.AreEqual((ushort)0, api.GlobalFree(handle));
        Assert.AreEqual(0, api.State.Blocks.HeapSnapshot().LiveBytes);
        AssertFamilyReturns(setup);
    }

    [TestMethod]
    public void IndexedDibUsesSelectedPaletteAndExplicitWordIndices()
    {
        using var setup = new Probe(drawing: true);
        var api = setup.Services;
        var drawing = api.State.Drawing!;
        setup.Guest.Write(new(Data, 0x300), [0, 3, 2, 0, 10, 20, 30, 0, 1, 2, 3, 0]);
        ushort palette = api.CreatePalette(new(Data, 0x300));
        setup.Guest.Write(new(Data, 0x360), [70, 80, 90, 1]);
        byte[] info = new byte[44];
        BinaryPrimitives.WriteInt32LittleEndian(info, 40);
        BinaryPrimitives.WriteInt32LittleEndian(info.AsSpan(4), 2);
        BinaryPrimitives.WriteInt32LittleEndian(info.AsSpan(8), 1);
        info[12] = 1;
        info[14] = 4;
        info[32] = 2;
        info[40] = 1; // DIB index 0 maps to entry 1, index 1 to entry 0.
        setup.Guest.Write(new(Data, 0x400), info);
        setup.Guest.Write(new(Data, 0x500), [0x01, 0, 0, 0]);
        var code = new List<byte> { 0xBA, 0xEF, 0xBE };
        setup.EmitCall(code, "GetObject", palette, 2, Data, 0x380);
        setup.EmitCall(code, "SetPaletteEntries", palette, 1, 2, Data, 0x360);
        setup.EmitCall(code, "GetPaletteEntries", palette, 0, 3, Data, 0x390);
        setup.EmitCall(code, "SelectPalette", 0x103, palette, 0);
        setup.EmitCall(code, "RealizePalette", 0x103);
        setup.EmitCall(code, "CreateDIBitmap", 0x103, Data, 0x400, 0, 4, Data, 0x500, Data, 0x400, 1);
        var end = setup.Run(code);
        Assert.AreEqual((ushort)2, setup.Word(0x380));
        CollectionAssert.AreEqual(new uint[] { 2, 1, 2, Win16Drawing.DefaultPaletteHandle, 0 },
            setup.Calls.Take(5).Select(c => c.Returned).ToArray());
        CollectionAssert.AreEqual(new byte[] { 10, 20, 30, 0, 70, 80, 90, 1 }, setup.Guest.Read(new(Data, 0x390), 8));
        CollectionAssert.AreEqual(new byte[] { 70, 80, 90, 10, 20, 30 }, drawing.CopyBitmapPixels(end.Ax));
        Assert.IsTrue(setup.Calls.All(call => call.After.Dx == 0xBEEF));
        AssertFamilyReturns(setup);
        Assert.AreEqual((ushort)0, api.SetPaletteEntries(Win16Drawing.DefaultPaletteHandle, 0, 1, new(Data, 0x360)));
        Assert.AreEqual((ushort)20, api.GetPaletteEntries(Win16Drawing.DefaultPaletteHandle, 0, 99, new(Data, 0x600)));
        Assert.Throws<InvalidOperationException>(() => api.SetPaletteEntries(palette, 0, 2, new(Data, 4090)));
        info[41] = 1; // Index 257 must not truncate to a byte.
        setup.Guest.Write(new(Data, 0x400), info);
        Assert.Throws<InvalidDataException>(() => api.CreateDIBitmap(0x103, new(Data, 0x400), 4, new(Data, 0x500), new(Data, 0x400), 1));
        Assert.AreEqual(1, drawing.LiveBitmapCount);
        Assert.IsTrue(drawing.DeleteObject(end.Ax));
    }
}
