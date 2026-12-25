using AfterDarker.Core.Ne;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    // Use distinct guest segments for inputs and the output buffer, as AD_RSRC does.
    private static ushort[] ProfileArguments(Probe setup, int capacity)
    {
        setup.Guest.Write(new(Data, 0x400), "Options\0"u8.ToArray());
        setup.Guest.Write(new(Data, 0x420), "Label\0"u8.ToArray());
        setup.Guest.Write(new(Data, 0x440), [0x41, 0xE9, 0x42, 0]); // Three ANSI bytes.
        setup.Guest.Write(new(Data, 0x460), "C:\\GUEST\\SETTINGS.INI\0"u8.ToArray());
        return [Data, 0x400, Data, 0x420, Data, 0x440, Stack, 0x700, unchecked((ushort)capacity), Data, 0x460];
    }

    [TestMethod]
    [DataRow(70, 3, 3)]
    [DataRow(4, 3, 3)]  // Exact fit including the NUL.
    [DataRow(3, 2, 3)]  // Windows 3.0 documents nSize on truncation.
    [DataRow(2, 1, 2)]
    [DataRow(1, 0, 1)]
    [DataRow(0, 0, 0)]
    [DataRow(-1, 0, 0)]
    public void PrivateProfileNamedLookupCopiesTheDefaultAndReturnsThroughPascal(int capacity, int copied, int result)
    {
        using var setup = new Probe();
        var args = ProfileArguments(setup, capacity);
        var guard = new FarPointer16(Stack, 0x6FF);
        byte[] expected = Enumerable.Repeat((byte)0xCC, 72).ToArray();
        setup.Guest.Write(guard, expected);
        var code = new List<byte> { 0xBA, 0xEF, 0xBE }; // DX=BEEF survives an AX return.
        setup.EmitCall(code, "GetPrivateProfileString", args);
        var end = setup.Run(code);
        var call = setup.Calls.Single();
        Assert.AreEqual(new NeImport("KERNEL", 128, null), call.Binding.Import);
        Assert.AreEqual(22, call.Binding.ArgumentBytes);
        CollectionAssert.AreEqual(args, call.Arguments.ToArray());
        Assert.AreEqual((ushort)result, end.Ax);
        Assert.AreEqual((ushort)0xBEEF, end.Dx);
        AssertFamilyReturns(setup);
        if (capacity > 0)
        {
            byte[] value = [0x41, 0xE9, 0x42];
            value.AsSpan(0, copied).CopyTo(expected.AsSpan(1));
            expected[copied + 1] = 0;
        }
        CollectionAssert.AreEqual(expected, setup.Guest.Read(guard, expected.Length));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void PrivateProfileEmptyAndNullDefaultsWriteOnlyTheTerminator(bool nullPointer)
    {
        using var setup = new Probe();
        var args = ProfileArguments(setup, 70);
        if (nullPointer) args[4] = args[5] = 0;
        else setup.Guest.Write(new(Data, 0x440), [0]);
        setup.Guest.Write(new(Stack, 0x700), [0xCC, 0xCC]);
        var code = new List<byte>();
        setup.EmitCall(code, "GetPrivateProfileString", args);
        Assert.AreEqual((ushort)0, setup.Run(code).Ax);
        CollectionAssert.AreEqual(new byte[] { 0, 0xCC }, setup.Guest.Read(new(Stack, 0x700), 2));
    }

    [TestMethod]
    public void PrivateProfileDefaultMayOverlapItsDestinationAtTheEndOfASegment()
    {
        using var setup = new Probe();
        var args = ProfileArguments(setup, 4);
        setup.Guest.Write(new(Data, 4091), "ABC\0!"u8.ToArray());
        args[5] = 4091;
        args[6] = Data;
        args[7] = 4092;
        var code = new List<byte>();
        setup.EmitCall(code, "GetPrivateProfileString", args);
        Assert.AreEqual((ushort)3, setup.Run(code).Ax);
        CollectionAssert.AreEqual("AABC\0"u8.ToArray(), setup.Guest.Read(new(Data, 4091), 5));
    }

    [TestMethod]
    [DataRow(0, 0, 0, "enumeration")]
    [DataRow(2, 0, 0, "enumeration")]
    [DataRow(0, 0xFFF8, 0, "Invalid guest read")]
    [DataRow(2, Data, 4096, "Invalid guest read")]
    [DataRow(4, Data, 0x500, "Profile default is not terminated")]
    [DataRow(9, 0, 1, "Profile filename requires a non-null selector")]
    [DataRow(6, Data, 4093, "Invalid guest write")]
    [DataRow(6, Code, 0, "Invalid guest write")]
    public void InvalidPrivateProfileCallsStopBeforeWriting(int argument, int selector, int offset, string reason)
    {
        using var setup = new Probe();
        var args = ProfileArguments(setup, 70);
        args[argument] = (ushort)selector;
        args[argument + 1] = (ushort)offset;
        setup.Guest.Write(new(Data, 0x500), Enumerable.Repeat((byte)'A', 255).ToArray());
        byte[] guard = [0xCC, 0xCC, 0xCC];
        setup.Guest.Write(new(Data, 4093), guard);
        setup.Guest.Write(new(Stack, 0x700), guard);
        var code = new List<byte>();
        setup.EmitCall(code, "GetPrivateProfileString", args);
        var error = Assert.Throws<InvalidOperationException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, "KERNEL!GetPrivateProfileString (#128)");
        StringAssert.Contains(error.Message, reason);
        CollectionAssert.AreEqual(guard, setup.Guest.Read(new(Data, 4093), guard.Length));
        CollectionAssert.AreEqual(guard, setup.Guest.Read(new(Stack, 0x700), guard.Length));
        Assert.AreEqual(0, setup.Calls.Count);
    }
}
