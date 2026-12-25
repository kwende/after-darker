using AfterDarker.Core.Ne;
using AfterDarker.Core.Win16;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    [TestMethod]
    public void CreatePaletteCopiesColorsAndFlagsThroughAPascalFarCall()
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        var source = new FarPointer16(Data, 0x381);
        setup.Guest.Write(source, [
            0, 3, 3, 0,             // Version 0300h, three entries
            0xFF, 0x20, 0x80, 1,    // PC_RESERVED
            0x91, 0x00, 0x00, 2,    // PC_EXPLICIT
            0x30, 0x42, 0xFE, 4]);  // PC_NOCOLLAPSE
        var code = new List<byte> { 0xBA, 0xEF, 0xBE }; // DX=BEEF survives the WORD return
        setup.EmitCall(code, "CreatePalette", source.Selector, source.Offset);
        code.AddRange([0xC6, 0x06, 0x85, 0x03, 0x00]); // Overwrite first red byte in guest memory.
        var end = setup.Run(code);
        var call = setup.Calls.Single();
        Assert.AreEqual(new NeImport("GDI", 360, null), call.Binding.Import);
        Assert.AreEqual(4, call.Binding.ArgumentBytes);
        CollectionAssert.AreEqual(new ushort[] { Data, 0x381 }, call.Arguments.ToArray());
        Assert.AreNotEqual((ushort)0, end.Ax);
        Assert.AreEqual((ushort)0xBEEF, end.Dx);
        AssertFamilyReturns(setup);
        Assert.AreEqual((byte)0, setup.Guest.Read(new(Data, 0x385), 1)[0]);
        PaletteEntry16[] expected = [new(0xFF, 0x20, 0x80, 1), new(0x91, 0, 0, 2), new(0x30, 0x42, 0xFE, 4)];
        var copy = drawing.CopyPaletteEntries(end.Ax)!;
        CollectionAssert.AreEqual(expected, copy);
        copy[0] = default;
        CollectionAssert.AreEqual(expected, drawing.CopyPaletteEntries(end.Ax)!);
        Assert.AreEqual(0L, drawing.OperationCount);
        Assert.AreEqual(1, drawing.LivePaletteCount);
        Assert.IsTrue(setup.Services.DeleteObject(end.Ax));
        Assert.IsFalse(setup.Services.DeleteObject(end.Ax));
        Assert.IsNull(drawing.CopyPaletteEntries(end.Ax));
        Assert.AreEqual(0, drawing.LivePaletteCount);
    }

    [TestMethod]
    public void FullPaletteFitsExactlyAtTheSegmentBoundaryAndDeleteObjectRetiresIt()
    {
        using var setup = new Probe(drawing: true);
        const ushort start = 4096 - (4 + 256 * 4);
        setup.Guest.Write(new(Data, start), [0, 3, 0, 1]);
        var code = new List<byte>();
        setup.EmitCall(code, "CreatePalette", Data, start);
        code.Add(0x50); // PUSH AX
        setup.EmitCall(code, "DeleteObject");
        setup.Run(code);
        Assert.AreNotEqual(0u, setup.Calls[0].Returned);
        Assert.AreEqual(setup.Calls[0].After.Ax, setup.Calls[1].Arguments.Single());
        Assert.AreEqual(1u, setup.Calls[1].Returned);
        Assert.AreEqual(1, setup.Services.State.Drawing!.PeakPaletteCount);
        Assert.AreEqual(0, setup.Services.State.Drawing.LivePaletteCount);
        AssertFamilyReturns(setup);
    }

    [TestMethod]
    [DataRow(0x0200, 1)]
    [DataRow(0x0300, 0)]
    [DataRow(0x0300, 257)]
    [DataRow(0x0300, 65535)]
    public void UnsupportedPaletteHeadersReturnNullBeforeReadingEntries(int version, int count)
    {
        using var setup = new Probe(drawing: true);
        setup.Guest.Write(new(Data, 4092), [(byte)version, (byte)(version >> 8), (byte)count, (byte)(count >> 8)]);
        var code = new List<byte>();
        setup.EmitCall(code, "CreatePalette", Data, 4092);
        setup.EmitCall(code, "CreatePalette", 0, 0);
        setup.Run(code);
        Assert.IsTrue(setup.Calls.All(c => c.After.Ax == 0));
        Assert.AreEqual(0, setup.Services.State.Drawing!.PeakPaletteCount);
        AssertFamilyReturns(setup);
    }

    [TestMethod]
    [DataRow(Data, 4093)] // partial header
    [DataRow(Data, 4096 - 1027)] // last entry lacks its flags byte
    [DataRow(0xFFF8, 0)] // unmapped selector
    public void InvalidPaletteStorageStopsBeforePublishingAHandle(int selector, int offset)
    {
        using var setup = new Probe(drawing: true);
        setup.Guest.Write(new(Data, 4096 - 1027), [0, 3, 0, 1]);
        var code = new List<byte>();
        setup.EmitCall(code, "CreatePalette", (ushort)selector, (ushort)offset);
        var error = Assert.Throws<InvalidOperationException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, "GDI!CreatePalette (#360)");
        StringAssert.Contains(error.Message, "Invalid guest read");
        Assert.AreEqual(0, setup.Calls.Count);
        Assert.AreEqual(0, setup.Services.State.Drawing!.PeakPaletteCount);
    }

    [TestMethod]
    public void PaletteCapacityIsPerGuestAndRetiredHandlesAreReusable()
    {
        using var setup = new Probe(drawing: true);
        var api = setup.Services;
        var drawing = api.State.Drawing!;
        var source = new FarPointer16(Data, 0x380);
        setup.Guest.Write(source, [0, 3, 1, 0, 1, 2, 3, 0]);
        ushort[] handles = Enumerable.Range(0, 64).Select(_ => api.CreatePalette(source)).ToArray();
        Assert.AreEqual(64, handles.Distinct().Count());
        Assert.IsFalse(handles.Contains((ushort)0));
        Assert.AreEqual((ushort)0, api.CreatePalette(source));
        Assert.AreEqual(64, drawing.LivePaletteCount);
        Assert.AreEqual(64, drawing.PeakPaletteCount);
        Assert.Throws<ArgumentException>(() => drawing.Register(handles[0], setup.Surface));
        Assert.IsTrue(api.DeleteObject(handles[0]));
        setup.Guest.Write(source, [0, 3, 1, 0, 4, 5, 6, 1]);
        Assert.AreEqual(handles[0], api.CreatePalette(source));
        Assert.AreEqual(new PaletteEntry16(4, 5, 6, 1), drawing.CopyPaletteEntries(handles[0])!.Single());
        Assert.AreEqual(new PaletteEntry16(1, 2, 3, 0), drawing.CopyPaletteEntries(handles[1])!.Single());
        foreach (var handle in handles) Assert.IsTrue(api.DeleteObject(handle));
        Assert.AreEqual(0, drawing.LivePaletteCount);
    }

    [TestMethod]
    public void StockPaletteQueryReturnsStableHandleWithoutAllocatingOrDrawing()
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        var code = new List<byte> { 0xBA, 0xEF, 0xBE }; // DX=BEEF survives both WORD replies.
        setup.EmitCall(code, "GetStockObject", 15);
        code.AddRange([0x68, 0x03, 0x01, 0x50]); // PUSH 0103h / PUSH AX
        setup.EmitCall(code, "SelectPalette", 0);
        code.Add(0x50); // PUSH AX
        setup.EmitCall(code, "DeleteObject");
        setup.EmitCall(code, "GetStockObject", 15);
        setup.Run(code);
        var get = setup.Calls[0];
        var select = setup.Calls[1];
        const ushort stock = Win16Drawing.DefaultPaletteHandle;
        Assert.AreEqual(new NeImport("GDI", 87, null), get.Binding.Import);
        Assert.AreEqual(stock, get.After.Ax);
        Assert.AreEqual(new NeImport("USER", 282, null), select.Binding.Import);
        Assert.AreEqual(6, select.Binding.ArgumentBytes);
        CollectionAssert.AreEqual(new ushort[] { 0x103, stock, 0 }, select.Arguments.ToArray());
        Assert.AreEqual(stock, select.After.Ax);
        Assert.AreEqual(1u, setup.Calls[2].Returned);
        Assert.AreEqual(stock, setup.Calls[3].After.Ax);
        Assert.IsTrue(setup.Calls.All(c => c.After.Dx == 0xBEEF));
        AssertFamilyReturns(setup);
        Assert.AreEqual((stock, false), drawing.PaletteSelection(0x103));
        Assert.AreEqual(0, drawing.PeakPaletteCount);
        Assert.AreEqual(0L, drawing.OperationCount);
        Assert.AreEqual(0L, setup.Surface.Revision);
        Assert.Throws<ArgumentException>(() => drawing.Register(stock, setup.Surface));
    }

    [TestMethod]
    [DataRow(0, false)]
    [DataRow(1, true)]
    [DataRow(65535, true)]
    public void SelectPaletteReturnsPreviousHandleAndDecodesWin16Bool(int flag, bool background)
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        var input = new FarPointer16(Data, 0x380);
        setup.Guest.Write(input, [0, 3, 1, 0, 1, 2, 3, 0]);
        ushort first = setup.Services.CreatePalette(input);
        ushort second = setup.Services.CreatePalette(input);
        var code = new List<byte>();
        setup.EmitCall(code, "SelectPalette", 0x103, first, 0);
        setup.EmitCall(code, "SelectPalette", 0x103, second, (ushort)flag);
        setup.EmitCall(code, "SelectPalette", 0x103, 0, 0);
        setup.EmitCall(code, "SelectPalette", 0x103, Win16Drawing.BlackPenHandle, 0);
        setup.EmitCall(code, "SelectPalette", 0xFFFF, first, 0);
        setup.Run(code);
        CollectionAssert.AreEqual(new ushort[] { Win16Drawing.DefaultPaletteHandle, first, 0, 0, 0 },
            setup.Calls.Select(call => call.After.Ax).ToArray());
        AssertFamilyReturns(setup);
        Assert.AreEqual((second, background), drawing.PaletteSelection(0x103));
        Assert.IsTrue(drawing.DeleteObject(first));
        Assert.AreEqual((ushort)0, drawing.SelectPalette(0x103, first, false));
        Assert.IsFalse(drawing.DeleteObject(second));
        Assert.AreEqual(second, drawing.SelectPalette(0x103, Win16Drawing.DefaultPaletteHandle, false));
        Assert.IsTrue(drawing.DeleteObject(second));
        Assert.AreEqual(0, drawing.LivePaletteCount);
        Assert.AreEqual(0L, setup.Surface.Revision);
    }

    [TestMethod]
    public void PaletteCanBeSelectedBySeveralDcsOnOneDisplayUntilTheLastSelectionIsReleased()
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        var input = new FarPointer16(Data, 0x380);
        setup.Guest.Write(input, [0, 3, 1, 0, 1, 2, 3, 0]);
        ushort owned = setup.Services.CreatePalette(input);
        const ushort stock = Win16Drawing.DefaultPaletteHandle;
        Assert.AreEqual(stock, drawing.SelectPalette(0x103, owned, true));
        ushort memory = drawing.CreateCompatibleDC(0x103);
        ushort screen = drawing.GetDC(0);
        Assert.AreEqual(stock, drawing.SelectPalette(memory, owned, false));
        Assert.AreEqual(stock, drawing.SelectPalette(screen, owned, false));
        Assert.AreEqual((owned, true), drawing.PaletteSelection(0x103));
        Assert.AreEqual((owned, false), drawing.PaletteSelection(memory));
        drawing.Register(0x104, new(5, 5));
        Assert.AreEqual((ushort)0, drawing.SelectPalette(0x104, owned, true));
        Assert.AreEqual((stock, false), drawing.PaletteSelection(0x104));
        Assert.AreEqual(owned, drawing.SelectPalette(0x103, stock, false));
        Assert.IsFalse(drawing.DeleteObject(owned));
        Assert.IsTrue(drawing.ReleaseDC(0, screen));
        Assert.IsFalse(drawing.DeleteObject(owned));
        Assert.IsTrue(drawing.DeleteDC(memory));
        Assert.IsTrue(drawing.DeleteObject(owned));
        ushort fresh = drawing.GetDC(0);
        Assert.AreEqual((stock, false), drawing.PaletteSelection(fresh));
        Assert.IsTrue(drawing.ReleaseDC(0, fresh));
        Assert.AreEqual(0, drawing.LivePaletteCount);
    }

    [TestMethod]
    public void SelectPaletteRemainsDisabledWithoutDrawing()
    {
        using var setup = new Probe();
        var code = new List<byte>();
        setup.EmitCall(code, "SelectPalette", 0x103, Win16Drawing.DefaultPaletteHandle, 0);
        var error = Assert.Throws<NotSupportedException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, "USER!SelectPalette (#282)");
    }

    [TestMethod]
    public void CreatePaletteRemainsDisabledWithoutDrawing()
    {
        using var setup = new Probe();
        var code = new List<byte>();
        setup.EmitCall(code, "CreatePalette", 0, 0);
        var error = Assert.Throws<NotSupportedException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, "GDI!CreatePalette (#360)");
    }
}
