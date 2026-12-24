using System.Buffers.Binary;
using AfterDarker.Core.AfterDark;
using AfterDarker.Core.Ne;

namespace AfterDarker.Runtime;

/// <summary>Globals written by ADW30's embedded dispatcher at S3:F7F2.</summary>
internal sealed record StarryNightState(ushort Instance, ushort Hdc, FarPointer16 System, FarPointer16 Module);

/// <summary>Enter Starry Night directly. The desktop program and its startup code never run.</summary>
internal sealed class StarryNightProfile(ushort buildings = 30) : ModuleProfile<StarryNightState>
{
    internal const ushort StackTop = 0xF000, HostInstanceOffset = 0x0560;
    public override int InstructionLimit => 200_000;
    public override string Name => "Starry Night";
    public override string Sha256 => SupportedModules.StarryNightSha256;
    public override int ServiceExitLimit => 512;

    public override (byte[] System, byte[] Module) CreateRecords(PlaybackOptions options)
    {
        var records = StandardModuleRecords.Create(options, buildings, 50, 1, 0);
        StandardModuleRecords.SetDisplayMetrics(records.System);
        StandardModuleRecords.SetScreenSizeAndAspect(records.System, options);
        return records;
    }

    public override StarryNightState Observe(byte[] bytes)
    {
        ushort Word(int offset) => BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(offset));
        FarPointer16 Pointer(int offset) => new(Word(offset + 2), Word(offset));
        return new(Word(0x14DE), Word(0x14E0), Pointer(0x14E4), Pointer(0x14E8));
    }

    public override ushort Instance(StarryNightState state) => state.Instance;
    public override ushort Compatibility(StarryNightState state) =>
        throw new NotSupportedException("The embedded dispatcher has no DLL compatibility flag.");

    public override void ValidateInitialized(StarryNightState state, PlaybackOptions options,
        ushort hostDataSelector, uint? lastReturnedTick)
    {
        if (state.Hdc != AfterDarkHostContract.ReservedHdc ||
            state.System != new FarPointer16(hostDataSelector, SessionMemoryLayout.SystemOffset) ||
            state.Module != new FarPointer16(hostDataSelector, SessionMemoryLayout.ModuleOffset))
            throw new InvalidOperationException("The embedded dispatcher did not retain the host records.");
    }

    public override void ValidateBlankResult(ushort result)
    {
        if (result != AfterDarkHostContract.PrimaryPaletteRequest)
            throw new NotSupportedException($"Unexpected Starry Night BLANK reply {result}.");
    }

    // Constants use offset-only relocations. WINFLAGS selects the DOS clock path.
    internal static ushort? ImportedConstant(NeImport import) => import switch
    {
        { Module: "KERNEL", Ordinal: 113 } => 3,      // __AHSHIFT
        { Module: "KERNEL", Ordinal: 114 } => 8,      // __AHINCR
        { Module: "KERNEL", Ordinal: 178 } => 0x412,  // __WINFLAGS
        _ => null
    };
}
