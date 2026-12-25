namespace AfterDarker.Runtime;

/// <summary>AD20 MARBLES.AD using the original AD_RSRC and WIN87EM libraries.</summary>
/// <remarks>See docs/research/marbles.md for the nine interrupts and fixed controls.</remarks>
internal sealed class MarblesProfile : BitmapModuleProfile
{
    public override string Name => "Marbles";
    public override string Sha256 => SupportedModules.MarblesSha256;
    // DLL entry makes five DOS requests. INITIALIZE reads the date and time twice.
    public override int ExpectedInitializationInterrupts => 9;
    public override int InstructionLimit => 7_500_000;
    // A full-size pool allowed one draw to make 7,386 calls. A smaller pool
    // lets Marbles request a fresh board before late allocation bursts stall playback.
    public override int ServiceExitLimit => 8_192;
    internal override int DataSlotLimit => 768;
    internal override bool ReuseSmallBlockPages => true;
    internal override bool SupportsRestart => true;
    internal override bool TrapUnknownImports => true;
    internal override bool RetainX87 => true;
    protected override bool SupplyDisplayMetrics => true;
    protected override ushort[] Controls => [50, 100, 50, 0];
    protected override int InstanceOffset => 0x080A;
    protected override int CompatibilityOffset => 0x011C;
    protected override int DeviceContextOffset => 0x080C;
    protected override int SystemPointerOffset => 0x0812;
    protected override int ModulePointerOffset => 0x080E;

    public override void ValidateOptions(PlaybackOptions options)
    {
        base.ValidateOptions(options);
        if (options.Width is < 320 or > 800 || options.Height is < 240 or > 600)
            throw new ArgumentOutOfRangeException(nameof(options), "Marbles requires a 320x240 to 800x600 guest surface.");
    }
}
