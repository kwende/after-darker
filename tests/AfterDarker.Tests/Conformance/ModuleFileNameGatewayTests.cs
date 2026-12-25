using AfterDarker.Core.Ne;
using AfterDarker.Tutorials.Fixtures;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    private static Probe FileNameProbe()
    {
        var bytes = RelocationDemo.Create();
        var catalog = new NeResourceCatalog(bytes, NeReader.Read(bytes));
        var setup = new Probe(resources: new(DllData, catalog) { GuestPath = @"C:\AFTERDRK\SAVER.AD" });
        // The original AD_RSRC requests its own filename before startup returns.
        setup.Services.State.RegisterLibrary(new(Data, catalog) { GuestPath = @"C:\WINDOWS\AD_RSRC.DLL" }, null);
        return setup;
    }

    [TestMethod]
    [DataRow(80, 22)]
    [DataRow(23, 22)] // exact fit including NUL
    [DataRow(22, 21)]
    [DataRow(5, 4)]
    [DataRow(1, 0)]
    [DataRow(0, 0)]
    [DataRow(-1, 0)]
    public void GetModuleFileNameBoundsTheCopyAndPreservesSurroundingBytes(int capacity, int length)
    {
        using var setup = FileNameProbe();
        var guard = new FarPointer16(Data, 0x3FF);
        var expected = Enumerable.Repeat((byte)0xCC, 82).ToArray();
        setup.Guest.Write(guard, expected);
        var code = new List<byte> { 0xBA, 0xEF, 0xBE }; // DX=BEEF survives an AX return.
        setup.EmitCall(code, "GetModuleFileName", Data, Data, 0x400, unchecked((ushort)capacity));
        var end = setup.Run(code);
        var call = setup.Calls.Single();
        Assert.AreEqual(new NeImport("KERNEL", 49, null), call.Binding.Import);
        Assert.AreEqual(8, call.Binding.ArgumentBytes);
        Assert.AreEqual((ushort)length, end.Ax);
        Assert.AreEqual((ushort)0xBEEF, end.Dx);
        if (capacity > 0)
        {
            "C:\\WINDOWS\\AD_RSRC.DLL"u8[..length].CopyTo(expected.AsSpan(1));
            expected[length + 1] = 0;
        }
        CollectionAssert.AreEqual(expected, setup.Guest.Read(guard, expected.Length));
        AssertFamilyReturns(setup);
    }

    [TestMethod]
    public void GetModuleFileNameUsesTheRequestedInstanceAndLeavesUnknownTargetsUntouched()
    {
        using var setup = FileNameProbe();
        var code = new List<byte>();
        setup.EmitCall(code, "GetModuleFileName", DllData, Data, 0x400, 80);
        setup.EmitCall(code, "GetModuleFileName", 0xFFFF, Data, 0x400, 80);
        setup.Run(code);
        byte[] name = "C:\\AFTERDRK\\SAVER.AD\0"u8.ToArray();
        Assert.AreEqual((uint)(name.Length - 1), setup.Calls[0].Returned);
        Assert.AreEqual(0u, setup.Calls[1].Returned);
        CollectionAssert.AreEqual(name, setup.Guest.Read(new(Data, 0x400), name.Length));
        AssertFamilyReturns(setup);
    }

    [TestMethod]
    [DataRow(Data, 4093)]
    [DataRow(Code, 0)]
    [DataRow(0, 0)]
    public void GetModuleFileNameRejectsInvalidWritesWithoutPartialCopies(int selector, int offset)
    {
        using var setup = FileNameProbe();
        setup.Guest.Write(new(Data, 4093), [1, 2, 3]);
        var code = new List<byte>();
        setup.EmitCall(code, "GetModuleFileName", Data, (ushort)selector, (ushort)offset, 80);
        var error = Assert.Throws<InvalidOperationException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, "GetModuleFileName");
        StringAssert.Contains(error.Message, "Invalid guest write");
        CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, setup.Guest.Read(new(Data, 4093), 3));
        Assert.AreEqual(0, setup.Calls.Count);
    }
}
