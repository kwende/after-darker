using AfterDarker.Core.Ne;
using AfterDarker.Core.Win16;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    [TestMethod]
    public void GuestBorrowsQueriesAndReleasesScreenDcThroughPascalCalls()
    {
        using var setup = new Probe(drawing: true);
        var code = new List<byte> { 0xBA, 0xEF, 0xBE }; // DX=BEEF across all WORD returns.
        setup.EmitCall(code, "GetDC", 0);
        code.AddRange([0x89, 0xC6, 0x56]); // MOV SI,AX / PUSH SI
        setup.EmitCall(code, "GetDeviceCaps", 12);
        foreach (ushort hwnd in new ushort[] { 0xFFFE, 0, 0 })
        {
            code.AddRange([0x68, (byte)hwnd, (byte)(hwnd >> 8), 0x56]); // PUSH hwnd / PUSH SI
            setup.EmitCall(code, "ReleaseDC");
        }
        setup.EmitCall(code, "GetDC", 0xFFFF); // This guest has no windows.
        setup.Run(code);
        var acquire = setup.Calls[0];
        Assert.AreEqual(new NeImport("USER", 66, null), acquire.Binding.Import);
        Assert.AreEqual(2, acquire.Binding.ArgumentBytes);
        Assert.AreEqual((ushort)0, acquire.Arguments.Single());
        ushort hdc = acquire.After.Ax;
        Assert.AreNotEqual((ushort)0, hdc);
        Assert.AreNotEqual((ushort)0x103, hdc);
        CollectionAssert.AreEqual(new ushort[] { hdc, 12 }, setup.Calls[1].Arguments.ToArray());
        Assert.AreEqual(24u, setup.Calls[1].Returned);
        var release = setup.Calls[3];
        Assert.AreEqual(new NeImport("USER", 68, null), release.Binding.Import);
        Assert.AreEqual(4, release.Binding.ArgumentBytes);
        CollectionAssert.AreEqual(new ushort[] { 0, hdc }, release.Arguments.ToArray());
        CollectionAssert.AreEqual(new ushort[] { 0, 1, 0, 0 }, setup.Calls.Skip(2).Select(c => c.After.Ax).ToArray());
        Assert.IsTrue(setup.Calls.All(c => c.After.Dx == 0xBEEF));
        AssertFamilyReturns(setup);
        Assert.AreEqual(0, setup.Services.State.Drawing!.LiveScreenDcCount);
        Assert.AreEqual(1, setup.Services.State.Drawing.PeakScreenDcCount);
    }

    [TestMethod]
    public void ScreenDcSharesDisplayPixelsAndKeepsIndependentDrawingAttributes()
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        drawing.Register(0x104, new(99, 33));
        drawing.SetWindowOrg(0x103, 2, 1);
        drawing.SetROP2(0x103, 7);
        ushort empty = drawing.CreateRegion(new(0, 0, 0, 0), false);
        drawing.SelectClipRgn(0x103, empty);
        Assert.IsTrue(drawing.DeleteObject(empty));
        ushort screen = drawing.GetDC(0);
        Assert.AreEqual((short)8, drawing.GetDeviceCaps(screen, 8));
        Assert.AreEqual(0u, drawing.GetWindowOrg(screen));
        Assert.AreEqual((ushort)13, drawing.SetROP2(screen, 6));
        drawing.SetPixel(screen, 0, 0, 0x0000FF);
        CollectionAssert.AreEqual(new byte[] { 255, 0, 0 }, setup.Surface.CopyRgb()[..3]);
        Assert.AreEqual(uint.MaxValue, drawing.SetPixel(0x103, 2, 1, 0xFFFFFF));
        ushort brush = drawing.CreateSolidBrush(0xFFFFFF);
        drawing.SelectObject(screen, brush);
        drawing.SetWindowOrg(screen, -5, -1);
        Assert.IsFalse(drawing.DeleteObject(brush));
        Assert.IsTrue(drawing.ReleaseDC(0, screen));
        Assert.IsTrue(drawing.DeleteObject(brush));
        Assert.Throws<NotSupportedException>(() => drawing.GetDeviceCaps(screen, 8));
        Assert.AreEqual(0x00010002u, drawing.GetWindowOrg(0x103));
        Assert.AreEqual((ushort)7, drawing.SetROP2(0x103, 13));
        ushort reused = drawing.GetDC(0);
        Assert.AreEqual(screen, reused);
        Assert.AreEqual(0u, drawing.GetWindowOrg(reused));
        Assert.AreEqual((ushort)13, drawing.SetROP2(reused, 13));
        Assert.AreEqual(Win16Drawing.WhiteBrushHandle, drawing.SelectObject(reused, Win16Drawing.BlackBrushHandle));
        Assert.IsTrue(drawing.ReleaseDC(0, reused));
        CollectionAssert.AreEqual(new byte[] { 255, 0, 0 }, setup.Surface.CopyRgb()[..3]);
    }

    [TestMethod]
    public void ScreenDcPoolIsPerGuestAndOnlyReleaseDcCanReturnItsHandles()
    {
        using var setup = new Probe(drawing: true);
        var drawing = setup.Services.State.Drawing!;
        var handles = Enumerable.Range(0, 5).Select(_ => drawing.GetDC(0)).ToArray();
        Assert.AreEqual(5, handles.Distinct().Count());
        Assert.IsFalse(handles.Contains((ushort)0));
        Assert.AreEqual((ushort)0, drawing.GetDC(0));
        Assert.AreEqual(5, drawing.PeakScreenDcCount);
        Assert.AreEqual(0, drawing.LiveMemoryDcCount);
        var other = new Win16Drawing();
        Assert.AreEqual((ushort)0, other.GetDC(0));
        other.Register(1, new(1, 1));
        Assert.AreEqual(handles[0], other.GetDC(0));
        Assert.Throws<ArgumentException>(() => drawing.Register(handles[0], setup.Surface));
        ushort memory = drawing.CreateCompatibleDC(handles[0]);
        Assert.IsFalse(drawing.ReleaseDC(0, memory));
        Assert.IsFalse(drawing.ReleaseDC(0, 0x103));
        Assert.IsFalse(drawing.ReleaseDC(0, 0));
        Assert.IsFalse(drawing.DeleteDC(handles[0]));
        Assert.IsFalse(drawing.DeleteObject(handles[0]));
        Assert.AreEqual(5, drawing.LiveScreenDcCount);
        foreach (ushort handle in handles) Assert.IsTrue(drawing.ReleaseDC(0, handle));
        Assert.AreEqual(0, drawing.LiveScreenDcCount);
        Assert.AreEqual(1, other.LiveScreenDcCount);
        Assert.AreEqual((short)8, drawing.GetDeviceCaps(memory, 8));
        Assert.IsTrue(drawing.DeleteDC(memory));
    }

    [TestMethod]
    [DataRow("GetDC")]
    [DataRow("ReleaseDC")]
    public void ScreenDcImportsRequireDrawing(string name)
    {
        using var setup = new Probe();
        var code = new List<byte>();
        setup.EmitCall(code, name);
        var error = Assert.Throws<NotSupportedException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, "USER!" + name);
        Assert.AreEqual(0, setup.Calls.Count);
    }
}
