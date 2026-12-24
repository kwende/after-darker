namespace AfterDarker.Runtime;

/// <summary>AD20 Mountains. The original guest computes the terrain, colors, and pauses between views.</summary>
/// <remarks>See docs/research/mountains.md for the S1 globals and control choices.</remarks>
internal sealed class MountainsProfile : BitmapModuleProfile
{
    public override string Name => "Mountains";
    public override string Sha256 => SupportedModules.MountainsSha256;
    public override int InstructionLimit => 200_000;
    internal override bool RetainX87 => true;
    internal override bool SupplyDrawRegion => true;
    protected override bool SupplyDisplayMetrics => true;
    protected override ushort[] Controls => [2, 2, 3, 50]; // Mountains, Earth, complexity, zoom.
    protected override int CompatibilityOffset => 0x0222;
    protected override int InstanceOffset => 0x0CBA;
    protected override int DeviceContextOffset => 0x0A64;
    protected override int SystemPointerOffset => 0x0C56;
    protected override int ModulePointerOffset => 0x0D5A;

    public override void ValidateOptions(PlaybackOptions options)
    {
        base.ValidateOptions(options);
        if (options.Width > 800 || options.Height > 600)
            throw new ArgumentOutOfRangeException(nameof(options), "Mountains uses a guest surface up to 800×600.");
    }
}
