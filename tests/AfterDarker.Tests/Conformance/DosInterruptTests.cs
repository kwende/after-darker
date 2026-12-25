using System.Buffers.Binary;
using AfterDarker.Core.Win16;
using AfterDarker.Runtime;
using AfterDarker.Tests.Fixtures;
using UnicornEngine.Const;

namespace AfterDarker.Tests.Conformance;

[TestClass]
[TestCategory("Conformance")]
public sealed class DosInterruptTests
{
    [TestMethod]
    public void InterruptVectorsAreGuestLocalAndNeverInvokeUnimplementedHandlers()
    {
        // Get 3Eh, set it to DS:DX, get 3Eh and its neighbor, then try to invoke it.
        byte[] code = [
            0xB8, 0x3E, 0x35, 0xCD, 0x21,
            0xB8, 0x3E, 0x25, 0xCD, 0x21,
            0xB8, 0x3E, 0x35, 0xCD, 0x21,
            0xB8, 0x3D, 0x35, 0xCD, 0x21,
            0xCD, 0x3E, 0x90];
        for (int run = 0; run < 2; run++)
        {
            using var guest = new SegmentedGuest();
            guest.Map(8, 0x10000, code, true);
            guest.Install(16);
            guest.Set(X86.UC_X86_REG_DS, 8);
            guest.Set(X86.UC_X86_REG_DX, 0x16);
            guest.DispatchInterrupt = new GuestInterruptDispatcher(guest, SessionTiming.Deterministic(), TextWriter.Null).Dispatch;
            var error = Assert.Throws<NotSupportedException>(() => guest.RunUntil("vectors", new(8, 0), new(8, 22)));
            StringAssert.Contains(error.Message, "INT 3Eh through guest vector 0008:0016");
            var visits = guest.Interrupts;
            Assert.AreEqual(4, visits.Count);
            Assert.AreEqual(visits[1].AtHook, visits[1].AfterHandler);
            for (int i = 0; i < visits.Count; i++)
            {
                if (i == 1) continue;
                var before = visits[i].AtHook;
                var expected = before with { Es = (ushort)(i == 2 ? 8 : 0), Bx = (ushort)(i == 2 ? 0x16 : 0) };
                Assert.AreEqual(expected, visits[i].AfterHandler);
            }
        }
    }

