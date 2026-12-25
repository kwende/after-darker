using System.Security.Cryptography;
using AfterDarker.Core.Win16;

namespace AfterDarker.Runtime;

/// <summary>AD20 Globe reads the original map via its normal INI and bitmap loading path.</summary>
/// <remarks>See docs/research/globe.md for the external map and rotation proof.</remarks>
internal sealed class GlobeProfile : BitmapModuleProfile
{
    public const string EarthSha256 = "17001EFEB86F6E5A3035C7E12A7A90A5DA48E05C99D9C1E7D3E80CE68868D3A2";
    internal override Win16FileInput InputFile { get; }

    public GlobeProfile(ReadOnlySpan<byte> source)
    {
        byte[] bitmap = source.ToArray();
        if (Convert.ToHexString(SHA256.HashData(bitmap)) != EarthSha256)
            throw new InvalidDataException("Globe requires the original EARTH.BMP.");
        InputFile = new("AD_PREFS.INI", "After Dark", "GlobeFile", @"C:\AFTERDRK\BITMAPS\EARTH.BMP", bitmap);
    }

    public override string Name => "Globe";
    public override string Sha256 => SupportedModules.GlobeSha256;
    public override int ExpectedInitializationInterrupts => 7;
    // The original projects the map in guest code, around 512,000 instructions per draw.
    public override int InstructionLimit => 1_000_000;
    internal override bool TrapUnknownImports => true;
    internal override bool RetainX87 => true;
    protected override bool SupplyDisplayMetrics => true;
    protected override ushort[] Controls => [2, 40, 0, 0]; // Degrees per draw, movement speed, map button, mirror off.
    protected override int InstanceOffset => 0x11BC;
    protected override int CompatibilityOffset => 0x02B4;
    protected override int DeviceContextOffset => 0x11BA;
    protected override int SystemPointerOffset => 0x11B6;
    protected override int ModulePointerOffset => 0x11B2;

    public override void ValidateOptions(PlaybackOptions options)
    {
        base.ValidateOptions(options);
        if (options.Width is < 320 or > 800 || options.Height is < 240 or > 600)
            throw new ArgumentOutOfRangeException(nameof(options), "Globe requires a 320x240 to 800x600 guest surface.");
    }
}
