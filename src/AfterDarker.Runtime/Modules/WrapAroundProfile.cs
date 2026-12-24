namespace AfterDarker.Runtime;

/// <summary>Fixed color path and S1 dispatcher globals for Wrap Around. See docs/research/original-candidate-review.md.</summary>
internal sealed class WrapAroundProfile : BitmapModuleProfile
{
    public override int InstructionLimit => 200_000;
    public override string Name => "Wrap Around";
    public override string Sha256 => SupportedModules.WrapAroundSha256;
    public override int ServiceExitLimit => 512;
    protected override bool SupplyDisplayMetrics => true;
    protected override ushort[] Controls => [0, 350, 50, 0];
    protected override int CompatibilityOffset => 0x003A;
    protected override int InstanceOffset => 0x08B8;
    protected override int DeviceContextOffset => 0x08B2;
    protected override int SystemPointerOffset => 0x08B4;
    protected override int ModulePointerOffset => 0x08BA;

    // Use the guest's RGB values directly on a true-color surface.
    public override void ValidateBlankResult(ushort result)
    {
        if (result != Core.AfterDark.AfterDarkHostContract.HueSaturationPaletteRequest)
            throw new NotSupportedException($"Unexpected Wrap Around BLANK reply {result}.");
    }
}
