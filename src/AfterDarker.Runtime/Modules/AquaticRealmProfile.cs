namespace AfterDarker.Runtime;

/// <summary>AD20 AQUA with its original sprite library and floating-point runtime.</summary>
/// <remarks>See docs/research/ad-rsrc-investigation.md#mirrored-sprites-and-swimming-fish.</remarks>
internal sealed class AquaticRealmProfile : BitmapModuleProfile
{
    public override string Name => "Aquatic Realm";
    // DOS version, WIN87EM vector read and three writes, DOS date and time.
    public override int ExpectedInitializationInterrupts => 7;
    // Resource lookup, sprite creation, mirroring and composition together reach almost 7,000 imports.
    public override int InstructionLimit => 7_500_000;
    internal override int InitializeServiceExitLimit => 8_192;
    internal override TimeSpan InitializeTimeLimit => TimeSpan.FromSeconds(15);
    public override string Sha256 => SupportedModules.AquaticRealmSha256;
    // AD_RSRC imports services for its other clients too. Unused imports trap if actually called.
    internal override bool TrapUnknownImports => true;
    internal override bool RetainX87 => true;
    protected override bool SupplyDisplayMetrics => true;
    protected override ushort[] Controls => [10, 2, 1, 0];
    protected override int InstanceOffset => 0x0A01;
    protected override int CompatibilityOffset => 0x00B6;
    protected override int DeviceContextOffset => 0x09FF;
    protected override int SystemPointerOffset => 0x09F7;
    protected override int ModulePointerOffset => 0x09FB;

    // Show AQUA's own "Spawning" message while AD_RSRC prepares both orientations.
    public override IReadOnlyList<ImportFrameCheckpoint> FrameCheckpoints { get; } =
        [new(new(2, 0x0CBA), new("GDI", 33, null), TimeSpan.Zero) { DuringInitialization = true }];

    public override void ValidateOptions(PlaybackOptions options)
    {
        base.ValidateOptions(options);
        if (options.Width is < 320 or > 800 || options.Height is < 240 or > 600)
            throw new ArgumentOutOfRangeException(nameof(options), "Aquatic Realm requires a 320x240 to 800x600 guest surface.");
    }
}
