using System.Buffers.Binary;
using AfterDarker.Core.Win16;

namespace AfterDarker.Runtime;

/// <summary>AD20 Vertigo. The original chooses geometry and cycles its 235 reserved colors.</summary>
/// <remarks>Control decoding, raster limitations and unload evidence are in docs/research/vertigo.md.</remarks>
internal sealed class VertigoProfile : BitmapModuleProfile
{
    public override string Name => "Vertigo";
    public override string Sha256 => SupportedModules.VertigoSha256;
    internal override bool RetainX87 => true;
    internal override bool TrapUnknownImports => true;
    protected override bool SupplyDisplayMetrics => true;
    protected override ushort[] Controls => [2, 90, 100, 20]; // Stingray, spiral pitch, color speed, delay.
    protected override int InstanceOffset => 0x0972;
    protected override int CompatibilityOffset => 0x002A;
    protected override int DeviceContextOffset => 0x095C;
    protected override int SystemPointerOffset => 0x0962;
    protected override int ModulePointerOffset => 0x0988;

    public override void ValidateOptions(PlaybackOptions options)
    {
        base.ValidateOptions(options);
        if (options.Width is < 320 or > 800 || options.Height is < 240 or > 600)
            throw new ArgumentOutOfRangeException(nameof(options), "Vertigo requires a 320x240 to 800x600 guest surface.");
    }

    // CLOSE re-enters BLANK, recreating the fixed LOGPALETTE before deleting the
    // GDI handle. Identify the backing block via both globals and its header.
    internal override bool OwnsFinalLocalBuffer(LocalAllocationSnapshot allocation, ReadOnlySpan<byte> data)
    {
        int offset = allocation.Address.Offset;
        return allocation is { RequestedBytes: 948, Moveable: false, LockCount: 0 } &&
            offset == allocation.Handle && offset >= 0x990 && offset + 948 <= data.Length &&
            BinaryPrimitives.ReadUInt16LittleEndian(data[0x24..]) == offset &&
            BinaryPrimitives.ReadUInt16LittleEndian(data[0x872..]) == offset &&
            BinaryPrimitives.ReadUInt16LittleEndian(data[0x874..]) == allocation.Address.Selector &&
            BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]) == 0x0300 &&
            BinaryPrimitives.ReadUInt16LittleEndian(data[(offset + 2)..]) == 235;
    }
}