    [TestMethod]
    public void LargerServiceCeilingStillRejectsWorkBeyondTheChosenBudget()
    {
        // Zot! needs more service returns than earlier modules; this source-only
        // proof ensures widening the configurable ceiling did not remove the limit.
        byte[] code = Enumerable.Range(0, 1100).SelectMany(_ => new byte[] { 0xCD, 0x21 }).Append((byte)0x90).ToArray();
        using var guest = new SegmentedGuest(instructionLimit: 2_000_000, nativeSliceTimeout: TimeSpan.FromSeconds(3));
        guest.Map(8, 0x10000, code, true); guest.Install(16);
        int dispatched = 0;
        guest.DispatchInterrupt = _ => dispatched++;
        Assert.Throws<InvalidOperationException>(() => guest.RunUntil("bounded", new(8, 0), new(8, 2200), 1024));
        Assert.AreEqual(1024, dispatched);
        dispatched = 0;
        guest.RunUntil("explicit", new(8, 0), new(8, 2200), SegmentedGuest.MaximumServiceExitLimit);
        Assert.AreEqual(1100, dispatched);
        Assert.Throws<ArgumentOutOfRangeException>(() => guest.RunUntil("too large", new(8, 0), new(8, 2200), SegmentedGuest.MaximumServiceExitLimit + 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => guest.RunUntil("too long", new(8, 0), new(8, 2200), 128, TimeSpan.FromSeconds(16)));
        Assert.Throws<ArgumentOutOfRangeException>(() => guest.RunUntil("no time", new(8, 0), new(8, 2200), 128, TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SegmentedGuest(instructionLimit: SegmentedGuest.MaximumInstructionLimit + 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SegmentedGuest(nativeSliceTimeout: TimeSpan.FromSeconds(4)));
    }

    [TestMethod]
    public void LargerCleanupServiceBudgetIsExplicitAndStillBoundsDispatch()
    {
        // 200 independent INTs stand in for a cleanup loop's 200 host services.
        // This tests the generic execution budget without a copyrighted input.
        byte[] code = Enumerable.Range(0, 200).SelectMany(_ => new byte[] { 0xCD, 0x21 }).Append((byte)0x90).ToArray();
        foreach (int limit in new[] { 128, 200 })
        {
            using var guest = new SegmentedGuest();
            guest.Map(8, 0x10000, code, true); guest.Install(16);
            int dispatched = 0;
            guest.DispatchInterrupt = _ => dispatched++;
            if (limit == 128)
                Assert.Throws<InvalidOperationException>(() => guest.RunUntil("cleanup", new(8, 0), new(8, 400), limit));
            else guest.RunUntil("cleanup", new(8, 0), new(8, 400), limit);
            Assert.AreEqual(limit, dispatched);
        }
    }

    [TestMethod]
    public void ProtectedModeInterruptStopsAfterIntWithoutFrameAndResumesGuestStores()
    {
        using var guest = new SegmentedGuest();
        byte[] code = [
            0xB4, 0x2A, 0xCD, 0x21,             // MOV AH,2A; INT 21
            0xA3, 0x20, 0x00,                   // MOV [0020],AX
            0x89, 0x0E, 0x22, 0x00,             // MOV [0022],CX
            0x89, 0x16, 0x24, 0x00,             // MOV [0024],DX
            0xB4, 0x2C, 0xCD, 0x21,             // MOV AH,2C; INT 21
            0x89, 0x0E, 0x26, 0x00,             // MOV [0026],CX
            0x89, 0x16, 0x28, 0x00,             // MOV [0028],DX
            0xB8, 0xEF, 0xBE,                   // MOV AX,BEEF proves execution continued
            0x90];                             // end marker, not executed
        guest.Map(8, 0x10000, code, true);
        guest.Map(16, 0x20000, new byte[4096], false);
        guest.Map(24, 0x30000, new byte[4096], false);
        guest.Install(32);
        guest.Set(X86.UC_X86_REG_DS, 16);
        guest.Set(X86.UC_X86_REG_SS, 24);
        guest.Set(X86.UC_X86_REG_SP, 0x1000);
        guest.Set(X86.UC_X86_REG_BX, 0xABCD);
        var time = new DateTime(1993, 6, 15, 12, 34, 56, 780);
        guest.DispatchInterrupt = new GuestInterruptDispatcher(guest,
            new SessionTiming(new SteppingWin16Clock(), time), TextWriter.Null).Dispatch;
        var result = guest.RunUntil("DOS probe", new(8, 0), new(8, (ushort)(code.Length - 1)));
        Assert.AreEqual((ushort)0xBEEF, result.Ax);
        Assert.AreEqual((ushort)0xABCD, result.Bx);
        Assert.AreEqual((ushort)0x1000, result.Sp);
        byte[] stored = guest.Read(new(16, 0x20), 10);
        Assert.AreEqual((ushort)2, (ushort)(Word(0) & 0xFF)); // Tuesday, independently specified
        Assert.AreEqual((ushort)1993, Word(2));
        Assert.AreEqual((ushort)0x060F, Word(4));
        Assert.AreEqual((ushort)0x0C22, Word(6));
        Assert.AreEqual((ushort)0x384E, Word(8));
        Assert.AreEqual(2, guest.Interrupts.Count);
        foreach (var visit in guest.Interrupts)
        {
            Assert.AreEqual(visit.BeforeInstruction.Ip + 2, (int)visit.AtHook.Ip);
            Assert.AreEqual(visit.BeforeInstruction.Sp, visit.AtHook.Sp);
            Assert.AreEqual(visit.BeforeInstruction.Flags, visit.AtHook.Flags);
            Assert.AreEqual(visit.AtHook.Pc, visit.AfterHandler.Pc);
            Assert.AreEqual(visit.AtHook.Sp, visit.AfterHandler.Sp);
        }
        ushort Word(int offset) => BinaryPrimitives.ReadUInt16LittleEndian(stored.AsSpan(offset));
    }

    [TestMethod]
    public void BiosThenDosVersionPreserveUnrelatedRegistersAndResumeAtNextInstruction()
    {
        using var guest = new SegmentedGuest();
        byte[] code = [
            0xB8, 0xFF, 0x00, 0xCD, 0x1A, // AH=0 with stale AL
            0xB8, 0x01, 0x30, 0xCD, 0x21, // DOS 4 ignores input AL
            0x90];
        guest.Map(8, 0x10000, code, true);
        guest.Map(16, 0x20000, new byte[4096], false);
        guest.Install(24);
        guest.Set(X86.UC_X86_REG_SS, 16);
        guest.Set(X86.UC_X86_REG_SP, 0x1000);
        guest.Set(X86.UC_X86_REG_BX, 0xABCD);
        var timing = new SessionTiming(new SteppingWin16Clock(), new DateTime(1993, 6, 15, 12, 0, 0));
        guest.DispatchInterrupt = new GuestInterruptDispatcher(guest, timing, TextWriter.Null).Dispatch;
        var dos = guest.RunUntil("clock and version", new(8, 0), new(8, 10));
        Assert.AreEqual(2, guest.Interrupts.Count);
        var bios = guest.Interrupts[0].AfterHandler;
        Assert.AreEqual((ushort)0, bios.Ax);
        Assert.AreEqual((ushort)0xABCD, bios.Bx);
        Assert.AreEqual((ushort)0x000C, bios.Cx);
        Assert.AreEqual((ushort)0x0058, bios.Dx); // noon = half of 0x1800B0
        Assert.AreEqual((ushort)4, dos.Ax);
        Assert.AreEqual((ushort)0, dos.Bx);
        Assert.AreEqual((ushort)0, dos.Cx);
        Assert.AreEqual(bios.Dx, dos.Dx);
        Assert.AreEqual((ushort)0x1000, dos.Sp);
        Assert.AreEqual(Win16ApiState.DefaultInitialTick, timing.Clock.GetTickCount());
        foreach (var visit in guest.Interrupts)
        {
            Assert.AreEqual(visit.BeforeInstruction.Ip + 2, (int)visit.AfterHandler.Ip);
            Assert.AreEqual(visit.BeforeInstruction.Flags, visit.AfterHandler.Flags);
            Assert.AreEqual(visit.BeforeInstruction.Sp, visit.AfterHandler.Sp);
        }
    }

    [TestMethod]
    public void DosDateAndTimeShareOneSnapshotUntilTheNextDraw()
    {
        var time = new ManualTimeProvider { UtcNow = new DateTimeOffset(1993, 12, 31, 23, 59, 58, TimeSpan.Zero) };
        var timing = SessionTiming.Live(time);
        using var guest = new SegmentedGuest();
        guest.Map(8, 0x10000, [0xB4, 0x2A, 0xCD, 0x21, 0xB4, 0x2C, 0xCD, 0x21, 0x90], true);
        guest.Install(16);
        var dispatcher = new GuestInterruptDispatcher(guest, timing, TextWriter.Null);
        guest.DispatchInterrupt = dispatcher.Dispatch;
        (int Cx, int Dx) Read(ushort ip)
        {
            var result = guest.RunUntil("DOS clock", new(8, ip), new(8, (ushort)(ip + 4)));
            return (result.Cx, result.Dx);
        }

        time.Advance(TimeSpan.FromSeconds(1));
        Assert.AreEqual((0x173B, 0x3A00), Read(4)); // Startup remains at 23:59:58.
        dispatcher.BeginFrame();
        Assert.AreEqual((1993, 0x0C1F), Read(0));
        time.Advance(TimeSpan.FromSeconds(1));
        Assert.AreEqual((0x173B, 0x3B00), Read(4)); // Midnight happened between reads.
        dispatcher.BeginFrame();
        Assert.AreEqual((1994, 0x0101), Read(0));
        Assert.AreEqual((0, 0), Read(4));
        time.UtcNow += TimeSpan.FromHours(1); // A wall-clock correction leaves the tick counter alone.
        dispatcher.BeginFrame();
        Assert.AreEqual((0x0100, 0), Read(4));
        Assert.AreEqual(2000u, timing.Clock.GetTickCount());
        var deterministic = SessionTiming.Deterministic();
        Assert.AreEqual(deterministic.CivilTime, deterministic.CurrentLocalTime);
    }

    [TestMethod]
    public void BiosTimeAdvancesWithElapsedTimeAndClearsMidnightAfterOneRead()
    {
        var time = new ManualTimeProvider { UtcNow = new DateTimeOffset(1993, 6, 16, 0, 0, 0, TimeSpan.Zero).AddTicks(-1) };
        var timing = SessionTiming.Live(time);
        using var guest = new SegmentedGuest();
        guest.Map(8, 0x10000, [0xB4, 0, 0xCD, 0x1A, 0x90], true);
        guest.Install(16);
        guest.DispatchInterrupt = new GuestInterruptDispatcher(guest, timing, TextWriter.Null).Dispatch;
        (ushort Flag, uint Ticks) Read()
        {
            var result = guest.RunUntil("BIOS time", new(8, 0), new(8, 4));
            return (result.Ax, ((uint)result.Cx << 16) | result.Dx);
        }
        Assert.AreEqual(((ushort)0, 0x1800AFu), Read());
        time.Advance(TimeSpan.FromTicks(1));
        Assert.AreEqual(((ushort)1, 0u), Read());
        Assert.AreEqual(((ushort)0, 0u), Read());
        time.UtcNow -= TimeSpan.FromHours(3); // Changing wall time must not move the tick count backward.
        time.Advance(TimeSpan.FromMilliseconds(54));
        Assert.AreEqual(((ushort)0, 0u), Read());
        time.Advance(TimeSpan.FromMilliseconds(1));
        Assert.AreEqual(((ushort)0, 1u), Read());
        Assert.AreEqual(15, timing.CivilTime.Day);
    }

    [TestMethod]
    [DataRow(0x21, 0x09)]
    [DataRow(0x1A, 0x01)]
    [DataRow(0x1A, 0x30)]
    [DataRow(0x10, 0x00)]
    public void UnknownServiceFailsOutsideNativeCallback(int interrupt, int service)
    {
        using var guest = new SegmentedGuest();
        guest.Map(8, 0x10000, [0xB4, (byte)service, 0xCD, (byte)interrupt, 0x90], true);
        guest.Install(16);
        guest.DispatchInterrupt = new GuestInterruptDispatcher(guest, SessionTiming.Deterministic(), TextWriter.Null).Dispatch;
        var error = Assert.Throws<NotSupportedException>(() => guest.RunUntil("unsupported", new(8, 0), new(8, 4)));
        StringAssert.Contains(error.Message, $"INT {interrupt:X2}h AH={service:X2}");
    }

    [TestMethod]
    public void InstructionBudgetStopsGuestLoop()
    {
        using var guest = new SegmentedGuest(instructionLimit: 20);
        guest.Map(8, 0x10000, [0xEB, 0xFE, 0x90], true); // JMP to self
        guest.Install(16);
        Assert.Throws<InvalidOperationException>(() => guest.RunUntil("loop", new(8, 0), new(8, 2)));
    }

    [TestMethod]
    public void InterruptRetentionIsBoundedAndInstructionBudgetResetsIndependentlyOfLifetimeCount()
    {
        using var guest = new SegmentedGuest(instructionLimit: 10, diagnostics: new(2));
        // First entry: one serviced INT. Second entry: a loop that repeatedly
        // exits to the host, ensuring a trap does not reset the instruction budget.
        guest.Map(8, 0x10000, [0xCD, 0x21, 0x90, 0xCD, 0x21, 0xEB, 0xFC, 0x90], true);
        guest.Install(16);
        guest.DispatchInterrupt = _ => guest.Set(X86.UC_X86_REG_AX, guest.InterruptCount + 1);
        for (int i = 0; i < 100; i++) guest.RunUntil("repeated INT", new(8, 0), new(8, 2));
        Assert.AreEqual(100L, guest.Instructions);
        Assert.AreEqual(100L, guest.InterruptCount);
        var recent = guest.Interrupts;
        Assert.AreEqual(2, recent.Count);
        Assert.AreEqual((ushort)99, recent[0].AfterHandler.Ax);
        Assert.AreEqual((ushort)100, recent[1].AfterHandler.Ax);
        Assert.Throws<InvalidOperationException>(() => guest.RunUntil("INT loop", new(8, 3), new(8, 7)));
        Assert.AreEqual(2, guest.Interrupts.Count);
        Assert.AreEqual((ushort)100, recent[1].AfterHandler.Ax); // old snapshot remains detached
    }
}
