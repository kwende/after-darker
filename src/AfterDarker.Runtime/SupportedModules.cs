using System.Security.Cryptography;
using AfterDarker.Core.AfterDark;

namespace AfterDarker.Runtime;

/// <summary>Verified artifact identities, not file names or a claim of general AD compatibility.</summary>
public static class SupportedModules
{
    /// <summary>Original AD20 CLOCKS.AD. The distinct AD30 CLOX3.AD is outside this profile.</summary>
    public const string ClocksSha256 = "D3D85EF3AE2A510021086D7ED160AAF38F7B90209C0296BC83E1956F90F3A86F";
    /// <summary>AD20 MARBLES.AD with the verified resource and math libraries.</summary>
    public const string MarblesSha256 = "F49847FEEF36A2BE22215C36F76BD82A2152B30794D841914A78A2CC6C22B389";
    /// <summary>AD20 Vertigo, with its own animated logical palette.</summary>
    public const string VertigoSha256 = "E15A2A1F36B5411EE8D42668E478E45D53C7EE61B1668936EAEEB8A122928735";
    /// <summary>AD20 GLOBE.AD, with the original external Earth bitmap.</summary>
    public const string GlobeSha256 = "89841C1100D97CEB306C88D35A5509402B99507941E6A5910F31EC0287F20B07";
    /// <summary>AD20 AQUA.AD, with the pinned AD_RSRC and WIN87EM guest libraries.</summary>
    public const string AquaticRealmSha256 = "91C06F1A7F8283D5811F63E964CBF6BBC6B2BEFFC3BBCD897023CDDA94A34440";
    /// <summary>AD20 MOUNTAIN.AD, also found as Mountains.ad.</summary>
    public const string MountainsSha256 = "601D1799169530D319A625B40A18DFA7633B00E27518BB0B3DDDE02E1C44DC86";
    /// <summary>AD20 Penrose, original color tiles and the full drawing area.</summary>
    public const string PenroseSha256 = "42C32067DA430B3D4C68B99F196267173AE9E7571A4D8400CF06A2673799093A";
    /// <summary>Verified Wrap Around revision.</summary>
    public const string WrapAroundSha256 = "5BE395E7C04CA464076380951F2B6784AA1F1E18575E62E2C71BB586DF9F1B7A";
    /// <summary>Verified Rose revision.</summary>
    public const string RoseSha256 = "D880905B9968C29E26E3C28366E018FE1BE2C2A2FB3235EF2DA8130CCB704153";
    /// <summary>Verified Down the Drain revision.</summary>
    public const string DownTheDrainSha256 = "63891148DA31989B27352A8C9ABC2788E776FC378E858E63340BC6B7CD79237B";
    /// <summary>Verified Warp revision.</summary>
    public const string WarpSha256 = "EF06487ABA54ED687771E3E151B8DDEC2F93E6A7C7BFBD91B4C68C10351E8AC7";
    /// <summary>Verified Starry Night revision.</summary>
    public const string StarryNightSha256 = "B3881912392A4A9324945AB7D82C17D306ED65D650FDED5638EB9FAF16DB2D18";

