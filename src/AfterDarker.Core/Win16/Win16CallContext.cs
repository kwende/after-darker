namespace AfterDarker.Core.Win16;

/// <summary>Implicit API inputs sampled at the gateway, kept separate from fixed arguments.</summary>
/// <param name="DataSelector">The caller's DS, which selects the Win16 local heap.</param>
public readonly record struct Win16CallContext(ushort DataSelector)
{
    /// <summary>Return CS from the far-call frame. GMEM_SHARE belongs to the image containing this code.</summary>
    public ushort CallerCodeSelector { get; init; }

    /// <summary>Sequential, checked varargs reader. Valid only during a variadic import dispatch.</summary>
    public Func<ushort>? ReadVariableWord { get; init; }
}
