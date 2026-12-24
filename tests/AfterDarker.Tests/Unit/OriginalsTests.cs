using AfterDarker.Core.Ne;
using AfterDarker.Core.Rendering;
using AfterDarker.Core.Win16;
using AfterDarker.Runtime;
using AfterDarker.Tutorials.Fixtures;

namespace AfterDarker.Tests.Unit;

[TestClass]
[TestCategory("Unit")]
public sealed class OriginalsTests
{
    [TestMethod]
    public void MountainsUsesFixedEarthControlsAndABoundedColorSurface()
    {
        var profile = new MountainsProfile();
        Assert.AreEqual("mountains", SupportedModules.FindByHash(profile.Sha256)!.Id);
        Assert.IsTrue(profile.RetainX87);
        Assert.IsFalse(profile.TrapUnknownImports);
        Assert.AreEqual(200_000, profile.InstructionLimit);
        profile.ValidateOptions(new(800, 600));
        Assert.Throws<ArgumentOutOfRangeException>(() => profile.ValidateOptions(new(801, 600)));
        Assert.Throws<ArgumentOutOfRangeException>(() => profile.ValidateOptions(new(800, 601)));
        Assert.Throws<ArgumentOutOfRangeException>(() => profile.ValidateOptions(new(127, 480)));
        var records = profile.CreateRecords(new());
        CollectionAssert.AreEqual(new byte[] { 2, 0, 2, 0, 3, 0, 50, 0 }, records.Module[6..14]);
        CollectionAssert.AreEqual(new byte[] { 96, 0, 96, 0 }, records.System[16..20]);
    }

    [TestMethod]
    public void InstructionBudgetsBelongToTheIndividualProfile()
    {
        Assert.AreEqual(50_000, new MondrianProfile().InstructionLimit);
        Assert.AreEqual(200_000, new RoseProfile().InstructionLimit);
        Assert.AreEqual(1_000_000, new WarpProfile().InstructionLimit);
        Assert.AreEqual(2_000_000, new ZotProfile().InstructionLimit);
        var penrose = new PenroseProfile();
        Assert.AreEqual(8_000_000, penrose.InstructionLimit);
        penrose.ValidateOptions(new(800, 600));
        Assert.Throws<ArgumentOutOfRangeException>(() => penrose.ValidateOptions(new(801, 600)));
        Assert.Throws<ArgumentOutOfRangeException>(() => penrose.ValidateOptions(new(800, 601)));
    }

    private static NeLoadPlan Prepare(byte[] file, bool retain = true) =>
        NeLoadPlan.CreateWithImportResolver(file, NeLoadPlan.PlaceSegments(NeReader.Read(file)),
            _ => new(0x80, 0x1234), retainX87: retain);

    private static byte[] WithFixup(byte form, byte[] site)
    {
        var file = RelocationDemo.Create();
        new byte[] { 5, 7, 0x30, 0, form, 0, 0, 0 }.CopyTo(file, 0x35A);
        site.CopyTo(file, 0x330);
        return file;
    }

    [TestMethod]
    [DataRow(2, "9B36D8")]
    [DataRow(3, "9B2EDF")]
    [DataRow(4, "9B26DB")]
    [DataRow(5, "9BD9")]
    [DataRow(6, "909B")]
    public void HardwareSitesRequireOptInAndPreserveOriginalBytes(int form, string hex)
    {
        var site = Convert.FromHexString(hex);
        byte[] file = WithFixup((byte)form, site);
        Assert.Throws<NotSupportedException>(() => Prepare(file, false));
        var patch = Prepare(file).Patches[^1];
        CollectionAssert.AreEqual(site, patch.Before);
        CollectionAssert.AreEqual(site, patch.After);
        Assert.IsNull(patch.NextOffset);
    }

    [TestMethod]
    public void UnknownMalformedTruncatedAndOverlappingSitesAreRejected()
    {
        Assert.Throws<NotSupportedException>(() => Prepare(WithFixup(7, [0x90, 0x9B])));
        Assert.Throws<NotSupportedException>(() => Prepare(WithFixup(4, [0x9B, 0x26, 0x90])));
        var file = WithFixup(5, [0x9B, 0xDB]);
        file[0x35C] = 0x3F;
        Assert.Throws<InvalidDataException>(() => Prepare(file));
        file[0x35C] = 0x30;
        file.AsSpan(0x35A, 8).CopyTo(file.AsSpan(0x352));
        Assert.Throws<InvalidDataException>(() => Prepare(file));
    }

    [TestMethod]
    public void UnusedImportsStaySymbolicAndUncallable()
    {
        NeImport[] imports = [new("win87em", 1, null), new("USER", 12345, null)];
        Assert.Throws<NotSupportedException>(() => Win16Imports.BindImports(imports, 0x40));
        var traps = Win16Imports.BindImports(imports, 0x40, trapUnknown: true);
        Assert.AreNotEqual(traps[0].Address, traps[1].Address);
        foreach (var trap in traps)
        {
            Assert.AreEqual(Win16Imports.Handler.Unsupported, trap.Implementation);
            Assert.IsNull(trap.ArgumentBytes);
        }
    }

    [TestMethod]
    public void SourceInvertClipsAndRestoresPixelsOnTheSecondCopy()
    {
        var source = new PixelSurface(2, 1);
        source.LoadRgb([0, 0, 0, 0xFF, 0x0F, 0xF0]);
        var target = new PixelSurface(2, 1);
        byte[] original = [0xAA, 0x55, 0x33, 1, 2, 3];
        target.LoadRgb(original);
        void Copy() => target.CopyRegion(source, -1, 0, 2, 1, 0, 0, BitmapRasterOperation.SourceInvert);
        Copy();
        CollectionAssert.AreEqual(new byte[] { 0x55, 0x5A, 0xC3, 1, 2, 3 }, target.CopyRgb());
        Copy();
        CollectionAssert.AreEqual(original, target.CopyRgb());
    }
}
