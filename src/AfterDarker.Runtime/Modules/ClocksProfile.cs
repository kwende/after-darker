namespace AfterDarker.Runtime;

/// <summary>AD20 CLOCKS.AD with the original mantel clock, hands and movement.</summary>
/// <remarks>See docs/research/clocks.md for DGROUP offsets, timing and verification.</remarks>
internal sealed class ClocksProfile : BitmapModuleProfile
{
    public override string Name => "Clocks";
    public override string Sha256 => SupportedModules.ClocksSha256;
    public override int ExpectedInitializationInterrupts => 9;
    public override int InstructionLimit => 200_000;
    internal override bool TrapUnknownImports => true;
    internal override bool RetainX87 => true;
    protected override bool SupplyDisplayMetrics => true;
    protected override ushort[] Controls => [1, 0, 40, 1];
    protected override int InstanceOffset => 0x08F9;
    protected override int CompatibilityOffset => 0x0120;
    protected override int DeviceContextOffset => 0x08F3;
    protected override int SystemPointerOffset => 0x08FB;
    protected override int ModulePointerOffset => 0x08F5;

    public override void ValidateOptions(PlaybackOptions options)
    {
        base.ValidateOptions(options);
        if (options.Width is < 320 or > 800 || options.Height is < 240 or > 600)
            throw new ArgumentOutOfRangeException(nameof(options), "Clocks requires a 320x240 to 800x600 guest surface.");
    }
}
