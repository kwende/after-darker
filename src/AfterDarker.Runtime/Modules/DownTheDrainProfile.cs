namespace AfterDarker.Runtime;

/// <summary>Fixed color path and S1 dispatcher globals for Down the Drain. See docs/research/original-candidate-review.md.</summary>
internal sealed class DownTheDrainProfile : BitmapModuleProfile
{
    public override int InstructionLimit => 200_000;
    public override string Name => "Down the Drain";
    public override string Sha256 => SupportedModules.DownTheDrainSha256;
    public override int ServiceExitLimit => 512;
    protected override bool SupplyDisplayMetrics => true;
    protected override ushort[] Controls => [100, 100, 1, 1];
    protected override int CompatibilityOffset => 0x0076;
    protected override int InstanceOffset => 0x0A18;
    protected override int DeviceContextOffset => 0x09FE;
    protected override int SystemPointerOffset => 0x0A08;
    protected override int ModulePointerOffset => 0x0A1A;
    public override byte[] CreateInitialPixels(PlaybackOptions options) => PuzzleProfile.GeneratedDesktop(options);
}
