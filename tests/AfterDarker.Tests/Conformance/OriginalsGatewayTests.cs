using AfterDarker.Core.Ne;
using AfterDarker.Core.Rendering;
using AfterDarker.Core.Win16;
using AfterDarker.Tests.Fixtures;

namespace AfterDarker.Tests.Conformance;

public sealed partial class Win16ImportGatewayTests
{
    [TestMethod]
    public void RawResourceHasOneIdentityAndALockedGuestPointerUntilUnlockAndFree()
    {
        var (file, image) = BitmapResourceFixture.ResourceFile();
        file[^14] = 10; // RT_NAMETABLE type word in the final 16-byte record.
        var raw = image.Resources[0] with { Type = new(10, null) };
        var catalog = new NeResourceCatalog(file, image with { Resources = [raw, image.Resources[1]] });
        using var setup = new Probe(resources: new(DllData, catalog));
        setup.Guest.Write(new(Data, 0x350), "sprite\0"u8.ToArray());
        setup.Guest.Write(new(DllData, 0), file[..raw.Length]);
        setup.Services.RegisterRawResource(1, new(DllData, 0), raw.Length);
        Assert.AreEqual(DllData, setup.Services.FindResource(DllData, new(0, 1), new(0, 10)));
        Assert.AreEqual((ushort)0, setup.Services.FindResource(9, new(0, 1), new(0, 10)));
        Assert.AreEqual((ushort)0, setup.Services.LoadResource(DllData, 0xFFFF));
        Assert.AreEqual(default(FarPointer16), setup.Services.LockResource(DllData));

        var code = new List<byte>();
        setup.EmitCall(code, "FindResource", DllData, Data, 0x350, 0, 10);
        code.AddRange([0x68, (byte)DllData, 0, 0x50]); // instance, returned HRSRC
        setup.EmitCall(code, "LoadResource");
        code.Add(0x50); setup.EmitCall(code, "LockResource");
        code.AddRange([0xA3, 0x20, 0, 0x89, 0x16, 0x22, 0]);
        setup.EmitCall(code, "FreeResource", DllData); // still locked
        setup.EmitCall(code, "GlobalUnlock", DllData);
        setup.EmitCall(code, "FreeResource", DllData);
        var final = setup.Run(code);
        Assert.AreEqual((ushort)0, setup.Word(0x20));
        Assert.AreEqual(DllData, setup.Word(0x22));
        Assert.AreEqual(1u, setup.Calls[3].Returned);
        Assert.AreEqual((ushort)0, final.Ax);
        Assert.AreEqual(0, setup.Services.LoadedResourceCount);
        Assert.AreEqual((ushort)1, setup.Services.FreeResource(DllData));
        Assert.AreEqual(default(FarPointer16), setup.Services.LockResource(DllData));
        AssertFamilyReturns(setup);
    }

    [TestMethod]
    public void RectangularDifferenceCanReplaceItsOwnInputAndClipAfterDeletion()
    {
        using var setup = new Probe(drawing: true);
        var code = new List<byte>();
        setup.EmitCall(code, "CreateRectRgn", 0xFFFF, 0xFFFE, 6, 5);
        setup.EmitCall(code, "CreateRectRgn", 2, 1, 5, 4);
        setup.EmitCall(code, "CombineRgn", 0x700, 0x700, 0x701, 4);
        setup.EmitCall(code, "FillRgn", 0x103, 0x700, Win16Drawing.WhiteBrushHandle);
        setup.EmitCall(code, "SelectClipRgn", 0x103, 0x700);
        setup.EmitCall(code, "DeleteObject", 0x700);
        setup.EmitCall(code, "CombineRgn", 0x701, 0x701, 0x701, 4);
        setup.EmitCall(code, "DeleteObject", 0x701);
        setup.Run(code);
        Assert.AreEqual(3u, setup.Calls[2].Returned);
        Assert.AreEqual(1u, setup.Calls[3].Returned);
        Assert.AreEqual(3u, setup.Calls[4].Returned);
        Assert.AreEqual(1u, setup.Calls[6].Returned);
        Assert.AreEqual((30 - 9) * 3, setup.Surface.CopyRgb().Count(b => b == 255));
        var drawing = setup.Services.State.Drawing!;
        Assert.AreEqual(uint.MaxValue, drawing.SetPixel(0x103, 2, 1, 0));
        Assert.AreEqual(0, drawing.LiveRegionCount);
        ushort first = drawing.CreateRegion(new(0, 0, 3, 2), false);
        ushort second = drawing.CreateRegion(new(1, 0, 4, 2), false);
        Assert.AreEqual((ushort)2, drawing.CombineRgn(second, first, second, 4));
        Assert.AreEqual((ushort)0, drawing.CombineRgn(first, second, 0, 4));
        Assert.AreEqual((ushort)2, drawing.CombineRgn(first, second, first, 1));
        Assert.AreEqual((ushort)2, drawing.GetRgnBox(first, out var box));
        Assert.AreEqual(new Rectangle16(0, 0, 1, 2), box);
        Assert.Throws<NotSupportedException>(() => drawing.CombineRgn(first, second, first, 2));
        AssertFamilyReturns(setup);
    }

    [TestMethod]
    public void GetObjectWritesOnlyTheWordAlignedBitmap16Descriptor()
    {
        using var setup = new Probe(drawing: true);
        ushort handle = setup.Services.State.Drawing!.CreateBitmap(new(3, 2, 24, new byte[18]));
        var code = new List<byte>();
        setup.EmitCall(code, "GetObject", handle, 0xFFFF, Data, 0x20);
        setup.EmitCall(code, "GetObject", handle, 14, Data, 0x20);
        setup.EmitCall(code, "DeleteObject", handle);
        setup.Run(code);
        Assert.AreEqual(0u, setup.Calls[0].Returned);
        Assert.AreEqual(14u, setup.Calls[1].Returned);
        CollectionAssert.AreEqual(new byte[] { 0, 0, 3, 0, 2, 0, 10, 0, 1, 24, 0, 0, 0, 0, 0xCC },
            setup.Guest.Read(new(Data, 0x20), 15));
        Assert.AreEqual((ushort)0, setup.Services.GetObject(handle, 14, new(Data, 0x20)));
        AssertFamilyReturns(setup);
    }

    [TestMethod]
    public void FloatingPointStackSurvivesAnImportAndDoesNotCrossGuests()
    {
        using var first = new Probe();
        using var second = new Probe();
        // FNINIT, FLD1. Leave the first engine's nonempty x87 stack alive.
        first.Run([0xDB, 0xE3, 0xD9, 0xE8]);
        var code = new List<byte> { 0xDF, 0xE0, 0xA3, 0x20, 0, 0xDB, 0xE3, 0xD9, 0xE8 };
        second.EmitCall(code, "GetTickCount");
        // FLD1, FADDP ST(1),ST, FISTP word ptr [22h].
        code.AddRange([0xD9, 0xE8, 0xDE, 0xC1, 0xDF, 0x1E, 0x22, 0]);
        second.Run(code);
        Assert.AreEqual(0, second.Word(0x20) & 0x3800);
        Assert.AreEqual((ushort)2, second.Word(0x22));
        AssertFamilyReturns(second);
    }
}
