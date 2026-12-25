namespace AfterDarker.Core.Win16;

/// <summary>INT 21h, AH=30h. DOS 4.00 ignores input AL and returns AL=major, AH=minor.</summary>
/// <remarks>MS-DOS 4.0 GETSET.ASM $GET_VERSION and MS_TABLE.ASM MSVERS.
/// See docs/research/dos-source-reference.md. The zero OEM/user fields are guest policy.</remarks>
public static class DosVersion
{
    public const byte GetVersion = 0x30;
    public const ushort Version = 0x0004;
    public const ushort OemAndUserHigh = 0;
    public const ushort UserLow = 0;
}
