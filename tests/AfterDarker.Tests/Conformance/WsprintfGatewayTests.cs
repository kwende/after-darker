using System.Text;
using AfterDarker.Core.Ne;
using AfterDarker.Core.Win16;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    [TestMethod]
    [DataRow("%u", "700", 700)]
    [DataRow("%u/%u %% %u", "65535/0 % 32768", 65535, 0, 32768)]
    [DataRow("é%%", "é%")]
    [DataRow("", "")]
    public void CdeclCallerOwnsAllWsprintfArguments(string format, string expected, params int[] values)
    {
        using var setup = new Probe();
        setup.Guest.Write(new(Data, 0x430), Encoding.Latin1.GetBytes(format + "\0"));
        byte[] buffer = Enumerable.Repeat((byte)0xCC, 24).ToArray();
        var guard = new FarPointer16(Stack, 0x6FF);
        setup.Guest.Write(guard, buffer);

        // Push variable words right to left, then the format and destination (selector before offset).
        ushort[] pushes = [.. values.Reverse().Select(v => (ushort)v), Data, 0x430, Stack, 0x700];
        var code = new List<byte> { 0xBA, 0xEF, 0xBE }; // MOV DX,BEEF
        setup.EmitCall(code, "_wsprintf", pushes);
        var resume = new FarPointer16(Code, (ushort)code.Count);
        code.AddRange([0x83, 0xC4, (byte)(2 * pushes.Length)]); // ADD SP, argument bytes
        var end = setup.Run(code);
        var call = setup.Calls.Single();
        Assert.AreEqual(new NeImport("USER", 420, null), call.Binding.Import);
        Assert.AreEqual(Win16CallingConvention.Cdecl, call.Binding.CallingConvention);
        Assert.IsTrue(call.Binding.IsVariadic);
        Assert.AreEqual(8, call.Binding.ArgumentBytes);
        CollectionAssert.AreEqual(pushes.Reverse().ToArray(), call.Arguments.ToArray());
        Assert.AreEqual(resume, call.After.Pc);
        Assert.AreEqual(call.Before.Sp + 4, (int)call.After.Sp);
        Assert.AreEqual(0x1000 - pushes.Length * 2, (int)call.After.Sp);
        Assert.AreEqual((ushort)0x1000, end.Sp);
        Assert.AreEqual((ushort)expected.Length, end.Ax);
        Assert.AreEqual((ushort)0xBEEF, end.Dx);
        Encoding.Latin1.GetBytes(expected + "\0").CopyTo(buffer, 1);
        CollectionAssert.AreEqual(buffer, setup.Guest.Read(guard, buffer.Length));
    }

    [TestMethod]
    public void CdeclDoesNotConsumeUnusedWordsOrChangeTheNextPascalReturn()
    {
        using var setup = new Probe();
        setup.Guest.Write(new(Data, 4093), "%u\0"u8.ToArray());
        var code = new List<byte>();
        setup.EmitCall(code, "_wsprintf", 0xBEEF, 42, Data, 4093, Data, 4093);
        code.AddRange([0x83, 0xC4, 12]); // Caller also owns the unused word.
        setup.EmitCall(code, "GetAsyncKeyState", 0x10);
        var end = setup.Run(code);
        CollectionAssert.AreEqual("42\0"u8.ToArray(), setup.Guest.Read(new(Data, 4093), 3));
        CollectionAssert.AreEqual(new ushort[] { 4093, Data, 4093, Data, 42 }, setup.Calls[0].Arguments.ToArray());
        var pascal = setup.Calls[1];
        Assert.AreEqual(Win16CallingConvention.Pascal, pascal.Binding.CallingConvention);
        Assert.AreEqual(pascal.Before.Sp + 6, (int)pascal.After.Sp);
        Assert.AreEqual((ushort)0x1000, end.Sp);
    }

    [TestMethod]
    [DataRow("%u%u", "exceeds the guest stack")]
    [DataRow("%u%", "Incomplete wsprintf conversion")]
    [DataRow("%u%s", "Unsupported wsprintf conversion")]
    [DataRow("%u", "Invalid guest write", Data, 4093)]
    [DataRow("%u", "Invalid guest write", Code, 0)]
    [DataRow("%u", "Invalid guest read", Data, 4093, 0xFFF8, 0)]
    [DataRow("%u", "non-null selector", Data, 4093, 0, 0)]
    public void InvalidWsprintfCannotPartiallyWriteOrReturn(string format, string reason,
        int outputSelector = Data, int outputOffset = 0x700, int formatSelector = Data, int formatOffset = 0x430)
    {
        using var setup = new Probe();
        setup.Guest.Write(new(Data, 0x430), Encoding.Latin1.GetBytes(format + "\0"));
        var guard = new FarPointer16(Data, (ushort)outputOffset);
        setup.Guest.Write(guard, [0xCC, 0xCC, 0xCC]);
        var code = new List<byte>();
        setup.EmitCall(code, "_wsprintf", 700, (ushort)formatSelector, (ushort)formatOffset,
            (ushort)outputSelector, (ushort)outputOffset);
        var error = Assert.Throws<InvalidOperationException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, "USER!_wsprintf (#420)");
        StringAssert.Contains(error.Message, reason);
        CollectionAssert.AreEqual(new byte[] { 0xCC, 0xCC, 0xCC }, setup.Guest.Read(guard, 3));
        Assert.AreEqual(0, setup.Calls.Count);
        Assert.AreEqual((ushort)(0x1000 - 14), setup.Guest.Snapshot().Sp);
    }

    [TestMethod]
    public void WsprintfLongestSupportedFormatCanExpandEveryUnsignedWord()
    {
        using var setup = new Probe();
        string format = string.Concat(Enumerable.Repeat("%u", 127));
        setup.Guest.Write(new(Data, 0x430), Encoding.ASCII.GetBytes(format + "\0"));
        ushort[] pushes = [.. Enumerable.Repeat(ushort.MaxValue, 127), Data, 0x430, Stack, 0x700];
        var code = new List<byte>();
        setup.EmitCall(code, "_wsprintf", pushes);
        code.AddRange([0x81, 0xC4, 0x06, 0x01]); // ADD SP,262
        var end = setup.Run(code);
        Assert.AreEqual((ushort)635, end.Ax);
        Assert.AreEqual((ushort)0x1000, end.Sp);
        string expected = string.Concat(Enumerable.Repeat("65535", 127)) + "\0";
        CollectionAssert.AreEqual(Encoding.ASCII.GetBytes(expected), setup.Guest.Read(new(Stack, 0x700), 636));
    }

    [TestMethod]
    public void WsprintfRejectsAnUnterminatedFormatAtTheGuestStringLimit()
    {
        using var setup = new Probe();
        setup.Guest.Write(new(Data, 0x430), Enumerable.Repeat((byte)'A', 255).ToArray());
        setup.Guest.Write(new(Stack, 0x700), [0xCC]);
        var code = new List<byte>();
        setup.EmitCall(code, "_wsprintf", Data, 0x430, Stack, 0x700);
        var error = Assert.Throws<InvalidOperationException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, "wsprintf format is not terminated");
        Assert.AreEqual((byte)0xCC, setup.Guest.Read(new(Stack, 0x700), 1).Single());
    }

    [TestMethod]
    public void CdeclRejectsATruncatedFixedPrefixBeforeReadingAnyGuestString()
    {
        using var setup = new Probe();
        var code = new List<byte>();
        setup.EmitCall(code, "_wsprintf", 0, 0, 0);
        var error = Assert.Throws<InvalidOperationException>(() => setup.Run(code));
        StringAssert.Contains(error.Message, "Invalid far Cdecl frame for USER!_wsprintf");
        Assert.AreEqual(0, setup.Calls.Count);
    }
}
