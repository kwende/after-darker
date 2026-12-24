using AfterDarker.Core.AfterDark;

namespace AfterDarker.Runtime;

/// <summary>AD20 Penrose. The module builds its own geometry before drawing animated tiles.</summary>
/// <remarks>See docs/research/penrose-regions.md for the host region and measured instruction bursts.</remarks>
internal sealed class PenroseProfile(ushort tile = 5) : BitmapModuleProfile
{
    public override string Name => "Penrose";
    public override string Sha256 => SupportedModules.PenroseSha256;
    public override int InstructionLimit => 8_000_000;
    public override TimeSpan NativeSliceTimeout => TimeSpan.FromSeconds(3);
    internal override bool RetainX87 => true;
    internal override bool SupplyDrawRegion => true;
    protected override bool SupplyDisplayMetrics => true;
    protected override ushort[] Controls => [tile, 0, 0, 0]; // 5 selects the original Random setting.
    protected override int CompatibilityOffset => 0x01E4;
    protected override int InstanceOffset => 0x1278;
    protected override int DeviceContextOffset => 0x1272;
    protected override int SystemPointerOffset => 0x1274;
    protected override int ModulePointerOffset => 0x127A;

    public override void ValidateOptions(PlaybackOptions options)
    {
        base.ValidateOptions(options);
        if (options.Width > 800 || options.Height > 600)
            throw new ArgumentOutOfRangeException(nameof(options), "Penrose uses a guest surface up to 800×600.");
    }

    public override void ValidateBlankResult(ushort result)
    {
        if (result != AfterDarkHostContract.RgbPaletteRequest)
            throw new NotSupportedException($"Penrose BLANK returned {result} instead of RGB_PAL.");
    }
}
