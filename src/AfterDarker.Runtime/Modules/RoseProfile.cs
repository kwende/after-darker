namespace AfterDarker.Runtime;

/// <summary>Fixed color path and S1 dispatcher globals for Rose. See docs/research/original-candidate-review.md.</summary>
internal sealed class RoseProfile : BitmapModuleProfile
{
    public override int InstructionLimit => 200_000;
    public override string Name => "Rose";
    public override string Sha256 => SupportedModules.RoseSha256;
    public override int ServiceExitLimit => 512;
    protected override bool SupplyDisplayMetrics => true;
    protected override ushort[] Controls => [90, 48, 0, 0];
    protected override int CompatibilityOffset => 0x001E;
    protected override int InstanceOffset => 0x119C;
    protected override int DeviceContextOffset => 0x0C92;
    protected override int SystemPointerOffset => 0x0CBA;
    protected override int ModulePointerOffset => 0x21EC;
}
