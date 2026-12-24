namespace AfterDarker.Runtime;

/// <summary>Fixed color path and S1 dispatcher globals for Warp. See docs/research/original-candidate-review.md.</summary>
internal sealed class WarpProfile : BitmapModuleProfile
{
    public override int InstructionLimit => 1_000_000;
    public override string Name => "Warp";
    public override string Sha256 => SupportedModules.WarpSha256;
    public override int ServiceExitLimit => 512;
    protected override bool SupplyDisplayMetrics => true;
    protected override ushort[] Controls => [0, 30, 2, 1];
    protected override int CompatibilityOffset => 0x0010;
    protected override int InstanceOffset => 0x10E8;
    protected override int DeviceContextOffset => 0x037E;
    protected override int SystemPointerOffset => 0x0382;
    protected override int ModulePointerOffset => 0x1100;
    internal override bool SendModuleSelected => true;
    // Mixed-size stars require a separate budget for deleting the color objects.
    public override int CloseServiceExitLimit => 4096;
}
