namespace AfterDarker.Core.Win16;

/// <summary>One host-supplied file named by one private profile entry. No host paths cross the gateway.</summary>
public sealed class Win16FileInput
{
    public string GuestPath { get; }
    internal ReadOnlyMemory<byte> Contents { get; }
    private readonly string profile, section, key;

    public Win16FileInput(string profile, string section, string key, string guestPath, ReadOnlySpan<byte> contents)
    {
        if (guestPath.Length is 0 or >= 128 || guestPath.Any(c => c is < ' ' or > '~'))
            throw new ArgumentException("Expected a short ASCII path for Win16 OFSTRUCT.", nameof(guestPath));
        GuestPath = guestPath;
        this.profile = profile;
        this.section = section;
        this.key = key;
        Contents = contents.ToArray();
    }

    internal bool Matches(string file, string group, string name) =>
        profile.Equals(file, StringComparison.OrdinalIgnoreCase) &&
        section.Equals(group, StringComparison.OrdinalIgnoreCase) &&
        key.Equals(name, StringComparison.OrdinalIgnoreCase);
}
