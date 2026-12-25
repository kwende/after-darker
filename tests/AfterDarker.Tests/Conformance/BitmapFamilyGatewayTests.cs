using AfterDarker.Core.Ne;
using AfterDarker.Core.Win16;
using AfterDarker.Tests.Fixtures;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    [TestMethod]
    [DataRow("CreateRectRgnIndirect", 2)]
    [DataRow("CreateEllipticRgnIndirect", 3)]
    public void RegionFarPointerHandleAndBoolTravelThroughTheGuestStack(string create, int complexity)
    {
        using var setup = new Probe(drawing: true);
        setup.Guest.Write(new(Data, 0x350), new Rectangle16(-2, -1, 7, 5).Encode());
        var code = new List<byte> { 0xBA, 0x78, 0x56 };
        setup.EmitCall(code, create, Data, 0x350);
        code.AddRange([0x89, 0xC3, 0x68, 3, 1, 0x53]); // Save AX in BX; push HDC, returned region.
        setup.EmitCall(code, "SelectClipRgn"); code.AddRange([0xA3, 0x20, 0]);
        code.Add(0x53); setup.EmitCall(code, "DeleteObject");
        var final = setup.Run(code);
        Assert.AreEqual((ushort)complexity, setup.Word(0x20)); Assert.AreEqual((ushort)1, final.Ax);
        Assert.AreEqual((ushort)0x5678, final.Dx); Assert.AreEqual((ushort)0x1000, final.Sp);
        Assert.AreEqual(0, setup.Services.State.Drawing!.LiveRegionCount);
        AssertFamilyReturns(setup);
    }

    [TestMethod]
    [DataRow(-1, 4, 0)]
    [DataRow(4, -1, 1)]
    [DataRow(2, 2, 1)]
    public void EmptyRectangleUsesSignedBoundsWithoutChangingGuestMemory(int left, int right, int empty)
    {
        using var setup = new Probe(); byte[] rectangle = new Rectangle16((short)left, -2, (short)right, 3).Encode();
        setup.Guest.Write(new(Data, 0x350), rectangle);
        var code = new List<byte> { 0xBA, 0x78, 0x56 }; setup.EmitCall(code, "IsRectEmpty", Data, 0x350);
        var final = setup.Run(code);
        Assert.AreEqual((ushort)empty, final.Ax); Assert.AreEqual((ushort)0x5678, final.Dx);
        CollectionAssert.AreEqual(rectangle, setup.Guest.Read(new(Data, 0x350), 8)); AssertFamilyReturns(setup);
    }

    [TestMethod]
    public void PolygonReadsSignedPointArrayAndWhiteStockPenWithoutMovingCurrentPoint()
    {
        using var setup = new Probe(drawing: true);
        setup.Guest.Write(new(Data, 0x350), new byte[] { 0xFE, 0xFF, 1, 0, 6, 0, 1, 0, 3, 0, 5, 0 });
        setup.Services.MoveTo(0x103, 7, 4);
        var code = new List<byte> { 0xBA, 0x78, 0x56 };
        setup.EmitCall(code, "GetStockObject", 6); code.AddRange([0x68, 3, 1, 0x50]); setup.EmitCall(code, "SelectObject");
        setup.EmitCall(code, "Polygon", 0x103, Data, 0x350, 3);
        var final = setup.Run(code);
        Assert.AreEqual((ushort)1, final.Ax); Assert.AreEqual((ushort)0x5678, final.Dx);
        Assert.IsTrue(setup.Surface.CopyRgb().Any(value => value != 0));
        Assert.AreEqual(0x00040007u, setup.Services.MoveTo(0x103, 0, 0)); AssertFamilyReturns(setup);
    }

    [TestMethod]
    [DataRow("IsRectEmpty")]
    [DataRow("CreateRectRgnIndirect")]
    [DataRow("CreateEllipticRgnIndirect")]
    [DataRow("Polygon")]
    public void InvalidStructurePointerFailsBeforeObjectAllocationOrRasterMutation(string name)
    {
        using var setup = new Probe(drawing: true); var code = new List<byte>();
        setup.EmitCall(code, name, name == "Polygon" ? new ushort[] { 0x103, Data, 0xFFE, 3 } : new ushort[] { Data, 0xFFE });
        var failure = Assert.Throws<InvalidOperationException>(() => setup.Run(code)); StringAssert.Contains(failure.Message, name);
        Assert.AreEqual(0L, setup.Surface.Revision); Assert.AreEqual(0, setup.Services.State.Drawing!.LiveRegionCount);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void LoadBitmapResolvesNumericOrNamedIdentityAndGuestDeletesReturnedObject(bool named)
    {
        using var setup = new Probe(drawing: true, resources: new(DllData, BitmapResourceFixture.Catalog()));
        setup.Guest.Write(new(Data, 0x350), "sprite\0"u8.ToArray());
        var code = new List<byte> { 0xBA, 0x78, 0x56 };
        setup.EmitCall(code, "LoadBitmap", DllData, named ? Data : (ushort)0, named ? (ushort)0x350 : (ushort)1);
        code.AddRange([0xA3, 0x20, 0, 0x50]); setup.EmitCall(code, "DeleteObject");
        var final = setup.Run(code);
        Assert.AreNotEqual((ushort)0, setup.Word(0x20)); Assert.AreEqual((ushort)1, final.Ax);
        Assert.AreEqual((ushort)0x5678, final.Dx); Assert.AreEqual(0, setup.Services.State.Drawing!.LiveBitmapCount);
        AssertFamilyReturns(setup);
    }

    [TestMethod]
    public void MissingResourceReturnsNullAndBadNamePointerFailsBeforeAllocation()
    {
        using var setup = new Probe(drawing: true, resources: new(DllData, BitmapResourceFixture.Catalog()));
        Assert.AreEqual((ushort)0, setup.Services.LoadBitmap(DllData, new(0, 99)));
        Assert.AreEqual((ushort)0, setup.Services.LoadBitmap(999, new(0, 1)));
        var code = new List<byte>(); setup.EmitCall(code, "LoadBitmap", DllData, 0xFFFF, 10);
        Assert.Throws<InvalidOperationException>(() => setup.Run(code));
        Assert.AreEqual(0, setup.Services.State.Drawing!.LiveBitmapCount);
    }

    [TestMethod]
    public void DcColorsReturnDwordValuesAndBackgroundModeReturnsAWord()
    {
        using var setup = new Probe(drawing: true); var code = new List<byte>();
        setup.EmitCall(code, "SetTextColor", 0x103, 0x0233, 0x2211);
        setup.EmitCall(code, "SetTextColor", 0x103, 0, 0); code.AddRange([0xA3, 0x20, 0, 0x89, 0x16, 0x22, 0]);
        setup.EmitCall(code, "SetBkColor", 0x103, 0x0266, 0x5544);
        setup.EmitCall(code, "SetBkColor", 0x103, 0, 0); code.AddRange([0xA3, 0x24, 0, 0x89, 0x16, 0x26, 0]);
        setup.EmitCall(code, "SetBkMode", 0x103, 1); code.AddRange([0xA3, 0x28, 0]);
        setup.EmitCall(code, "SetBkMode", 0x103, 0xFFFF);
        var final = setup.Run(code);
        Assert.AreEqual((ushort)0x2211, setup.Word(0x20)); Assert.AreEqual((ushort)0x33, setup.Word(0x22));
        Assert.AreEqual((ushort)0x5544, setup.Word(0x24)); Assert.AreEqual((ushort)0x66, setup.Word(0x26));
        Assert.AreEqual((ushort)2, setup.Word(0x28)); Assert.AreEqual((ushort)0, final.Ax);
        Assert.AreEqual((ushort)1, setup.Services.SetBkMode(0x103, 2)); AssertFamilyReturns(setup);
    }

    [TestMethod]
    public void StretchModeExchangesOneWordAndRejectsBadInputsWithoutDrawing()
    {
        using var setup = new Probe(drawing: true);
        var code = new List<byte> { 0xBA, 0xEF, 0xBE }; // MOV DX,BEEF
        (ushort Hdc, ushort Mode, ushort Previous)[] requests =
        [
            (0x103, 3, 1), (0x103, 3, 3), (0x103, 2, 3),
            (0x103, 0, 0), (0x103, 4, 0), (0x103, 0xFFFF, 0),
            (0, 1, 0), (0xFFFF, 3, 0), (0x103, 1, 2)
        ];
        foreach (var request in requests)
            setup.EmitCall(code, "SetStretchBltMode", request.Hdc, request.Mode);
        var before = setup.Surface.CopyRgb();
        setup.Run(code);
        Assert.AreEqual(requests.Length, setup.Calls.Count);
        for (int i = 0; i < requests.Length; i++)
        {
            var call = setup.Calls[i];
            Assert.AreEqual(new NeImport("GDI", 7, null), call.Binding.Import);
            Assert.AreEqual(Win16CallingConvention.Pascal, call.Binding.CallingConvention);
            Assert.AreEqual(4, call.Binding.ArgumentBytes);
            CollectionAssert.AreEqual(new[] { requests[i].Hdc, requests[i].Mode }, call.Arguments.ToArray());
            Assert.AreEqual(requests[i].Previous, call.After.Ax);
            Assert.AreEqual((ushort)0xBEEF, call.After.Dx);
        }
        AssertFamilyReturns(setup);
        CollectionAssert.AreEqual(before, setup.Surface.CopyRgb());
        Assert.AreEqual(0L, setup.Services.State.Drawing!.OperationCount);
    }

    [TestMethod]
    public void StretchModeStaysWithItsDcAcrossBitmapSelectionAndResetsOnReuse()
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        Assert.AreEqual((ushort)1, drawing.SetStretchBltMode(0x103, 2));
        ushort memory = drawing.CreateCompatibleDC(0x103);
        ushort other = drawing.CreateCompatibleDC(memory);
        ushort screen = drawing.GetDC(0);
        Assert.AreEqual((ushort)1, drawing.SetStretchBltMode(memory, 3));
        Assert.AreEqual((ushort)1, drawing.SetStretchBltMode(screen, 3));
        ushort bitmap = drawing.CreateCompatibleBitmap(0x103, 3, 2);
        Assert.AreEqual(Win16Drawing.DefaultBitmapHandle, drawing.SelectObject(memory, bitmap));
        Assert.AreEqual((ushort)3, drawing.SetStretchBltMode(memory, 2));
        Assert.AreEqual(bitmap, drawing.SelectObject(memory, Win16Drawing.DefaultBitmapHandle));
        Assert.AreEqual(Win16Drawing.DefaultBitmapHandle, drawing.SelectObject(other, bitmap));
        Assert.AreEqual((ushort)1, drawing.SetStretchBltMode(other, 3));
        Assert.AreEqual((ushort)2, drawing.SetStretchBltMode(memory, 3));
        Assert.AreEqual((ushort)2, drawing.SetStretchBltMode(0x103, 1));

        Assert.IsTrue(drawing.DeleteDC(other));
        Assert.IsTrue(drawing.DeleteObject(bitmap));
        Assert.IsTrue(drawing.DeleteDC(memory));
        Assert.IsTrue(drawing.ReleaseDC(0, screen));
        Assert.AreEqual((ushort)0, drawing.SetStretchBltMode(memory, 1));
        Assert.AreEqual((ushort)0, drawing.SetStretchBltMode(screen, 1));
        Assert.AreEqual(memory, drawing.CreateCompatibleDC(0x103));
        Assert.AreEqual(screen, drawing.GetDC(0));
        Assert.AreEqual((ushort)1, drawing.SetStretchBltMode(memory, 2));
        Assert.AreEqual((ushort)1, drawing.SetStretchBltMode(screen, 2));
        Assert.IsTrue(drawing.DeleteDC(memory));
        Assert.IsTrue(drawing.ReleaseDC(0, screen));
    }

    private static void AssertFamilyReturns(Probe setup)
    {
        foreach (var call in setup.Calls)
        {
            Assert.AreEqual(call.Before.Sp + 4 + call.Binding.ArgumentBytes, (int?)call.After.Sp);
            Assert.AreEqual(Code, call.After.Cs); Assert.AreEqual(Data, call.After.Ds); Assert.AreEqual(Stack, call.After.Ss);
            Assert.AreEqual(call.Before.Es, call.After.Es); Assert.AreEqual(call.Before.Bp, call.After.Bp);
        }
        Assert.AreEqual((ushort)0x1000, setup.Calls[^1].After.Sp);
    }
}