    /// <summary>Exact AD30 Spheres artifact verified with fixed color and periodic-clear controls.</summary>
    public const string SpheresSha256 = "E9F416BB9DE55020522C77FF45C4D2DD22F6DD80C96C52FE0EABE400859A453F";
    /// <summary>Exact AD30 Puzzle artifact verified through hand rolled ScrollDC.</summary>
    public const string PuzzleSha256 = "1E25FBC9567DA400A09A7056D90178BD6D329BA7B262F44573904C8922F53F5D";
    /// <summary>Exact Can of Worms artifact analyzed for the bitmap-family profile.</summary>
    public const string CanOfWormsSha256 = "1FD824FCDA5ED65D3903E5158B8F20A2F2C2614E5E64EA48E0EB14B81D27D72E";
    /// <summary>Exact GeoBounce artifact analyzed for the bitmap-family profile.</summary>
    public const string GeoBounceSha256 = "19B6058BB0EF1D63E5A081894837FC5E17224F11B907EF4C08697C948FED32A5";
    /// <summary>Exact Nocturnes artifact analyzed for the bitmap-family profile.</summary>
    public const string NocturnesSha256 = "525AC95FAAB662835D497D3D491512BC2F24A7AA752C1CE014B413288E3036BF";
    /// <summary>Exact Punch Out artifact analyzed for the bitmap-family profile.</summary>
    public const string PunchOutSha256 = "FABAFCEBF8638660C00B3E4314F0D72E5F4B796907A0B1A4E8E4AF3B582B6FC2";
    /// <summary>Analyzed Gravity artifact, using four colored balls and unavailable audio.</summary>
    public const string GravitySha256 = "ADDF0B0A5A9F2341C2EE094398F02AC98BC7306BB2938A41905AE66F734E0482";
    /// <summary>Exact Stained Glass artifact analyzed with fixed color controls.</summary>
    public const string StainedGlassSha256 = "694BDDF2C92E84A2171D3C3885CBBD2A02067D934B9C6F8CE6E298B40AB4096C";
    /// <summary>Exact Shapes artifact verified with Color and Clear Screen First enabled.</summary>
    public const string ShapesSha256 = "16E51D41E4BA8E05EBF9ED5E4A59FDCFD32255634304E38DAC2BA93AE1C4C67C";
    /// <summary>Exact Hard Rain artifact verified with five drops, size 20 and Clear Screen First.</summary>
    public const string HardRainSha256 = "0A93389EFC588962EAF0FE683836EFCB934BF1D036B2316FF202212A0800B331";
    /// <summary>Exact String Theory artifact verified with three groups of 100 strings.</summary>
    public const string StringTheorySha256 = "76A6905FBA156A2B510EE645511B74EA7DECE650BAA62781941D4FE95B9B66B8";
    /// <summary>Exact Zot! artifact verified with Few forks and Stormy frequency.</summary>
    public const string ZotSha256 = "B1C71AC07BD0CB55BF520B5E2BD69127726206136FE0AE7BB85A4B04ABB04E76";
    /// <summary>Exact Magic artifact verified with a 100-line trail and horizontal mirroring.</summary>
    public const string MagicSha256 = "777DFD7BEA0084E3947EFCD2E4E3E3ACD9BA22445F51D6AB8C19EFC7ABCC2763";
    /// <summary>Exact Lasers artifact verified with three rays and its movable local-heap history.</summary>
    public const string LasersSha256 = "8B800EABA0E1F121EF52947BB116FC6254724CEEB5E460315DF0F21E347AC430";
    /// <summary>Exact known Spiral Gyra artifact; names and extensions are insufficient evidence.</summary>
    public const string SpiralGyraSha256 = "8098AC464BA204E81719828ECDDB9DC78058231EF105F8B512072C21E3167529";
    /// <summary>Exact Rainstorm artifact exercised by the local integration suite.</summary>
    public const string RainstormSha256 = "41611FED9E314B2F4F1C0653D1A5B948E41E70E464293D2F6489691E4C8DF5C7";
    /// <summary>Exact Fade Away artifact verified with the Radar effect and a white initial image.</summary>
    public const string FadeAwaySha256 = "D224AF9A0EA75F3B4C24A837F9743B13851D3ACB03BE3607E0C9094DF6E28B21";
    /// <summary>Supported original revisions. Stable IDs distinguish these from native recreations.</summary>
    public static IReadOnlyList<SupportedArtifact> Artifacts { get; } = Array.AsReadOnly(new SupportedArtifact[]
    {
        new("mondrian", "Mondrian", MondrianInitialization.Sha256),
        new("spiral-gyra", "Spiral Gyra", SpiralGyraSha256),
        new("rainstorm", "Rainstorm", RainstormSha256),
        new("fade-away", "Fade Away", FadeAwaySha256),
        new("lasers", "Lasers", LasersSha256),
        new("magic", "Magic", MagicSha256),
        new("string-theory", "String Theory", StringTheorySha256),
        new("zot", "Zot!", ZotSha256),
        new("hard-rain", "Hard Rain", HardRainSha256),
        new("shapes", "Shapes", ShapesSha256),
        new("wrap-around", "Wrap Around", WrapAroundSha256),
        new("rose", "Rose", RoseSha256),
        new("down-the-drain", "Down the Drain", DownTheDrainSha256),
        new("warp", "Warp", WarpSha256),
        new("starry-night", "Starry Night", StarryNightSha256),
        new("spheres", "Spheres", SpheresSha256),
        new("stained-glass", "Stained Glass", StainedGlassSha256),
        new("gravity", "Gravity", GravitySha256),
        new("penrose", "Penrose", PenroseSha256),
        new("mountains", "Mountains", MountainsSha256),
        new("aquatic-realm", "Aquatic Realm", AquaticRealmSha256),
        new("clocks", "Clocks", ClocksSha256),
        new("globe", "Globe", GlobeSha256),
        new("vertigo", "Vertigo", VertigoSha256),
        new("marbles", "Marbles", MarblesSha256),
        new("puzzle", "Puzzle", PuzzleSha256),
        new("can-of-worms", "Can of Worms", CanOfWormsSha256),
        new("geobounce", "GeoBounce", GeoBounceSha256),
        new("nocturnes", "Nocturnes", NocturnesSha256),
        new("punch-out", "Punch Out", PunchOutSha256),
    });

    /// <summary>Look up an exact artifact hash without allocating or executing a guest.</summary>
    public static SupportedArtifact? FindByHash(string sha256) =>
        Artifacts.FirstOrDefault(artifact => string.Equals(artifact.Sha256, sha256, StringComparison.OrdinalIgnoreCase));

