using AfterDarker.Core.Ne;
using AfterDarker.Core.Win16;
using UnicornEngine.Const;

namespace AfterDarker.Runtime;

/// <summary>Translate the supported BIOS and DOS software interrupts into register replies.</summary>
/// <remarks>
/// Unlike the import gateway, this boundary has no far-call frame to pop. SegmentedGuest
/// verifies that Unicorn already advanced IP without pushing an interrupt frame.
/// See docs/research/dos-source-reference.md and docs/runtime-code-map.md.
/// </remarks>
internal sealed class GuestInterruptDispatcher(SegmentedGuest guest, SessionTiming timing, TextWriter output)
{
    private readonly BiosClock biosClock = new();
    private DateTime dosTime = timing.CivilTime;

    /// <summary>Latch one DOS date/time pair per draw so midnight cannot split two INT 21h reads.</summary>
    public void BeginFrame() => dosTime = timing.CurrentLocalTime;

    // DOS 4.0 GETSET.ASM, $GET_INTERRUPT_VECTOR / $SET_INTERRUPT_VECTOR.
    // WIN87EM saves and replaces vectors on startup. Only model storage in
    // this guest. No host vectors, hardware IRQs or calls into guest handlers.
    private readonly FarPointer16[] vectors = new FarPointer16[256];

    /// <summary>Read AH and change only the output registers defined by the requested service.</summary>
    public void Dispatch(int interruptNumber)
    {
        ushort ax = (ushort)guest.Get(X86.UC_X86_REG_AX);
        byte service = (byte)(ax >> 8);
        byte vector = (byte)ax;
        if (vectors[interruptNumber] != default)
            throw new NotSupportedException($"INT {interruptNumber:X2}h through guest vector {vectors[interruptNumber]} during {guest.Phase}.");
        switch (interruptNumber, service)
        {
            case (BiosClock.InterruptNumber, BiosClock.GetSystemTime):
                var (midnight, ticks) = biosClock.Read(timing.BiosTime);
                guest.Set(X86.UC_X86_REG_AX, midnight); // AH was zero on entry.
                guest.Set(X86.UC_X86_REG_CX, ticks >> 16);
                guest.Set(X86.UC_X86_REG_DX, ticks & 0xFFFF);
                break;
            case (DosClock.InterruptNumber, 0x35): // AL -> ES:BX
                guest.Set(X86.UC_X86_REG_ES, vectors[vector].Selector);
                guest.Set(X86.UC_X86_REG_BX, vectors[vector].Offset);
                break;
            case (DosClock.InterruptNumber, 0x25): // AL, DS:DX -> no result
                vectors[vector] = new((ushort)guest.Get(X86.UC_X86_REG_DS), (ushort)guest.Get(X86.UC_X86_REG_DX));
                break;
            case (DosClock.InterruptNumber, DosVersion.GetVersion):
                guest.Set(X86.UC_X86_REG_AX, DosVersion.Version);
                guest.Set(X86.UC_X86_REG_BX, DosVersion.OemAndUserHigh);
                guest.Set(X86.UC_X86_REG_CX, DosVersion.UserLow);
                break;
            case (DosClock.InterruptNumber, DosClock.GetDate or DosClock.GetTime):
                var reply = DosClock.Respond(service, ax, dosTime);
                guest.Set(X86.UC_X86_REG_AX, reply.Ax);
                guest.Set(X86.UC_X86_REG_CX, reply.Cx);
                guest.Set(X86.UC_X86_REG_DX, reply.Dx);
                break;
            default:
                throw new NotSupportedException($"Unsupported INT {interruptNumber:X2}h AH={service:X2} during {guest.Phase}.");
        }

        if (output != TextWriter.Null)
        {
            var result = guest.Snapshot();
            string detail = interruptNumber == DosClock.InterruptNumber && service is 0x25 or 0x35
                ? $" AL={vector:X2} vector={vectors[vector]}" : "";
            output.WriteLine($"   {guest.Phase}: INT {interruptNumber:X2}h AH={service:X2}{detail} -> AX={result.Ax:X4} " +
                $"BX={result.Bx:X4} CX={result.Cx:X4} DX={result.Dx:X4}; resume after INT (no RETF/IRET)");
        }
    }
}
