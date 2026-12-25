using AfterDarker.Core.Ne;
using AfterDarker.Core.Win16;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    [TestMethod]
    [DataRow(2, 1)]   // TECHNOLOGY = DT_RASDISPLAY
    [DataRow(8, 8)]   // HORZRES
    [DataRow(10, 6)]  // VERTRES
    [DataRow(12, 24)] // BITSPIXEL
    [DataRow(14, 1)]  // PLANES
    [DataRow(104, 0)] // SIZEPALETTE
    public void GetDeviceCapsReturnsGuestDisplayPropertiesThroughPascalCalls(int index, int expected)
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        drawing.SetWindowOrg(0x103, -3, 2);
        var code = new List<byte> { 0xBA, 0xEF, 0xBE }; // DX=BEEF survives the int return.
        setup.EmitCall(code, "GetDeviceCaps", 0x103, (ushort)index);
        var end = setup.Run(code);
        var call = setup.Calls.Single();
        Assert.AreEqual(new NeImport("GDI", 80, null), call.Binding.Import);
        Assert.AreEqual(4, call.Binding.ArgumentBytes);
        CollectionAssert.AreEqual(new ushort[] { 0x103, (ushort)index }, call.Arguments.ToArray());
        Assert.AreEqual((ushort)expected, end.Ax);
        Assert.AreEqual((ushort)0xBEEF, end.Dx);
        AssertFamilyReturns(setup);
        Assert.AreEqual(0x0002FFFDu, drawing.GetWindowOrg(0x103));
        Assert.AreEqual(0L, drawing.OperationCount);
        Assert.AreEqual(0L, setup.Surface.Revision);
    }

    [TestMethod]
    public void CompatibleDcsKeepTheirSourceDisplayAcrossBitmapSelection()
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        drawing.Register(0x104, new(321, 239));
        ushort primary = drawing.CreateCompatibleDC(0);
        ushort memory = drawing.CreateCompatibleDC(0x104);
        Assert.AreEqual((short)8, drawing.GetDeviceCaps(primary, 8));
        Assert.AreEqual((short)321, drawing.GetDeviceCaps(memory, 8));
        Assert.AreEqual((short)24, drawing.GetDeviceCaps(memory, 12));
        ushort bitmap = drawing.CreateCompatibleBitmap(0x104, 5, 3);
        Assert.AreEqual(Win16Drawing.DefaultBitmapHandle, drawing.SelectObject(memory, bitmap));
        ushort child = drawing.CreateCompatibleDC(memory);
        Assert.AreEqual((short)239, drawing.GetDeviceCaps(memory, 10));
        Assert.IsTrue(drawing.DeleteDC(memory));
        Assert.IsTrue(drawing.DeleteObject(bitmap));
        Assert.AreEqual((short)321, drawing.GetDeviceCaps(child, 8));
        Assert.Throws<NotSupportedException>(() => drawing.GetDeviceCaps(memory, 10));
    }

    [TestMethod]
    public void CompatibleDcWithoutARegisteredDisplayCannotInventResolution()
    {
        var drawing = new Win16Drawing();
        ushort memory = drawing.CreateCompatibleDC(0);
        Assert.AreNotEqual((ushort)0, memory);
        var error = Assert.Throws<NotSupportedException>(() => drawing.GetDeviceCaps(memory, 8));
        StringAssert.Contains(error.Message, "requires a guest display");
    }

    [TestMethod]
    [DataRow(0x103, -1, "index -1 for HDC 0103")]
    [DataRow(0x103, 16, "index 16 for HDC 0103")]
    [DataRow(0, 8, "Unknown HDC 0000")]
    [DataRow(0xFFFE, 10, "Unknown HDC FFFE")]
    public void GetDeviceCapsRejectsUnknownIndicesAndHandles(int hdc, int index, string reason)
    {
        using var setup = new Probe(drawing: true);
        var code = new List<byte>();
        setup.EmitCall(code, "GetDeviceCaps", (ushort)hdc, unchecked((ushort)index));
        var error = Assert.Throws<InvalidOperationException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, "GDI!GetDeviceCaps (#80)");
        StringAssert.Contains(error.Message, reason);
        Assert.AreEqual(0, setup.Calls.Count);
    }

    [TestMethod]
    public void GetDeviceCapsRemainsDisabledWithoutDrawing()
    {
        using var setup = new Probe();
        var code = new List<byte>();
        setup.EmitCall(code, "GetDeviceCaps", 0x103, 8);
        var error = Assert.Throws<NotSupportedException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, "GDI!GetDeviceCaps (#80)");
    }
}
