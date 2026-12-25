using AfterDarker.Core.Ne;

namespace AfterDarker.Runtime;

/// <summary>A checked snapshot of the guest stack at an intercepted far call.</summary>
/// <param name="ReturnAddress">CS:IP pushed by the actual guest CALL FAR instruction.</param>
/// <param name="Arguments">Fixed parameters in source order. Pairs are high first for Pascal and low first for C.</param>
/// <param name="StackPointerAfterReturn">SP after removing CS:IP and, for Pascal only, argument words.</param>
/// <remarks>Far pointers and DWORDs still occupy two words; Win16Imports interprets those pairs.</remarks>
public sealed record Win16CallFrame(
    FarPointer16 ReturnAddress,
    IReadOnlyList<ushort> Arguments,
    ushort StackPointerAfterReturn);
