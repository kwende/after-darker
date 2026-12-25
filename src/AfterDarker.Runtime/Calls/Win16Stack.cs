using System.Buffers.Binary;
using AfterDarker.Core.Ne;
using AfterDarker.Core.Win16;
using UnicornEngine.Const;

namespace AfterDarker.Runtime;

/// <summary>Reads imported-call frames and performs the stack/control-flow part of a far return.</summary>
/// <remarks>
/// This models the supported same-privilege, non-wrapping stack, not a general x86 stack.
/// CALL FAR has already pushed IP and CS when the gateway is reached. We simulate RETF or RETF n
/// because the mocked Windows function has no guest epilogue to execute.
/// See docs/runtime-code-map.md#following-one-mocked-call for the byte layout.
/// </remarks>
/// <param name="guest">Machine whose memory and registers hold the active call.</param>
/// <param name="stackSelector">Expected SS; other stacks are outside this host's contract.</param>
/// <param name="emptyStackPointer">Upper bound of the caller's descending stack, not the current SP.</param>
public sealed class Win16Stack(SegmentedGuest guest, ushort stackSelector, ushort emptyStackPointer)
{
    private const int FarReturnBytes = 2 * sizeof(ushort);

    /// <summary>Read a fixed Pascal frame, as used by the early lessons.</summary>
    public Win16CallFrame ReadCallFrame(int argumentBytes, string functionName) =>
        ReadCallFrame(argumentBytes, functionName, Win16CallingConvention.Pascal);

    /// <summary>Validate SS:SP, decode fixed arguments, and check the saved return address before running a service.</summary>
    /// <param name="argumentBytes">Byte count from the import signature, excluding the four-byte far return.</param>
    /// <param name="functionName">Symbol included in diagnostics when the frame is invalid.</param>
    /// <param name="convention">Parameter order and cleanup for this import.</param>
    public Win16CallFrame ReadCallFrame(int argumentBytes, string functionName, Win16CallingConvention convention)
    {
        SegmentedGuest.CpuState registers = guest.Snapshot();
        const int maximumArgumentBytes = ushort.MaxValue - FarReturnBytes;
        if (convention is not (Win16CallingConvention.Pascal or Win16CallingConvention.Cdecl) ||
            argumentBytes < 0 || argumentBytes > maximumArgumentBytes || argumentBytes % sizeof(ushort) != 0)
        {
            throw new InvalidOperationException($"Invalid far {convention} signature for {functionName}.");
        }

        int frameBytes = FarReturnBytes + argumentBytes;
        if (registers.Ss != stackSelector || registers.Sp + frameBytes > emptyStackPointer)
        {
            throw new InvalidOperationException($"Invalid far {convention} frame for {functionName}.");
        }

        var stackAddress = new FarPointer16(stackSelector, registers.Sp);
        byte[] bytes = guest.Read(stackAddress, frameBytes);
        if (convention == Win16CallingConvention.Cdecl)
        {
            // Increasing addresses already follow source order. Each far pointer is offset, selector.
            var target = new FarPointer16(BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(2)),
                BinaryPrimitives.ReadUInt16LittleEndian(bytes));
            guest.RequireCode(target, 1);
            ushort[] words = new ushort[argumentBytes / sizeof(ushort)];
            for (int i = 0; i < words.Length; i++)
                words[i] = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(FarReturnBytes + i * sizeof(ushort)));
            return new(target, Array.AsReadOnly(words), checked((ushort)(registers.Sp + FarReturnBytes)));
        }

        var decodedFrame = new FarPascalWordFrame(bytes);
        ushort[] arguments = new ushort[decodedFrame.ArgumentCount];
        for (int argumentIndex = 0; argumentIndex < arguments.Length; argumentIndex++)
        {
            arguments[argumentIndex] = unchecked((ushort)decodedFrame.ReadArgument(argumentIndex));
        }

        var returnAddress = new FarPointer16(decodedFrame.ReturnCs, decodedFrame.ReturnIp);
        guest.RequireCode(returnAddress, 1);
        return new Win16CallFrame(returnAddress, Array.AsReadOnly(arguments),
            decodedFrame.StackPointerAfterReturn(registers.Sp));
    }

    /// <summary>Read one more word on the validated caller stack without wrapping or crossing its top.</summary>
    internal ushort ReadVariableWord(int offset)
    {
        if (offset < 0 || offset > emptyStackPointer - sizeof(ushort))
            throw new InvalidOperationException("Variable argument exceeds the guest stack.");
        return BinaryPrimitives.ReadUInt16LittleEndian(guest.Read(new(stackSelector, (ushort)offset), sizeof(ushort)));
    }

    /// <summary>Simulate the decoded far return. Only Pascal removes arguments here.</summary>
    /// <remarks>
    /// Moving SP removes the frame logically; it does not erase stack bytes.
    /// SS stays unchanged. EIP is the engine's offset register and receives the saved 16-bit IP.
    /// </remarks>
    public void ReturnToCaller(Win16CallFrame frame)
    {
        guest.Set(X86.UC_X86_REG_CS, frame.ReturnAddress.Selector);
        guest.Set(X86.UC_X86_REG_EIP, frame.ReturnAddress.Offset);
        guest.Set(X86.UC_X86_REG_SP, frame.StackPointerAfterReturn);
    }
}