    /// <summary>Identify a tested revision by bytes; a filename is never evidence of compatibility.</summary>
    public static string Identify(ReadOnlySpan<byte> file) => IdentifyArtifact(file).DisplayName;

    internal static SupportedArtifact IdentifyArtifact(ReadOnlySpan<byte> file) =>
        FindByHash(Convert.ToHexString(SHA256.HashData(file)))
        ?? throw new NotSupportedException($"This AD revision is not supported. Supported modules: {string.Join(", ", Artifacts.Select(artifact => artifact.DisplayName))}. File names alone do not identify a supported version.");

    /// <summary>Construct the selected profile and shared session without yet executing guest code.</summary>
    public static IAnimationSession Open(byte[] file, PlaybackOptions options, SessionTiming? timing = null,
        DiagnosticOptions? diagnostics = null, TextWriter? output = null, IReadOnlyList<GuestLibrary>? libraries = null, byte[]? bitmap = null)
    {
        var identity = IdentifyArtifact(file);
        string name = identity.DisplayName;
        // Direct callers must meet exactly the same revision contract as discovery.
        var supplied = libraries?.ToArray() ?? [];
        foreach (var required in identity.RequiredLibraries)
            if (!supplied.Any(lib => lib.Sha256 == required.Sha256))
                throw new InvalidDataException($"{name} requires {required.FileName} with SHA-256 {required.Sha256}.");
        if (supplied.Length != identity.RequiredLibraries.Count)
            throw new InvalidDataException($"Unexpected guest library for {name}.");
        if (bitmap is not null && identity.RequiredBitmap is null)
            throw new InvalidDataException($"Unexpected external bitmap for {name}.");
        return name switch
        {
            "Marbles" => new AfterDarkSession<BitmapModuleState>(file, new MarblesProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output, libraries: supplied),
            "Vertigo" => new AfterDarkSession<BitmapModuleState>(file, new VertigoProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "Globe" => new AfterDarkSession<BitmapModuleState>(file, new GlobeProfile(bitmap), options,
                timing: timing, diagnostics: diagnostics, output: output, libraries: supplied),
            "Clocks" => new AfterDarkSession<BitmapModuleState>(file, new ClocksProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output, libraries: supplied),
            "Aquatic Realm" => new AfterDarkSession<BitmapModuleState>(file, new AquaticRealmProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output, libraries: supplied),
            "Mondrian" => new MondrianSession(file, options.ForMondrian(), timing: timing, diagnostics: diagnostics, output: output),
            "Spiral Gyra" => new AfterDarkSession<SpiralGyraState>(file, new SpiralGyraProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "Rainstorm" => new AfterDarkSession<RainstormState>(file, new RainstormProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "Fade Away" => new AfterDarkSession<FadeAwayState>(file, new FadeAwayProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "Lasers" => new AfterDarkSession<LasersState>(file, new LasersProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "Magic" => new AfterDarkSession<MagicState>(file, new MagicProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "String Theory" => new AfterDarkSession<StringTheoryState>(file, new StringTheoryProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "Zot!" => new AfterDarkSession<ZotState>(file, new ZotProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "Hard Rain" => new AfterDarkSession<HardRainState>(file, new HardRainProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "Shapes" => new AfterDarkSession<ShapesState>(file, new ShapesProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "Wrap Around" => new AfterDarkSession<BitmapModuleState>(file, new WrapAroundProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "Rose" => new AfterDarkSession<BitmapModuleState>(file, new RoseProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "Down the Drain" => new AfterDarkSession<BitmapModuleState>(file, new DownTheDrainProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "Warp" => new AfterDarkSession<BitmapModuleState>(file, new WarpProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "Starry Night" => new AfterDarkSession<StarryNightState>(file, new StarryNightProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "Spheres" => new AfterDarkSession<SpheresState>(file, new SpheresProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "Stained Glass" => new AfterDarkSession<StainedGlassState>(file, new StainedGlassProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "Penrose" => new AfterDarkSession<BitmapModuleState>(file, new PenroseProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "Mountains" => new AfterDarkSession<BitmapModuleState>(file, new MountainsProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "Puzzle" => new AfterDarkSession<BitmapModuleState>(file, new PuzzleProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "Gravity" => new AfterDarkSession<GravityState>(file, new GravityProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),

            "Can of Worms" => new AfterDarkSession<BitmapModuleState>(file, new CanOfWormsProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "GeoBounce" => new AfterDarkSession<BitmapModuleState>(file, new GeoBounceProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "Nocturnes" => new AfterDarkSession<BitmapModuleState>(file, new NocturnesProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            "Punch Out" => new AfterDarkSession<BitmapModuleState>(file, new PunchOutProfile(), options,
                timing: timing, diagnostics: diagnostics, output: output),
            _ => throw new InvalidOperationException()
        };
    }
}
