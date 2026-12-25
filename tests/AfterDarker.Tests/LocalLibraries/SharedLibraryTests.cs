using System.Security.Cryptography;
using AfterDarker.Core.AfterDark;
using AfterDarker.Core.Ne;
using AfterDarker.Core.Rendering;
using AfterDarker.Core.Win16;
using AfterDarker.Runtime;
using AfterDarker.Tests.Fixtures;
using UnicornEngine.Const;

namespace AfterDarker.Tests.LocalLibraries;

/// <summary>Opt-in link proof. Original images remain in the user's private collection.</summary>
[TestClass]
[TestCategory("LocalLibraries")]
public sealed class SharedLibraryTests
{
    private const string RootHash = "91C06F1A7F8283D5811F63E964CBF6BBC6B2BEFFC3BBCD897023CDDA94A34440";
    private static string Collection => Environment.GetEnvironmentVariable("AFTER_DARKER_WIN98")
        ?? throw new InvalidOperationException("Set AFTER_DARKER_WIN98 to the collection containing WINDOWS and AFTERDRK.");

    private static GuestLibrary Helper() => new("AD_RSRC", GuestLibrary.AfterDarkResourcesSha256,
        File.ReadAllBytes(Path.Combine(Collection, "WINDOWS", "AD_RSRC.DLL")));

    private static GuestLibrary Win87Em() => new("WIN87EM", GuestLibrary.Win87EmSha256,
        File.ReadAllBytes(Path.Combine(Collection, "WINDOWS", "SYSTEM", "WIN87EM.DLL")));

    private static (byte[] Root, GuestLibrary Helper) Inputs()
    {
        var root = File.ReadAllBytes(Path.Combine(Collection, "AFTERDRK", "AD20", "AQUA.AD"));
        Assert.AreEqual(RootHash, Convert.ToHexString(SHA256.HashData(root)));
        return (root, Helper());
    }

    [TestMethod]
    public async Task RotationRequiresBothLibrariesAndRevalidatesAfterDiscovery()
    {
        string folder = Directory.CreateTempSubdirectory("aqua-discovery-").FullName;
        string module = Path.Combine(folder, "AQUA.AD");
        string resource = Path.Combine(folder, "AD_RSRC.DLL");
        string math = Path.Combine(folder, "WIN87EM.DLL");
        string duplicate = Path.Combine(folder, "Aquatic Realm.ad.dll");
        try
        {
            var (root, helper) = Inputs();
            File.WriteAllBytes(module, root);
            File.WriteAllBytes(duplicate, root);
            var missing = await AfterDarkLibrary.DiscoverAsync(folder);
            Assert.AreEqual(0, missing.Artifacts.Count);
            StringAssert.Contains(missing.Diagnostics.Single(), "AD_RSRC.DLL");
            StringAssert.Contains(missing.Diagnostics.Single(), "WIN87EM.DLL");
            Assert.Throws<InvalidDataException>(() => SupportedModules.Open(root, new(), libraries: [helper]));
            File.WriteAllBytes(resource, helper.File);
            File.WriteAllBytes(math, [0x4D, 0x5A]);
            Assert.AreEqual(0, (await AfterDarkLibrary.DiscoverAsync(folder)).Artifacts.Count);
            File.WriteAllBytes(math, Win87Em().File);
            var artifact = (await AfterDarkLibrary.DiscoverAsync(folder)).Artifacts.Single();
            Assert.AreEqual("aquatic-realm", artifact.Identity.Id);
            var selected = await AfterDarkLibrary.ReadFileAsync(module);
            Assert.AreEqual(2, selected.Libraries.Count);
            File.WriteAllBytes(resource, [0x4D, 0x5A]);
            Assert.Throws<InvalidDataException>(() => AfterDarkLibrary.ReadForPlayback(artifact));
        }
        finally
        {
            foreach (string path in new[] { module, resource, math, duplicate }) File.Delete(path);
            Directory.Delete(folder);
        }
    }

    [TestMethod]
    public async Task StopAtSpawningImageFinishesInitializationThenReleasesAllOwners()
    {
        var artifact = (await AfterDarkLibrary.DiscoverAsync(Collection)).Artifacts
            .Single(a => a.Identity.Sha256 == RootHash);
        await using var player = new AfterDarkPlayer(artifact);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(35));
        var screen = new byte[640 * 480 * 3];
        FrameInfo? loading;
        while (!player.Frames.TryCopyTo(screen, out loading))
        {
            if (player.Completion.IsCompleted) await player.Completion;
            await Task.Delay(10, timeout.Token);
        }
        Assert.IsTrue(loading is { IsIntermediate: true, DrawCalls: 0 });
        Assert.IsTrue(screen.AsSpan(0, 640 * 14 * 3).Contains((byte)255));
        Assert.IsTrue(screen.AsSpan((480 - 64) * 640 * 3).ContainsAnyExcept((byte)0));
        await player.StopAsync().WaitAsync(timeout.Token);
        var result = await player.Completion;
        Assert.IsTrue(result.HasShutdownEvidence);
        Assert.AreEqual(0, result.GlobalHeap.LiveBlocks);
        Assert.AreEqual(184L, result.GlobalHeap.ModuleBytesReleased);
    }

    [TestMethod]
    public void AllAquaticRealmReferencesResolveToOriginalCode()
    {
        var (root, helper) = Inputs();
        var linked = new GuestLinker(root, [helper], enableDrawing: true, trapUnknown: true, retainX87: true);
        var dll = linked.Dependencies.Single().Plan;
        var imports = linked.Root.Patches.Where(p => p.Relocation?.Import?.Module == "AD_RSRC").ToArray();
        Assert.AreEqual(34, imports.Select(p => p.Relocation!.Import!.Ordinal).Distinct().Count());
        foreach (var patch in imports)
        {
            var entry = dll.Image.Entries.Single(e => e.Ordinal == patch.Relocation!.Import!.Ordinal);
            Assert.AreEqual(dll.ResolveCode(entry.Address!.Value), patch.Target);
        }
        Assert.IsFalse(linked.Bindings.Any(b => b.Import.Module == "AD_RSRC"));
        Assert.AreEqual(4, linked.Root.Patches.Count(p => p.Relocation?.Additive == true));
        Console.WriteLine($"{imports.Length} call/address sites, {dll.Segments.Count} helper segments, {linked.Bindings.Count} gateway bindings.");
    }

    [TestMethod]
    [DataRow("CLOCKS", "D3D85EF3AE2A510021086D7ED160AAF38F7B90209C0296BC83E1956F90F3A86F", 39)]
    [DataRow("GLOBE", "89841C1100D97CEB306C88D35A5509402B99507941E6A5910F31EC0287F20B07", 31)]
    [DataRow("MARBLES", "F49847FEEF36A2BE22215C36F76BD82A2152B30794D841914A78A2CC6C22B389", 49)]
    public void OtherSelectedCallersLinkToTheSameLibrary(string name, string expected, int count)
    {
        var file = File.ReadAllBytes(Path.Combine(Collection, "AFTERDRK", "AD20", name + ".AD"));
        Assert.AreEqual(expected, Convert.ToHexString(SHA256.HashData(file)));
        var linked = new GuestLinker(file, [Helper(), Win87Em()], enableDrawing: true, trapUnknown: true, retainX87: true);
        var imports = linked.Root.Patches.Where(p => p.Relocation?.Import?.Module == "AD_RSRC");
        Assert.AreEqual(count, imports.Select(p => p.Relocation!.Import!.Ordinal).Distinct().Count());
        Assert.IsFalse(linked.Bindings.Any(b => b.Import.Module is "AD_RSRC" or "WIN87EM"));
    }

    // Two linked images for isolated call-site tests. Neither DLL's startup executes.
    private static (GuestLinker Linked, Win16Api Services, List<Win16CallTrace> Calls) MapHelperProbe(SegmentedGuest guest)
    {
        var (root, helper) = Inputs();
        var linked = new GuestLinker(root, [helper], enableDrawing: true, trapUnknown: true, retainX87: true);
        var dll = linked.Dependencies.Single();
        var layout = linked.Layout;
        foreach (var segment in linked.Root.Segments.Concat(dll.Plan.Segments))
            guest.Map(segment.Placement.Selector, segment.Placement.LinearBase, segment.Bytes, !segment.Source.IsData);
        guest.Map(layout.Stack, SessionMemoryLayout.LinearBase(layout.Stack), new byte[4096], false);
        guest.Map(layout.Gateway, SessionMemoryLayout.LinearBase(layout.Gateway), new byte[4096], true);
        guest.Install(layout.Gateway);
        var data = linked.Root.Segments.Single(s => s.Source.Number == linked.Root.Image.Header.AutomaticDataSegment);
        ushort owner = data.Placement.Selector;
        ushort heap = linked.Root.Image.Header.HeapBytes;
        var services = new Win16Api(new(guest, new(new(owner, (ushort)(data.Bytes.Length - heap)), heap))
        {
            ModuleResources = GuestModuleFiles.ForRoot(owner, root, linked.Root.Image),
            Drawing = new Win16Drawing()
        });
        services.State.RegisterLibrary(GuestModuleFiles.ForLibrary(dll), null);
        var windows = new Win16ImportGateway(guest, linked.Bindings, services, new(guest, layout.Stack, 0x1000));
        var calls = new List<Win16CallTrace>();
        guest.DispatchGateway = () => calls.Add(windows.Dispatch());
        Win16RegisterConvention.SetUpPrologRegisters(guest, new(owner, heap, layout.Stack, 0x1000));
        return (linked, services, calls);
    }

    [TestMethod]
    public void OriginalHelperStoresItsOwnFileName()
    {
        using var guest = new SegmentedGuest();
        var (linked, services, _) = MapHelperProbe(guest);
        var dll = linked.Dependencies.Single();
        Assert.AreEqual(@"C:\AFTERDRK\AQUA.AD", services.State.ModuleResources!.GuestPath);
        guest.Set(X86.UC_X86_REG_DS, dll.Instance);
        // Reproduce the original startup store of DI at DS:001D, then stop before RETF.
        guest.Write(new(dll.Instance, 0x1D), BitConverter.GetBytes(dll.Instance));
        var result = guest.RunUntil("filename", dll.Plan.ResolveCode(new(1, 0x1574)), dll.Plan.ResolveCode(new(1, 0x15B1)));
        Assert.AreEqual((ushort)22, result.Ax);
        byte[] saved = guest.Read(new(dll.Instance, 0x40C), 4);
        var buffer = new FarPointer16(BitConverter.ToUInt16(saved, 2), BitConverter.ToUInt16(saved, 0));
        CollectionAssert.AreEqual("C:\\WINDOWS\\AD_RSRC.DLL\0"u8.ToArray(), guest.Read(buffer, 23));
    }

    [TestMethod]
    public void OriginalHelperCreatesAndDeletesItsPaletteAfterFreeingTheInput()
    {
        using var guest = new SegmentedGuest();
        var (linked, services, calls) = MapHelperProbe(guest);
        var dll = linked.Dependencies.Single();
        var drawing = services.State.Drawing!;
        guest.Set(X86.UC_X86_REG_DS, dll.Instance);
        // Independently run the original PUSH 256 and palette construction.
        // Stop at the far CALL, with the LOGPALETTE pointer still on the stack.
        var ready = guest.RunUntil("palette", dll.Plan.ResolveCode(new(1, 0x003E)), dll.Plan.ResolveCode(new(2, 0x3BE6)));
        byte[] argument = guest.Read(new(ready.Ss, ready.Sp), 4);
        var palette = new FarPointer16(BitConverter.ToUInt16(argument, 2), BitConverter.ToUInt16(argument, 0));
        Assert.AreEqual((calls[^1].After.Dx, calls[^1].After.Ax), (palette.Selector, palette.Offset));
        byte[] bytes = guest.Read(palette, 4 + 256 * 4);
        Assert.AreEqual((ushort)0x0300, BitConverter.ToUInt16(bytes, 0));
        Assert.AreEqual((ushort)256, BitConverter.ToUInt16(bytes, 2));
        CollectionAssert.AreEqual(new byte[1024], bytes[4..]);

        // Resume through the original store, GlobalFree and caller cleanup.
        var created = guest.RunUntil("create palette", ready.Pc, dll.Plan.ResolveCode(new(1, 0x47)));
        Assert.AreEqual((ushort)0, created.Ax); // AD_RSRC's own success result.
        Assert.AreEqual((ushort)0x1000, created.Sp);
        ushort handle = calls.Single(c => c.Binding.Implementation == Win16Imports.Handler.CreatePalette).After.Ax;
        Assert.AreNotEqual((ushort)0, handle);
        byte[] globals = guest.Read(new(dll.Instance, 0x7A), 8);
        Assert.AreEqual(handle, BitConverter.ToUInt16(globals));
        Assert.AreEqual((ushort)256, BitConverter.ToUInt16(globals, 2));
        Assert.Throws<InvalidOperationException>(() => guest.Read(palette, 1));
        Assert.AreEqual(512, services.State.Blocks.HeapSnapshot().LiveBytes);
        CollectionAssert.AreEqual(new PaletteEntry16[256], drawing.CopyPaletteEntries(handle)!);

        // Run just the original cleanup call in the exit path, not a full WEP.
        var cleaned = guest.RunUntil("delete palette", dll.Plan.ResolveCode(new(1, 0x7F)), dll.Plan.ResolveCode(new(1, 0x84)));
        Assert.AreEqual(created.Sp, cleaned.Sp);
        var delete = calls.Single(c => c.Binding.Implementation == Win16Imports.Handler.DeleteObject);
        Assert.AreEqual(handle, delete.Arguments.Single());
        Assert.AreEqual(1u, delete.Returned);
        Assert.AreEqual(0, drawing.LivePaletteCount);
        Assert.AreEqual(0, services.State.Blocks.HeapSnapshot().LiveBlocks);
        CollectionAssert.AreEqual(new byte[8], guest.Read(new(dll.Instance, 0x7A), 8));
    }

    [TestMethod]
    public void OriginalAllocationAndReleaseRecoverTheMovableHandleFromTheSelector()
    {
        using var guest = new SegmentedGuest();
        var (linked, services, calls) = MapHelperProbe(guest);
        var dll = linked.Dependencies.Single();
        FarPointer16 Site(ushort offset) => dll.Plan.ResolveCode(new(1, offset));
        guest.Set(X86.UC_X86_REG_DS, dll.Instance);

        // Run the original filename-buffer allocation through the pointer store.
        var allocated = guest.RunUntil("AD_RSRC allocate", Site(0x1574), Site(0x159C));
        Assert.AreEqual((ushort)0x1000, allocated.Sp);
        byte[] pointer = guest.Read(new(dll.Instance, 0x40C), 4);
        var address = new FarPointer16(BitConverter.ToUInt16(pointer, 2), BitConverter.ToUInt16(pointer, 0));
        ushort handle = calls[0].After.Ax;
        Assert.AreNotEqual(handle, address.Selector);
        Assert.AreEqual((address.Selector, address.Offset), (calls[1].After.Dx, calls[1].After.Ax));
        CollectionAssert.AreEqual(new byte[81], guest.Read(address, 81));

        // Separately supply this pointer as the release wrapper's [BP+6] argument.
        // Original code forwards it to S1:02C6 and cleans up its own argument.
        guest.Set(X86.UC_X86_REG_BP, 0xC00);
        guest.Set(X86.UC_X86_REG_SP, 0xBE0);
        guest.Write(new(linked.Layout.Stack, 0xC06), pointer);
        var released = guest.RunUntil("AD_RSRC release", Site(0x369), Site(0x376));
        Assert.AreEqual((ushort)0xBE0, released.Sp);
        Assert.AreEqual(dll.Instance, released.Ds);
        CollectionAssert.AreEqual(new ushort?[] { 15, 18, 21, 19, 17 }, calls.Select(c => c.Binding.Import.Ordinal).ToArray());
        Assert.AreEqual(address.Selector, calls[2].Arguments.Single());
        Assert.AreEqual((address.Selector, handle), (calls[2].After.Dx, calls[2].After.Ax));
        Assert.IsTrue(calls.Skip(3).All(call => call.Arguments.Single() == handle && call.Returned == 0));
        Assert.AreEqual(new GlobalHeapSnapshot(1, 1, 0, 1, 0, 81, 0), services.State.Blocks.HeapSnapshot());
        Assert.AreEqual(0u, services.GlobalHandle(address.Selector));
        Assert.Throws<InvalidOperationException>(() => guest.Read(address, 1));
    }

    [TestMethod]
    public void OriginalObjectConstructionAndIndirectCallFindAquaticResources()
    {
        using var guest = new SegmentedGuest();
        var (linked, services, calls) = MapHelperProbe(guest);
        var dll = linked.Dependencies.Single();
        var layout = linked.Layout;
        ushort owner = services.State.ModuleResources!.Instance;
        FarPointer16 Site(ushort offset) => linked.Root.ResolveCode(new(3, offset));

        // AQUA S3:00D4 passes the address of a stack local to the real #34.
        guest.Write(new(owner, 0x9FF), BitConverter.GetBytes(AfterDarkHostContract.ReservedHdc));
        guest.Write(new(owner, 0xA01), BitConverter.GetBytes(owner));
        var created = guest.RunUntil("AQUA construct", Site(0xD4), Site(0xFB));
        Assert.AreEqual(owner, created.Ds);
        Assert.AreEqual(layout.Stack, created.Dx);
        var obj = new FarPointer16(created.Dx, created.Ax);
        Assert.AreEqual(created.Bp - 0x186, (int)obj.Offset);
        Assert.AreEqual(created.Sp + 2, (int)obj.Offset);
        byte[] fields = guest.Read(obj, 0x176);
        Assert.AreEqual(owner, BitConverter.ToUInt16(fields, 0));
        Assert.AreEqual("colors", System.Text.Encoding.ASCII.GetString(fields, 0x10A, 6));
        var table = new FarPointer16(BitConverter.ToUInt16(fields, 0x172), BitConverter.ToUInt16(fields, 0x170));
        byte[] slots = guest.Read(table, 12);
        var slot = new FarPointer16(BitConverter.ToUInt16(slots, 6), BitConverter.ToUInt16(slots, 4));
        Assert.AreEqual(dll.Plan.ResolveCode(dll.Plan.Image.Entries.Single(e => e.Ordinal == 36).Address!.Value), slot);

        // Replay the caller's BP+22h object argument. The original CALL FAR
        // through slot +4 selects #36. Neither call target is patched by the test.
        guest.Set(X86.UC_X86_REG_BP, 0xC00);
        guest.Set(X86.UC_X86_REG_SP, 0xBE0);
        guest.Write(new(layout.Stack, 0xC22), [.. BitConverter.GetBytes(obj.Offset), .. BitConverter.GetBytes(obj.Selector)]);
        var returned = guest.RunUntil("AQUA dispatch", Site(0x746), Site(0x75A));
        Assert.AreEqual((ushort)1, returned.Ax);
        Assert.AreEqual((ushort)0xBE0, returned.Sp);
        Assert.AreEqual(owner, returned.Ds);
        CollectionAssert.AreEqual(new ushort?[] { 60, 61, 60 }, calls.Select(c => c.Binding.Import.Ordinal).ToArray());
        Assert.IsTrue(calls.All(c => c.Before.Ds == dll.Instance && c.Arguments[0] == owner));
        ushort handle = BitConverter.ToUInt16(guest.Read(obj, 6), 2);
        Assert.AreNotEqual((ushort)0, handle);
        var address = services.LockResource(handle);
        var payload = services.State.ModuleResources!.Catalog.Find(new(null, "RESINFO"), new(null, "resinfotable"))!;
        Assert.AreEqual(4752, payload.Length);
        CollectionAssert.AreEqual(payload, guest.Read(address, payload.Length));
        Assert.AreEqual((ushort)0, services.State.Blocks.Unlock(handle));
        Assert.AreEqual((ushort)0, services.FreeResource(handle));
    }

    private sealed class MathClientProfile(byte[] root) : ModuleProfile<byte[]>
    {
        public override string Name => "WIN87EM test client";
        public override string Sha256 { get; } = LibraryFixture.Hash(root);
        public override int ExpectedInitializationInterrupts => 4; // Read 02h, write 02h/75h/3Eh
        public override (byte[], byte[]) CreateRecords(PlaybackOptions options) =>
            (AfterDarkHostContract.CreateSystemRecord(), new byte[0x22]);
        public override byte[] Observe(byte[] bytes) => bytes;
        public override ushort Instance(byte[] state) => BitConverter.ToUInt16(state, 0);
        public override ushort Compatibility(byte[] state) => BitConverter.ToUInt16(state, 4);
        public override void ValidateInitialized(byte[] state, PlaybackOptions options, ushort hostDataSelector, uint? lastReturnedTick) =>
            Assert.AreNotEqual((ushort)0, BitConverter.ToUInt16(state, 2));
    }

    [TestMethod]
    public void OriginalWin87EmRestoresSavedVectorsDuringOrderlyShutdown()
    {
        var root = LibraryFixture.Build(dependency: "WIN87EM");
        using var session = new AfterDarkSession<byte[]>(root, new MathClientProfile(root), libraries: [Win87Em()]);
        session.Initialize();
        session.Blank();
        session.Shutdown();
        var result = session.GetResult();
        Assert.IsTrue(session.GetPlaybackResult().HasShutdownEvidence);
        Assert.AreEqual("WIN87EM startup", result.Phases.First().Name);
        Assert.AreEqual("WIN87EM WEP", result.Phases.Last().Name);
        var interrupts = result.Interrupts;
        Assert.AreEqual(11 + 10 + 4 + 1 + 11, interrupts.Count);
        Assert.AreEqual((ushort)0x253E, interrupts[24].BeforeInstruction.Ax);
        Assert.AreEqual((ushort)0xE0, interrupts[24].BeforeInstruction.Dx);
        Assert.AreEqual((ushort)0x2502, interrupts[25].BeforeInstruction.Ax);
        for (int i = 0; i < 11; i++)
        {
            var saved = interrupts[i].AfterHandler;
            var restored = interrupts[26 + i].BeforeInstruction;
            Assert.AreEqual(0x3534 + i, (int)saved.Ax);
            Assert.AreEqual(0x2534 + i, (int)restored.Ax);
            Assert.AreEqual((saved.Es, saved.Bx), (restored.Ds, restored.Dx));
        }
    }

    [TestMethod]
    public void MissingWin87EmReturnsFileNotFoundThenStopsAtTheStaticImport()
    {
        var (root, helper) = Inputs();
        var calls = new List<Win16CallTrace>();
        using var session = new AfterDarkSession<BitmapModuleState>(root, new AquaticRealmProfile(), libraries: [helper],
            diagnostics: new() { ImportCompleted = calls.Add });
        var fault = Assert.Throws<NotSupportedException>(() => session.Initialize());
        var load = calls.Single(c => c.Binding.Implementation == Win16Imports.Handler.LoadLibrary);
        Assert.AreEqual(2u, load.Returned);
        StringAssert.Contains(fault.Message, "AD_RSRC startup: WIN87EM!__FPMATH (#1)");
        Assert.AreEqual(AfterDarkSession<BitmapModuleState>.SessionState.Faulted, session.State);
    }

    [TestMethod]
    public void AquaticRealmHelperFindsWrappedBitmapsAndAdvancesToDecodableDibs()
    {
        // Isolated loader experiment. Supply the IDs directly, before the caller's
        // RESINFO lookup works end to end. Stop before the helper transforms pixels.
        using var guest = new SegmentedGuest();
        var (linked, api, calls) = MapHelperProbe(guest);
        var helper = linked.Dependencies.Single();
        var module = api.State.ModuleResources!;
        var images = linked.Root.Image.Resources.Where(r => r.Type.Number == 0x7006).ToArray();
        Assert.AreEqual(193, images.Length);
        var start = helper.Plan.ResolveCode(new(2, 0x1E58));
        var stop = helper.Plan.ResolveCode(new(2, 0x1ED8));
        int oneBit = 0, fourBit = 0;
        foreach (var image in images)
        {
            ushort id = image.Id.Number!.Value;
            // After a far return address, the helper expects HINSTANCE and MAKEINTRESOURCE(id).
            const ushort sp = 0xE00;
            guest.Set(X86.UC_X86_REG_SP, sp);
            guest.Set(X86.UC_X86_REG_BP, 0);
            guest.Write(new(linked.Layout.Stack, sp + 4), [.. BitConverter.GetBytes(module.Instance),
                .. BitConverter.GetBytes(id), 0, 0]);
            calls.Clear();
            var state = guest.RunUntil("AD_RSRC DIB lookup", start, stop);
            CollectionAssert.AreEqual(new ushort?[] { 60, 61, 62 }, calls.Select(c => c.Binding.Import.Ordinal).ToArray());
            CollectionAssert.AreEqual(new ushort[] { module.Instance, 0, id, helper.Instance, 0x76 },
                calls[0].Arguments.ToArray());
            ushort handle = calls[1].After.Ax;
            var file = new FarPointer16(calls[2].After.Dx, calls[2].After.Ax);
            var dib = new FarPointer16(state.Ax, state.Dx); // S2:1ECF advances the offset in DX.
            Assert.AreEqual(new FarPointer16(file.Selector, 14), dib);
            byte[] header = guest.Read(file, 14);
            Assert.IsTrue(header.AsSpan().StartsWith("BM"u8));
            int size = BitConverter.ToInt32(header, 2);
            Assert.IsTrue(size > 14 && size <= image.Length);
            var decoded = DibBitmapDecoder.Decode(guest.Read(dib, size - 14));
            Assert.AreEqual(decoded.Width * decoded.Height * 3, decoded.Rgb.Length);
            if (decoded.SourceBitsPerPixel == 1) oneBit++;
            if (decoded.SourceBitsPerPixel == 4) fourBit++;
            Assert.AreEqual((ushort)0, api.GlobalUnlock(handle));
            Assert.AreEqual((ushort)0, api.FreeResource(handle));
        }
        Assert.AreEqual(115, oneBit);
        Assert.AreEqual(78, fourBit);
        Assert.AreEqual(0, api.State.Blocks.OutstandingLocks);
        Assert.AreEqual(0, api.LoadedResourceCount);
    }

    [TestMethod]
    [DataRow(";sea floor", 700, 1900, 192, 4)]
    [DataRow(";256 fish set 1", 100, 1000, 64, 4)]
    [DataRow(";256 fish set 2", 200, 1100, 64, 4)]
    [DataRow(";256 mask set 1", 300, 700, 64, 1)]
    public void AquaticRealmCatalogMapsImageKeysAtGuestColorDepth(string name, int key, int id, int width, int depth)
    {
        // Independent artifact check for the resource ID requested by the linked guest.
        var (file, _) = Inputs();
        var catalog = new NeResourceCatalog(file, NeReader.Read(file));
        byte[] table = catalog.Find(new(null, "RESINFO"), new(null, "resinfotable"))!;
        var rows = System.Text.Encoding.ASCII.GetString(table).Split('\0');
        int section = Array.IndexOf(rows, name);
        Assert.IsTrue(section >= 0);
        Assert.IsTrue(rows.Skip(section + 1).TakeWhile(row => !row.StartsWith(';'))
            .Any(row => row.StartsWith($"{key} {id} ") && row.EndsWith("*8-32")));
        byte[] bitmap = catalog.Find(new(0x7006, null), new((ushort)id, null))!;
        Assert.IsTrue(bitmap.AsSpan().StartsWith("BM"u8));
        Assert.AreEqual(width, BitConverter.ToInt32(bitmap, 18));
        Assert.AreEqual(64, BitConverter.ToInt32(bitmap, 22));
        Assert.AreEqual((ushort)depth, BitConverter.ToUInt16(bitmap, 28));
    }

    [TestMethod]
    [DataRow(320, 240)]
    [DataRow(640, 480)]
    [DataRow(800, 600)]
    public void AquaticRealmDrawsTheSpawningMessageAndTransfersTheFirstMask(int width, int height)
    {
        var (root, helper) = Inputs();
        var math = Win87Em();
        var linked = new GuestLinker(root, [helper, math], enableDrawing: true, trapUnknown: true, retainX87: true);
        CollectionAssert.AreEqual(new[] { "WIN87EM", "AD_RSRC" }, linked.Dependencies.Select(d => d.Source.Name).ToArray());
        var fp = linked.Dependencies[0];
        var resources = linked.Dependencies[1];
        var entry = fp.Plan.ResolveCode(math.Image.FindExport("__FPMATH")!.Address!.Value);
        foreach (var caller in new[] { linked.Root, resources.Plan })
        {
            var sites = caller.Patches.Where(p => p.Relocation?.Import?.Module == "WIN87EM").ToArray();
            Assert.IsTrue(sites.Length > 0 && sites.All(p => p.Target == entry));
        }
        Assert.IsFalse(linked.Bindings.Any(b => b.Import.Module == "WIN87EM"));
        var diagnostics = new StringWriter();
        var calls = new List<Win16CallTrace>();
        // Limit the expensive per-instruction trace to the first mask. The next test
        // runs the entire loading loop with only import tracing enabled.
        int transferred = 0;
        void StopAfterFirstMask(Win16CallTrace call)
        {
            calls.Add(call);
            if (call.Binding.Implementation == Win16Imports.Handler.StretchDIBits) transferred++;
            if (transferred == 4 && call.After.Pc == resources.Plan.ResolveCode(new(2, 0x0ED3)))
                throw new SpriteTransferred();
        }
        using var session = new AfterDarkSession<BitmapModuleState>(root, new AquaticRealmProfile(),
            new((short)width, (short)height), output: diagnostics, trace: true, instructionLimit: 500_000,
            libraries: [helper, math], diagnostics: new() { ImportCompleted = StopAfterFirstMask });
        Assert.Throws<SpriteTransferred>(() => session.Initialize());
        var lines = diagnostics.ToString().Split(Environment.NewLine);
        Console.WriteLine($"INITIALIZE instruction trace lines: {lines.Count(line => line.StartsWith("  INITIALIZE "))}");
        foreach (var line in lines.Where(line => line.Contains(" returned to ") || line.Contains(": KERNEL!") || line.Contains(": GDI!") || line.Contains(": USER!")))
            Console.WriteLine(line);
        Assert.AreEqual(AfterDarkSession<BitmapModuleState>.SessionState.Faulted, session.State);
        foreach (string phase in new[] { "WIN87EM startup", "AD_RSRC startup", "DLL startup" })
            Assert.AreEqual(1, lines.Count(line => line.Contains(phase + " returned") && line.Contains("AX=0001")));
        Assert.IsTrue(lines.Any(line => line.Contains("PREINITIALIZE returned")));
        VerifyHelperStartup(lines, calls.Where(c => c.Phase == "AD_RSRC startup").ToList(), fp, resources, entry);
        VerifyAquaticStartup(linked.Root, calls);
        VerifyAquaticAllocation(linked.Root, resources.Plan, calls, lines);
        VerifyAquaticDisplay(linked.Root, resources.Plan, calls, lines, width, height);
        VerifyPalettePreference(resources, calls, lines);
        var init = calls.Where(c => c.Phase == "INITIALIZE").ToList();
        int firstMemoryDc = init.FindIndex(c => c.Binding.Implementation == Win16Imports.Handler.CreateCompatibleDC);
        Assert.IsTrue(firstMemoryDc > 0);
        VerifyScreenDcAndResources(linked.Root, resources, init.GetRange(0, firstMemoryDc));
        VerifyPaletteSelection(linked.Root, resources, init.Skip(firstMemoryDc).ToArray(), lines);
        // The helper repeats the same lookup and transfer sites for each subsequent image.
        int start = init.FindIndex(c => c.Binding.Implementation == Win16Imports.Handler.SetTextAlign);
        Assert.IsTrue(start > 0);
        var floor = init.GetRange(0, start);
        var floorLines = lines.TakeWhile(line => !line.Contains("INITIALIZE: GDI!SetTextAlign")).ToArray();
        VerifySeaFloorLookup(linked.Root, resources, floor, floorLines);
        var catalog = new NeResourceCatalog(root, linked.Root.Image);
        byte[] frame = session.CopyFaultedDevicePixels(AfterDarkHostContract.ReservedHdc);
        VerifySeaFloorTransfer(session, catalog, resources, floor, width, height, frame);
        VerifyStatusLine(session, linked.Root, init.Skip(start).ToArray(), width, frame);
        VerifyFirstMask(session, resources, init);
        Capture($"spawning-{width}x{height}", width, height, frame);
    }

    private static void VerifyStatusLine(AfterDarkSession<BitmapModuleState> session, NeLoadPlan root,
        Win16CallTrace[] status, int width, byte[] frame)
    {
        const ushort display = AfterDarkHostContract.ReservedHdc;
        var align = status[0];
        CollectionAssert.AreEqual(new ushort[] { display, 0 }, align.Arguments.ToArray());
        Assert.AreEqual(0u, align.Returned);
        Assert.AreEqual(root.ResolveCode(new(2, 0x0BEC)), align.After.Pc);

        var extent = status[1];
        ushort ds = align.After.Ds;
        byte[] message = session.ReadFaultedMemory(new(ds, 0x428), 57);
        Assert.AreEqual(56, Array.IndexOf(message, (byte)0));
        Assert.AreEqual(Win16Imports.Handler.GetTextExtent, extent.Binding.Implementation);
        CollectionAssert.AreEqual(new ushort[] { display, ds, 0x428, 56 }, extent.Arguments.ToArray());
        Assert.AreEqual((ushort)392, extent.After.Ax);
        Assert.AreEqual((ushort)14, extent.After.Dx);
        Assert.AreEqual(root.ResolveCode(new(2, 0x0C04)), extent.After.Pc);

        // The bitmap saves the old screen contents. TextOut targets the display directly.
        var backup = status[2];
        Assert.AreEqual(Win16Imports.Handler.CreateCompatibleBitmap, backup.Binding.Implementation);
        CollectionAssert.AreEqual(new[] { display, extent.After.Ax, extent.After.Dx }, backup.Arguments.ToArray());
        Assert.AreNotEqual((ushort)0, backup.After.Ax);
        ushort dc = status[3].Arguments[0];
        Assert.AreEqual(Win16Imports.Handler.SelectObject, status[3].Binding.Implementation);
        Assert.AreEqual(backup.After.Ax, status[3].Arguments[1]);
        Assert.AreEqual(Win16Imports.Handler.BitBlt, status[4].Binding.Implementation);
        CollectionAssert.AreEqual(new ushort[] { dc, 0, 0, 392, 14, display, 0, 0, 0x00CC, 0x0020 },
            status[4].Arguments.ToArray());
        Assert.AreEqual(1u, status[4].Returned);
        var text = status[8];
        Assert.AreEqual(Win16Imports.Handler.TextOut, text.Binding.Implementation);
        CollectionAssert.AreEqual(new ushort[] { display, 0, 0, ds, 0x428, 56 }, text.Arguments.ToArray());
        Assert.AreEqual(1u, text.Returned);
        Assert.AreEqual(root.ResolveCode(new(2, 0x0CBA)), text.After.Pc);
        Assert.AreEqual(Win16Imports.Handler.SelectObject, status[9].Binding.Implementation);
        CollectionAssert.AreEqual(new[] { dc, status[3].After.Ax }, status[9].Arguments.ToArray());
        Assert.AreEqual(backup.After.Ax, status[9].After.Ax);

        // Check the visible cells, including the comma. At 320 only part of the last visible cell fits.
        bool[] ink = new bool[56];
        for (int y = 0; y < 14; y++)
        for (int x = 0; x < width; x++)
        {
            int pixel = (y * width + x) * 3;
            if (frame[pixel] == 0 && frame[pixel + 1] == 0 && frame[pixel + 2] == 0) continue;
            Assert.IsTrue(x < 392 && frame[pixel] == 0 && frame[pixel + 1] == 255 && frame[pixel + 2] == 255);
            ink[x / 7] = true;
        }
        for (int i = 0; i < Math.Min(width / 7, ink.Length); i++)
            Assert.AreEqual(message[i] != ' ', ink[i], $"Cell {i}");
    }

    private static void VerifyFirstMask(AfterDarkSession<BitmapModuleState> session, LinkedLibrary helper,
        List<Win16CallTrace> calls)
    {
        FarPointer16 Site(ushort ip) => helper.Plan.ResolveCode(new(2, ip));
        var images = calls.Where(c => c.After.Pc == Site(0x1E98)).ToArray();
        CollectionAssert.AreEqual(new ushort[] { 1900, 1000, 1100, 700 }, images.Select(c => c.Arguments[2]).ToArray());
        var transfers = calls.Where(c => c.Binding.Implementation == Win16Imports.Handler.StretchDIBits).ToArray();
        Assert.AreEqual(4, transfers.Length);
        for (int i = 1; i <= 2; i++)
        {
            var transfer = transfers[i];
            Assert.IsTrue(calls.IndexOf(images[i]) < calls.IndexOf(transfer) && calls.IndexOf(transfer) < calls.IndexOf(images[i + 1]));
            CollectionAssert.AreEqual(new ushort[] { 0, 0, 64, 64, 0, 0, 64, 64 }, transfer.Arguments.Skip(1).Take(8).ToArray());
            Assert.AreEqual((ushort)64, transfer.After.Ax);
        }

        // The temporary DC determines the format. It is gone before another DC writes the mask.
        int index = calls.FindIndex(c => c.After.Pc == Site(0x1844));
        Assert.IsTrue(index > calls.IndexOf(images[^1]));
        var dc = calls[index];
        Assert.AreEqual(Win16Imports.Handler.CreateCompatibleDC, dc.Binding.Implementation);
        var mask = calls[index + 1];
        Assert.AreEqual(Win16Imports.Handler.CreateCompatibleBitmap, mask.Binding.Implementation);
        Assert.AreEqual(Site(0x1856), mask.After.Pc);
        CollectionAssert.AreEqual(new ushort[] { dc.After.Ax, 64, 64 }, mask.Arguments.ToArray());
        Assert.AreNotEqual((ushort)0, mask.After.Ax);
        Assert.AreEqual(Win16Imports.Handler.ReleaseDC, calls[index + 2].Binding.Implementation);
        Assert.AreEqual(Win16Imports.Handler.DeleteDC, calls[index + 3].Binding.Implementation);
        Assert.AreEqual(dc.After.Ax, calls[index + 3].Arguments.Single());
        Assert.AreEqual(1u, calls[index + 3].Returned);
        Assert.AreEqual(Win16Imports.Handler.SelectObject, calls[index + 4].Binding.Implementation);
        CollectionAssert.AreEqual(new[] { transfers[^1].Arguments[0], mask.After.Ax }, calls[index + 4].Arguments.ToArray());
        Assert.AreEqual((ushort)64, transfers[^1].After.Ax);
        Assert.AreEqual(mask.After.Ax, calls[^1].After.Ax);
        Assert.AreEqual(64 * 64 * 3, session.CopyBitmapPixels(mask.After.Ax).Length);
    }

    [TestMethod]
    [DataRow(320, 240)]
    [DataRow(640, 480)]
    [DataRow(800, 600)]
    public void AquaticRealmLoadsAllSpritePairsMirrorsThemAndAnimatesFish(int width, int height)
    {
        var (root, helper) = Inputs();
        var math = Win87Em();
        var linked = new GuestLinker(root, [helper, math], enableDrawing: true, trapUnknown: true, retainX87: true);
        var catalog = new NeResourceCatalog(root, linked.Root.Image);
        var calls = new List<Win16CallTrace>();
        using var session = (AfterDarkSession<BitmapModuleState>)SupportedModules.Open(root,
            new((short)width, (short)height), libraries: [helper, math],
            diagnostics: new() { ImportCompleted = call =>
            {
                if (call.Phase != "DRAWFRAME" || IsHeapCall(call)) calls.Add(call);
            } });
        Assert.AreEqual((ushort)0, session.Initialize().StoredAx);
        var initialized = session.GetResult();
        var startup = initialized.Interrupts.TakeLast(7).ToArray();
        Assert.IsTrue(startup.All(i => i.Number == 0x21));
        CollectionAssert.AreEqual(new int[] { 0x30, 0x35, 0x25, 0x25, 0x25, 0x2A, 0x2C },
            startup.Select(i => i.BeforeInstruction.Ax >> 8).ToArray());
        CollectionAssert.AreEqual(new ushort[] { 0x3502, 0x2502, 0x2575, 0x253E },
            startup.Skip(1).Take(4).Select(i => i.BeforeInstruction.Ax).ToArray());
        Console.WriteLine($"{width}x{height} initialized after {calls.Count} imports and {initialized.Instructions} instructions.");

        var helperPlan = linked.Dependencies.Single(d => d.Source.Name == "AD_RSRC").Plan;
        VerifyOriginalAndReflectedBitmaps(session, catalog, calls, linked.Root, helperPlan, capture: width == 640);

        // Keep only heap lifetime evidence during playback. The 640x480 deterministic run
        // has an unobstructed, right-facing striped fish at each of these three positions.
        calls.RemoveAll(c => !IsHeapCall(c));
        session.Blank();
        var first = session.CopyPixels();
        int frames = width == 640 ? 600 : 120;
        for (int frame = 1; frame <= frames; frame++)
        {
            session.DrawFrame();
            if (width == 640 && frame is 300 or 400 or 600)
            {
                var pixels = session.CopyPixels();
                Capture($"fish-{frame}", width, height, pixels);
                var (fishId, x, y) = frame switch
                {
                    300 => (1117, 147, 198),
                    400 => (1017, 199, 163),
                    _ => (1117, 349, 98)
                };
                var fish = Reflect(DecodeResource(catalog, fishId));
                for (int row = 0; row < 64; row++)
                    Assert.IsTrue(pixels.AsSpan(((y + row) * width + x) * 3, 64 * 3)
                        .SequenceEqual(fish.AsSpan(row * 64 * 3, 64 * 3)), $"Fish {fishId}, frame {frame}, row {row}");
            }
        }
        var last = session.CopyPixels();
        Assert.IsFalse(first.AsSpan().SequenceEqual(last));
        Capture($"fish-{width}x{height}-{frames}", width, height, last);
        Console.WriteLine($"Completed {frames} frames with {session.GetResult().GlobalHeap}.");
        VerifyModuleCleanup(session, calls);
    }

    private static void VerifyOriginalAndReflectedBitmaps(AfterDarkSession<BitmapModuleState> session,
        NeResourceCatalog catalog, List<Win16CallTrace> calls, NeLoadPlan rootPlan, NeLoadPlan helperPlan, bool capture)
    {
        // Associate each transfer with the last numeric resource and the bitmap selected at that call.
        var selected = new Dictionary<ushort, ushort>();
        var handles = new Dictionary<int, ushort>();
        int id = 0;
        foreach (var call in calls)
        {
            switch (call.Binding.Implementation)
            {
                case Win16Imports.Handler.FindResource when call.Arguments[1] == 0:
                    id = call.Arguments[2];
                    break;
                case Win16Imports.Handler.SelectObject:
                    selected[call.Arguments[0]] = call.Arguments[1];
                    break;
                case Win16Imports.Handler.StretchDIBits:
                    Assert.AreEqual(call.Arguments[4], call.After.Ax);
                    handles.Add(id, selected[call.Arguments[0]]);
                    break;
            }
        }
        var expected = new List<int> { 1900 };
        for (int i = 0; i < 18; i++) expected.AddRange([1000 + i, 1100 + i, 700 + i, 800 + i]);
        CollectionAssert.AreEqual(expected, handles.Keys.ToList());
        Assert.AreEqual(73, handles.Values.Distinct().Count());
        var transfers = calls.Where(c => c.Binding.Implementation is Win16Imports.Handler.GetBitmapBits
            or Win16Imports.Handler.SetBitmapBits).ToArray();
        Assert.AreEqual(144, transfers.Length);
        VerifyFirstBitmapRead(helperPlan, calls, transfers[0], handles[1000]);
        var destinations = new Dictionary<int, ushort>();
        var byteCounts = new Dictionary<int, uint>();
        var byHandle = handles.ToDictionary(pair => pair.Value, pair => pair.Key);
        for (int i = 0; i < transfers.Length; i += 2)
        {
            var read = transfers[i];
            var write = transfers[i + 1];
            Assert.AreEqual(Win16Imports.Handler.GetBitmapBits, read.Binding.Implementation);
            Assert.AreEqual(Win16Imports.Handler.SetBitmapBits, write.Binding.Implementation);
            Assert.AreEqual(helperPlan.ResolveCode(new(2, 0x453C)), read.After.Pc);
            Assert.AreEqual(helperPlan.ResolveCode(new(2, 0x45DA)), write.After.Pc);
            int resource = byHandle[read.Arguments[0]];
            destinations.Add(resource, write.Arguments[0]);
            byteCounts.Add(resource, read.Returned);
            Assert.AreEqual(read.Returned, write.Returned);
            Assert.AreEqual(0, (int)write.Arguments[1]);
            Assert.AreEqual((uint)write.Arguments[2], write.Returned);
            Assert.AreEqual(0, (int)read.Arguments[1]);
            Assert.AreEqual((uint)read.Arguments[2], read.Returned);
        }
        Assert.AreEqual(145, handles.Values.Concat(destinations.Values).Distinct().Count());
        VerifyWorkingBitmaps(rootPlan, calls, handles, destinations);
        foreach (var (resource, bitmap) in handles)
        {
            var image = DecodeResource(catalog, resource);
            Assert.AreEqual((ushort)(resource < 1000 ? 1 : 4), image.SourceBitsPerPixel);
            byte[] pixels = session.CopyBitmapPixels(bitmap);
            CollectionAssert.AreEqual(image.Rgb, pixels, $"Resource {resource}");
            if (capture) Capture($"offscreen-{resource}", image.Width, image.Height, pixels);
            if (resource == 1900) continue; // The sea floor is tiled, never mirrored.
            int bytes = (resource < 1000 ? image.Width / 8 : image.Width * 3) * image.Height;
            Assert.AreEqual((uint)bytes, byteCounts[resource]);
            CollectionAssert.AreEqual(Reflect(image), session.CopyBitmapPixels(destinations[resource]), $"Mirror of {resource}");
        }
        Console.WriteLine($"Verified {handles.Count} original bitmaps and {destinations.Count} reflected bitmaps.");
    }

    private static DecodedBitmap DecodeResource(NeResourceCatalog catalog, int id) =>
        DibBitmapDecoder.Decode(catalog.Find(new(0x7006, null), new((ushort)id, null))!.AsSpan(14));

    // Test oracle only. Production delegates horizontal reflection to the original AD_RSRC #141.
    private static byte[] Reflect(DecodedBitmap image)
    {
        byte[] result = new byte[image.Rgb.Length];
        for (int y = 0; y < image.Height; y++)
            for (int x = 0; x < image.Width; x++)
                image.Rgb.AsSpan((y * image.Width + x) * 3, 3)
                    .CopyTo(result.AsSpan((y * image.Width + image.Width - 1 - x) * 3, 3));
        return result;
    }

    private static bool IsHeapCall(Win16CallTrace call) =>
        call.Binding.Implementation is Win16Imports.Handler.GlobalAlloc or Win16Imports.Handler.GlobalFree;

    private static void VerifyModuleCleanup(AfterDarkSession<BitmapModuleState> session, List<Win16CallTrace> calls)
    {
        session.Shutdown();
        var closed = session.GetPlaybackResult();
        Assert.IsTrue(closed.HasShutdownEvidence);
        Assert.AreEqual(0, closed.OutstandingLocks);
        Assert.AreEqual(0, closed.GlobalHeap.LiveBlocks);
        Assert.AreEqual(0, closed.GlobalHeap.LiveBytes);
        Assert.AreEqual(0, closed.GlobalHeap.Wires);
        Assert.AreEqual(closed.GlobalHeap.Allocations, closed.GlobalHeap.Frees);
        Assert.AreEqual(4L, closed.GlobalHeap.ModuleReleases);
        Assert.AreEqual(184L, closed.GlobalHeap.ModuleBytesReleased);
        // Reconstruct only guest calls. WEP leaves four shared blocks for the loader.
        var live = new Dictionary<ushort, Win16CallTrace>();
        foreach (var call in calls.Where(IsHeapCall))
        {
            if (call.Binding.Implementation == Win16Imports.Handler.GlobalAlloc && call.After.Ax != 0)
                live.Add(call.After.Ax, call);
            else if (call.Binding.Implementation == Win16Imports.Handler.GlobalFree && call.After.Ax == 0)
                Assert.IsTrue(live.Remove(call.Arguments[0]));
        }
        var remaining = live.Values.OrderBy(c => calls.IndexOf(c)).ToArray();
        CollectionAssert.AreEqual(new[] { "AD_RSRC startup", "DLL startup", "DLL startup", "DLL startup" },
            remaining.Select(c => c.Phase).ToArray());
        CollectionAssert.AreEqual(new ushort[] { 0x2042, 0x2002, 0x2042, 0x2002 }, remaining.Select(c => c.Arguments[0]).ToArray());
        CollectionAssert.AreEqual(new ushort[] { 81, 2, 20, 81 }, remaining.Select(c => c.Arguments[2]).ToArray());
        Console.WriteLine($"Orderly shutdown with {closed.GlobalHeap}.");
    }

    private static void VerifyWorkingBitmaps(NeLoadPlan root, List<Win16CallTrace> calls,
        Dictionary<int, ushort> handles, Dictionary<int, ushort> destinations)
    {
        // Each of the 18 pairs of poses gets two display-compatible images and two explicit masks.
        var masks = calls.Where(c => c.Binding.Implementation == Win16Imports.Handler.CreateBitmap).ToArray();
        Assert.AreEqual(36, masks.Length);
        for (int i = 0; i < masks.Length; i++)
        {
            int pose = i % 2;
            int sprite = i / 2 + pose * 100;
            var mask = masks[i];
            int index = calls.IndexOf(mask);
            var color = calls[index - 2];
            var descriptor = calls[index - 1];
            Assert.AreEqual(Win16Imports.Handler.GetObject, calls[index - 3].Binding.Implementation);
            Assert.AreEqual(handles[1000 + sprite], calls[index - 3].Arguments[0]);
            Assert.AreEqual(Win16Imports.Handler.CreateCompatibleBitmap, color.Binding.Implementation);
            Assert.AreEqual(AfterDarkHostContract.ReservedHdc, color.Arguments[0]);
            Assert.AreEqual(Win16Imports.Handler.GetObject, descriptor.Binding.Implementation);
            Assert.AreEqual(handles[700 + sprite], descriptor.Arguments[0]);
            Assert.AreEqual((ushort)14, descriptor.After.Ax);
            Assert.AreEqual(root.ResolveCode(new(2, pose == 0 ? (ushort)0x04AA : (ushort)0x0510)), mask.After.Pc);
            CollectionAssert.AreEqual(new ushort[] { color.Arguments[1], color.Arguments[2], 1, 1, 0, 0 }, mask.Arguments.ToArray());
            Assert.AreEqual(mask.Before.Sp + 16, (int)mask.After.Sp);
            Assert.AreEqual(destinations[1000 + sprite], color.After.Ax);
            Assert.AreEqual(destinations[700 + sprite], mask.After.Ax);
        }
    }

    private static void VerifyFirstBitmapRead(NeLoadPlan helper, List<Win16CallTrace> calls, Win16CallTrace read, ushort source)
    {
        // A 64x64 24-bit bitmap has 192 bytes per row. The helper locks two equally sized buffers.
        const ushort byteCount = 64 * 64 * 3;
        int index = calls.IndexOf(read);
        for (int i = 0; i < 2; i++)
        {
            var allocation = calls[index - 4 + i];
            var locked = calls[index - 2 + i];
            Assert.AreEqual(Win16Imports.Handler.GlobalAlloc, allocation.Binding.Implementation);
            CollectionAssert.AreEqual(new ushort[] { 2, 0, byteCount }, allocation.Arguments.ToArray());
            Assert.AreEqual(Win16Imports.Handler.GlobalLock, locked.Binding.Implementation);
            Assert.AreEqual(allocation.After.Ax, locked.Arguments.Single());
            Assert.AreNotEqual((ushort)0, locked.After.Dx);
        }
        Assert.AreNotEqual(calls[index - 2].After.Dx, calls[index - 1].After.Dx);
        Assert.AreEqual(helper.ResolveCode(new(2, 0x453C)), read.After.Pc);
        CollectionAssert.AreEqual(new ushort[] { source, 0, byteCount, calls[index - 1].After.Dx, calls[index - 1].After.Ax },
            read.Arguments.ToArray());
    }

    // RESINFO labels both sets "fish". The first pair of images actually shows a plant.
    // Stop after the transfer, before the helper deselects the sprite from the memory DC.
    private sealed class SpriteTransferred : Exception { }

    [TestMethod]
    [DataRow(1000, 700)]
    [DataRow(1100, 800)]
    public void AquaticRealmLeavesTheDecodedSpriteInItsMemoryDc(int id, int maskId)
    {
        var (root, helper) = Inputs();
        var catalog = new NeResourceCatalog(root, NeReader.Read(root));
        byte[] file = catalog.Find(new(0x7006, null), new((ushort)id, null))!;
        var expected = DibBitmapDecoder.Decode(file.AsSpan(14));
        ushort dc = 0;
        bool requested = false;
        void StopAtTransfer(Win16CallTrace call)
        {
            if (call.Binding.Implementation == Win16Imports.Handler.FindResource)
                requested = call.Arguments[1] == 0 && call.Arguments[2] == id;
            if (!requested || call.Binding.Implementation != Win16Imports.Handler.StretchDIBits) return;
            dc = call.Arguments[0];
            throw new SpriteTransferred();
        }
        using var session = new AfterDarkSession<BitmapModuleState>(root, new AquaticRealmProfile(), new(640, 480),
            libraries: [helper, Win87Em()], diagnostics: new() { ImportCompleted = StopAtTransfer });
        Assert.Throws<SpriteTransferred>(() => session.Initialize());
        byte[] pixels = session.CopyFaultedDevicePixels(dc);
        CollectionAssert.AreEqual(expected.Rgb, pixels);
        Capture($"sprite-{id}", expected.Width, expected.Height, pixels);

        // This short probe stops before the mask transfer. Compare the sprite to the source mask.
        // Black is ambiguous in the color bitmap. The separate mask keeps 32 black pixels per plant.
        byte[] maskFile = catalog.Find(new(0x7006, null), new((ushort)maskId, null))!;
        var mask = DibBitmapDecoder.Decode(maskFile.AsSpan(14));
        Assert.AreEqual((ushort)1, mask.SourceBitsPerPixel);
        Assert.AreEqual(pixels.Length, mask.Rgb.Length);
        int opaqueBlack = 0;
        for (int i = 0; i < pixels.Length; i += 3)
        {
            bool black = pixels[i] == 0 && pixels[i + 1] == 0 && pixels[i + 2] == 0;
            if (mask.Rgb[i] == 255) Assert.IsTrue(black, $"Unexpected color outside mask at pixel {i / 3}");
            else if (black) opaqueBlack++;
        }
        Assert.AreEqual(32, opaqueBlack);
        Capture($"resource-mask-{maskId}", mask.Width, mask.Height, mask.Rgb);
    }

    private static void VerifyHelperStartup(string[] lines, List<Win16CallTrace> calls, LinkedLibrary fp,
        LinkedLibrary resources, FarPointer16 entry)
    {
        var helper = resources.Source;
        var startup = lines.Where(line => line.Contains("AD_RSRC startup:")).ToArray();
        Assert.AreEqual(27, startup.Length);
        StringAssert.Contains(startup[0], "KERNEL!LocalInit");
        StringAssert.Contains(startup[1], "INT 1Ah AH=00 -> AX=0000");
        StringAssert.Contains(startup[1], "CX=000C DX=9568"); // Session civil time 12:34:56
        StringAssert.Contains(startup[2], "INT 21h AH=30 -> AX=0004 BX=0000 CX=0000 DX=9568");
        StringAssert.Contains(startup[3], "KERNEL!GetWinFlags (#132)() -> 00000413");
        // In this pinned helper these stores follow the WF_PMODE and WF_80x87 tests.
        string Site(ushort ip) => $"AD_RSRC startup {resources.Plan.ResolveCode(new(1, ip))} ";
        Assert.IsTrue(lines.Any(line => line.Contains(Site(0x169))));
        Assert.IsTrue(lines.Any(line => line.Contains(Site(0x174))));
        // Distinguish the runtime LoadLibrary call from the graphics helper's other site.
        var load = lines.Single(line => line.Contains(Site(0x1262)));
        StringAssert.Contains(load, $"AX=02C0 DS={resources.Instance:X4}");
        var data = helper.Image.Segments.Single(s => s.Number == helper.Image.Header.AutomaticDataSegment);
        Assert.IsTrue(helper.File.AsSpan(data.FileOffset!.Value + 0x2C0).StartsWith("WIN87EM\0"u8));
        StringAssert.Contains(startup[4], $"KERNEL!LoadLibrary (#95)({resources.Instance:X4},02C0) -> {fp.Instance:X8}; RETF 4");
        Assert.AreEqual(2, lines.Count(line => line.Contains($"AD_RSRC startup {entry} ")));
        // The original BX=0 and BX=3 calls both return to the caller's DS.
        StringAssert.Contains(lines.Single(line => line.Contains(Site(0x127A))), $"AX=0000 DS={resources.Instance:X4}");
        StringAssert.Contains(startup[8], $"AH=25 AL=3E vector={resources.Plan.ResolveCode(new(1, 0x1289))}");
        StringAssert.Contains(lines.Single(line => line.Contains(Site(0x1288))), $"DS={resources.Instance:X4}");
        var allocation = calls.First(c => c.Binding.Implementation == Win16Imports.Handler.GlobalAlloc);
        CollectionAssert.AreEqual(new ushort[] { 0x2042, 0, 81 }, allocation.Arguments.ToArray());
        Assert.AreNotEqual((ushort)0, allocation.After.Ax);
        var locked = calls.First(c => c.Binding.Implementation == Win16Imports.Handler.GlobalLock);
        Assert.AreEqual(allocation.After.Ax, locked.Arguments.Single());
        Assert.AreNotEqual(allocation.After.Ax, locked.After.Dx);
        Assert.AreNotEqual((ushort)0, locked.After.Dx);
        Assert.AreEqual((ushort)0, locked.After.Ax);
        StringAssert.Contains(lines.Single(line => line.Contains(Site(0x15AC))), "AX=0050");
        var fileName = calls.Single(c => c.Binding.Implementation == Win16Imports.Handler.GetModuleFileName);
        CollectionAssert.AreEqual(new ushort[] { resources.Instance, locked.After.Dx, locked.After.Ax, 80 },
            fileName.Arguments.ToArray());
        Assert.AreEqual((ushort)22, fileName.After.Ax);
        Assert.AreEqual(resources.Plan.ResolveCode(new(1, 0x15B1)), fileName.After.Pc);
        var later = calls.Skip(calls.IndexOf(fileName) + 1).ToArray();
        CollectionAssert.AreEqual(new ushort?[] { 15, 17, 15, 18, 15, 18, 360, 21, 19, 17, 13, 13, 13, 13, 24 },
            later.Select(c => c.Binding.Import.Ordinal).ToArray());
        CollectionAssert.AreEqual(new ushort[] { 2, 0, 35000 }, later[0].Arguments.ToArray());
        Assert.AreNotEqual((ushort)0, later[0].After.Ax);
        Assert.AreEqual(later[0].After.Ax, later[1].Arguments.Single());
        Assert.AreEqual(0u, later[1].Returned);
        CollectionAssert.AreEqual(new ushort[] { 0x2042, 0, 512 }, later[2].Arguments.ToArray());
        CollectionAssert.AreEqual(new ushort[] { 0x2042, 0, 1028 }, later[4].Arguments.ToArray());
        var palette = later[6];
        Assert.AreEqual(Win16Imports.Handler.CreatePalette, palette.Binding.Implementation);
        CollectionAssert.AreEqual(new[] { later[5].After.Dx, later[5].After.Ax }, palette.Arguments.ToArray());
        Assert.AreNotEqual((ushort)0, palette.After.Ax);
        Assert.AreEqual(resources.Plan.ResolveCode(new(2, 0x3BEB)), palette.After.Pc);
        Assert.AreEqual(later[4].After.Ax, later[9].Arguments.Single());
        Assert.AreEqual(0u, later[9].Returned);
        Assert.IsTrue(later.Skip(10).Take(4).All(c => c.Binding.Implementation == Win16Imports.Handler.Ticks));
        Assert.IsTrue(lines.Any(line => line.Contains(Site(0x63))));
        var unlock = later[^1];
        Assert.AreEqual(Win16Imports.Handler.UnlockSegment, unlock.Binding.Implementation);
        Assert.AreEqual(ushort.MaxValue, unlock.Arguments.Single());
        Assert.AreEqual(resources.Instance, unlock.Before.Ds);
        Assert.AreEqual((ushort)0, unlock.After.Ax); // LocalInit's only lock is gone.
        Assert.AreEqual(resources.Plan.ResolveCode(new(1, 0x0068)), unlock.After.Pc);
    }

    private static void VerifyAquaticStartup(NeLoadPlan root, List<Win16CallTrace> calls)
    {
        ushort owner = root.Segments.Single(s => s.Source.Number == root.Image.Header.AutomaticDataSegment).Placement.Selector;
        var startup = calls.Where(c => c.Phase == "DLL startup").ToArray();
        Assert.AreEqual(Win16Imports.Handler.LocalInit, startup[0].Binding.Implementation);
        CollectionAssert.AreEqual(new ushort[] { owner, 0, 1024 }, startup[0].Arguments.ToArray());
        var locked = startup[1];
        Assert.AreEqual(Win16Imports.Handler.LockSegment, locked.Binding.Implementation);
        Assert.AreEqual(ushort.MaxValue, locked.Arguments.Single());
        Assert.AreEqual(owner, locked.Before.Ds);
        Assert.AreEqual(owner, locked.After.Ax);
        Assert.AreEqual(root.ResolveCode(new(1, 0x0022)), locked.After.Pc);
        var unlock = startup[^1];
        Assert.AreEqual(Win16Imports.Handler.UnlockSegment, unlock.Binding.Implementation);
        Assert.AreEqual(ushort.MaxValue, unlock.Arguments.Single());
        Assert.AreEqual(owner, unlock.Before.Ds);
        Assert.AreEqual((ushort)1, unlock.After.Ax); // One of the two locks remains.
        Assert.AreEqual(root.ResolveCode(new(3, 0x0023)), unlock.After.Pc);
    }

    private static void VerifyAquaticAllocation(NeLoadPlan root, NeLoadPlan helper, List<Win16CallTrace> calls, string[] lines)
    {
        var init = calls.Where(c => c.Phase == "INITIALIZE").ToList();
        // AD_RSRC now makes its own smaller allocations later in INITIALIZE.
        var capacityCheck = root.ResolveCode(new(2, 0x0187));
        var allocation = init.Single(c => c.Binding.Implementation == Win16Imports.Handler.GlobalAlloc &&
            c.After.Pc == capacityCheck);
        // S2:00C4..0172 uses color depth and fixed counts. The request stays
        // at 1,053,624 bytes even when we change the guest's screen dimensions.
        CollectionAssert.AreEqual(new ushort[] { 0x42, 0x10, 0x13B8 }, allocation.Arguments.ToArray());
        Assert.AreNotEqual((ushort)0, allocation.After.Ax);
        var free = init[init.IndexOf(allocation) + 1];
        Assert.AreEqual(Win16Imports.Handler.GlobalFree, free.Binding.Implementation);
        Assert.AreEqual(allocation.After.Ax, free.Arguments.Single());
        Assert.AreEqual(0u, free.Returned);
        Assert.AreEqual(root.ResolveCode(new(2, 0x0198)), free.After.Pc);
        // The original guest skips the GlobalCompact fallback, enters AD_RSRC
        // #34 and returns before requesting the viewport width (HORZRES = 8).
        string Site(FarPointer16 address) => $"INITIALIZE {address} ";
        Assert.IsFalse(lines.Any(line => line.Contains(Site(root.ResolveCode(new(2, 0x01BA))))));
        var constructor = helper.Image.Entries.Single(e => e.Ordinal == 34).Address!.Value;
        int entered = Array.FindIndex(lines, line => line.Contains(Site(helper.ResolveCode(constructor))));
        int returned = Array.FindIndex(lines, line => line.Contains(Site(root.ResolveCode(new(3, 0x00F8)))));
        Assert.IsTrue(entered >= 0 && returned > entered);
    }

    private static void VerifyAquaticDisplay(NeLoadPlan root, NeLoadPlan helper, List<Win16CallTrace> calls,
        string[] lines, int width, int height)
    {
        var queries = calls.Where(c => c.Phase == "INITIALIZE")
            .TakeWhile(c => c.Binding.Implementation != Win16Imports.Handler.GetDC)
            .Where(c => c.Binding.Implementation == Win16Imports.Handler.GetDeviceCaps).ToArray();
        Assert.AreEqual(4, queries.Length);
        void Check(Win16CallTrace call, ushort index, int expected, FarPointer16 resume)
        {
            CollectionAssert.AreEqual(new ushort[] { AfterDarkHostContract.ReservedHdc, index }, call.Arguments.ToArray());
            Assert.AreEqual((ushort)expected, call.After.Ax);
            Assert.AreEqual(resume, call.After.Pc);
        }
        Check(queries[0], 8, width, root.ResolveCode(new(3, 0x0698)));
        Check(queries[1], 10, height, root.ResolveCode(new(3, 0x06AF)));
        Check(queries[2], 12, 24, helper.ResolveCode(new(2, 0x13BE)));
        Check(queries[3], 14, 1, helper.ResolveCode(new(2, 0x13C7)));

        // Only matching dimensions reach MOV AX,1. Then AD_RSRC #56 asks for [Palette] VerticalRetrace.
        int matched = Array.FindIndex(lines, line => line.Contains($"INITIALIZE {root.ResolveCode(new(3, 0x06B9))} "));
        var entry = helper.Image.Entries.Single(e => e.Ordinal == 56).Address!.Value;
        int entered = Array.FindIndex(lines, line => line.Contains($"INITIALIZE {helper.ResolveCode(entry)} "));
        int read = Array.FindIndex(lines, line => line.Contains($"INITIALIZE {helper.ResolveCode(new(2, 0x17D6))} "));
        Assert.IsTrue(matched >= 0 && entered > matched && read > entered);
    }

    private static void VerifyPalettePreference(LinkedLibrary resources, List<Win16CallTrace> calls, string[] lines)
    {
        var read = calls.Single(c => c.Phase == "INITIALIZE" &&
            c.Binding.Implementation == Win16Imports.Handler.GetPrivateProfileString);
        ushort ds = resources.Instance;
        ushort buffer = checked((ushort)(read.Before.Bp - 0x54));
        CollectionAssert.AreEqual(new ushort[] { ds, 0x9D, ds, 0xA5, ds, 0xB5, read.Before.Ss, buffer, 70, ds, 0xB7 },
            read.Arguments.ToArray());
        Assert.AreEqual((ushort)1, read.After.Ax);
        Assert.AreEqual(resources.Plan.ResolveCode(new(2, 0x17DB)), read.After.Pc);
        Assert.AreEqual(buffer, read.After.Sp);
        var data = resources.Plan.Segments.Single(s => s.Placement.Selector == ds).Bytes;
        Assert.IsTrue(data.AsSpan(0x9D).StartsWith("Palette\0VerticalRetrace\0"u8));
        Assert.IsTrue(data.AsSpan(0xB5).StartsWith("1\0AD_PREFS.INI\0%d\0"u8));

        // The original helper parses the buffer with "%d", tests the result and stores the enabled mode.
        string Site(ushort ip) => $"INITIALIZE {resources.Plan.ResolveCode(new(2, ip))} ";
        string At(ushort ip) => lines.Single(line => line.Contains(Site(ip)));
        StringAssert.Contains(At(0x17F7), "B80100"); // nonzero result branch
        StringAssert.Contains(At(0x17FF), "AX=0001"); // MOV [008A],AX
        StringAssert.Contains(At(0x1818), "AX=0001"); // RETF
        var depths = lines.Where(line => line.Contains(Site(0x13CC))).ToArray();
        Assert.AreEqual(7, depths.Length); // The two sprites and the mask each cause a fresh depth query.
        Assert.IsTrue(depths.All(line => line.Contains("AX=0018"))); // BITSPIXEL * PLANES
        StringAssert.Contains(At(0x3230), "6A00");   // PUSH 0 before GetDC
        StringAssert.Contains(At(0x3232), "9A");
        // Reading the preference and polling the VGA status register are separate actions.
        string waitStart = Site(0x35F9), waitEnd = Site(0x3609);
        Assert.IsFalse(lines.Any(line => line.Contains(waitStart) || line.Contains(waitEnd)));
    }

    private static void VerifyScreenDcAndResources(NeLoadPlan root, LinkedLibrary helper,
        List<Win16CallTrace> init)
    {
        FarPointer16 Site(ushort ip) => helper.Plan.ResolveCode(new(2, ip));
        var acquire = init.Single(c => c.Binding.Implementation == Win16Imports.Handler.GetDC);
        ushort screen = acquire.After.Ax;
        Assert.AreEqual((ushort)0, acquire.Arguments.Single());
        Assert.AreNotEqual((ushort)0, screen);
        Assert.AreNotEqual(AfterDarkHostContract.ReservedHdc, screen);
        Assert.AreEqual(Site(0x3237), acquire.After.Pc);
        var release = init.Single(c => c.Binding.Implementation == Win16Imports.Handler.ReleaseDC);
        var borrowed = init.Skip(init.IndexOf(acquire) + 1).TakeWhile(c => c != release).ToArray();
        Assert.AreEqual(2, borrowed.Length);
        Assert.IsTrue(borrowed.All(c => c.Binding.Implementation == Win16Imports.Handler.GetDeviceCaps));
        CollectionAssert.AreEqual(new ushort[] { screen, 12 }, borrowed[0].Arguments.ToArray());
        CollectionAssert.AreEqual(new ushort[] { screen, 14 }, borrowed[1].Arguments.ToArray());
        Assert.AreEqual(24u, borrowed[0].Returned);
        Assert.AreEqual(1u, borrowed[1].Returned);
        CollectionAssert.AreEqual(new ushort[] { 0, screen }, release.Arguments.ToArray());
        Assert.AreEqual(1u, release.Returned);
        Assert.AreEqual(Site(0x327E), release.After.Pc);

        // The caller's display context survives ReleaseDC. The helper loads AQUA's own RESINFO table.
        var later = init.Skip(init.IndexOf(release) + 1).ToList();
        var tech = later.Single(c => c.After.Pc == Site(0x33A9));
        Assert.AreEqual(Win16Imports.Handler.GetDeviceCaps, tech.Binding.Implementation);
        CollectionAssert.AreEqual(new ushort[] { AfterDarkHostContract.ReservedHdc, 2 }, tech.Arguments.ToArray());
        Assert.AreEqual(1u, tech.Returned);
        var find = later.First(c => c.Binding.Implementation == Win16Imports.Handler.FindResource);
        ushort owner = root.Segments.Single(s => s.Source.Number == root.Image.Header.AutomaticDataSegment).Placement.Selector;
        CollectionAssert.AreEqual(new ushort[] { owner, helper.Instance, 0x59, helper.Instance, 0x66 }, find.Arguments.ToArray());
        ushort resource = find.After.Ax;
        Assert.AreNotEqual((ushort)0, resource);
        var uses = later.Where(c => c.Binding.Implementation is Win16Imports.Handler.LoadResource
            or Win16Imports.Handler.LockResource or Win16Imports.Handler.GlobalUnlock or Win16Imports.Handler.FreeResource)
            .Where(c => c.Arguments.Last() == resource).ToArray();
        CollectionAssert.AreEqual(new ushort?[] { 61, 62, 19, 63 }, uses.Select(c => c.Binding.Import.Ordinal).ToArray());
        Assert.AreEqual(resource, uses[0].After.Ax);
        Assert.AreNotEqual(0u, uses[1].Returned);
        Assert.AreEqual(0u, uses[2].Returned);
        Assert.AreEqual(0u, uses[3].Returned);
        Assert.AreEqual(root.ResolveCode(new(3, 0x01C2)), uses[3].After.Pc);
    }

    private static void VerifyPaletteSelection(NeLoadPlan root, LinkedLibrary helper, Win16CallTrace[] calls, string[] lines)
    {
        FarPointer16 Site(ushort ip) => helper.Plan.ResolveCode(new(2, ip));
        const ushort display = AfterDarkHostContract.ReservedHdc;
        const ushort stock = Win16Drawing.DefaultPaletteHandle;
        // Each memory DC creation queries the source DC's palette. Both comparisons
        // see the default, so neither the restore nor RealizePalette is needed.
        for (int i = 0; i < 8; i += 4)
        {
            var create = calls[i];
            Assert.AreEqual(Win16Imports.Handler.CreateCompatibleDC, create.Binding.Implementation);
            Assert.AreEqual(display, create.Arguments.Single());
            Assert.AreNotEqual(0u, create.Returned);
            Assert.AreEqual(Site(0x2641), create.After.Pc);
            foreach (var get in new[] { calls[i + 1], calls[i + 3] })
            {
                Assert.AreEqual(Win16Imports.Handler.GetStockObject, get.Binding.Implementation);
                Assert.AreEqual((ushort)15, get.Arguments.Single());
                Assert.AreEqual(stock, get.After.Ax);
            }
            Assert.AreEqual(Site(0x27EF), calls[i + 1].After.Pc);
            Assert.AreEqual(Site(0x265F), calls[i + 3].After.Pc);
            var select = calls[i + 2];
            Assert.AreEqual(Win16Imports.Handler.SelectPalette, select.Binding.Implementation);
            CollectionAssert.AreEqual(new ushort[] { display, stock, 0 }, select.Arguments.ToArray());
            Assert.AreEqual(stock, select.After.Ax);
            Assert.AreEqual(Site(0x2803), select.After.Pc);
        }
        Assert.AreNotEqual(calls[0].Returned, calls[4].Returned);
        string samePalette = $"INITIALIZE {Site(0x281F)} ", realize = $"INITIALIZE {Site(0x281A)} ";
        Assert.AreEqual(2, lines.Count(line => line.Contains(samePalette)));
        Assert.IsFalse(lines.Any(line => line.Contains(realize)));

        var bitmap = calls[8];
        Assert.AreEqual(Win16Imports.Handler.CreateCompatibleBitmap, bitmap.Binding.Implementation);
        CollectionAssert.AreEqual(new ushort[] { display, 76, 70 }, bitmap.Arguments.ToArray());
        Assert.AreNotEqual(0u, bitmap.Returned);
        Assert.AreEqual(root.ResolveCode(new(2, 0x025F)), bitmap.After.Pc);
        Assert.AreEqual(Win16Imports.Handler.SelectObject, calls[9].Binding.Implementation);
        CollectionAssert.AreEqual(new[] { calls[4].After.Ax, bitmap.After.Ax }, calls[9].Arguments.ToArray());
        Assert.AreEqual(Win16Drawing.DefaultBitmapHandle, calls[9].After.Ax);
        Assert.AreEqual(root.ResolveCode(new(2, 0x0276)), calls[9].After.Pc);
    }

    private static void VerifySeaFloorLookup(NeLoadPlan root, LinkedLibrary helper, List<Win16CallTrace> calls, string[] lines)
    {
        FarPointer16 Site(ushort ip) => helper.Plan.ResolveCode(new(2, ip));

        // AD_RSRC stores key 700 at object+016Eh, then pushes it for _wsprintf.
        var data = helper.Plan.Segments.Single(s => s.Placement.Selector == helper.Instance).Bytes;
        Assert.IsTrue(data.AsSpan(0x6E).StartsWith("%u\0"u8));
        string At(ushort ip)
        {
            string prefix = $"INITIALIZE {Site(ip)} ";
            return lines.Single(line => line.Contains(prefix));
        }
        StringAssert.Contains(At(0x0214), "AX=02BC");
        StringAssert.Contains(At(0x05C3), "26FFB76E01");
        StringAssert.Contains(At(0x05C9), "686E00");
        StringAssert.Contains(At(0x05D6), "9A");

        var format = calls.Single(c => c.Binding.Implementation == Win16Imports.Handler.Wsprintf);
        CollectionAssert.AreEqual(new ushort[] { 0x0F6E, format.Before.Ss, 0x6E, helper.Instance, 700 },
            format.Arguments.ToArray());
        Assert.AreEqual((ushort)3, format.After.Ax);
        Assert.AreEqual(Site(0x05DB), format.After.Pc);
        Assert.AreEqual(format.Before.Sp + 4, (int)format.After.Sp);
        StringAssert.Contains(At(0x05DB), "83C40A"); // ADD SP,10
        Assert.IsTrue(lines.Any(line => line.Contains($"INITIALIZE {Site(0x05DE)} ") &&
            line.Contains($"SS:SP={format.After.Ss:X4}:{format.After.Sp + 10:X4}")));
        Assert.IsTrue(lines.Any(line => line.Contains("USER!_wsprintf") && line.Contains($"; RETF, resume {Site(0x05DB)}")));

        // Check the physical ID selected by the DLL, independently of the RESINFO parser test.
        int find = calls.FindIndex(c => c.After.Pc == Site(0x1E98));
        Assert.IsTrue(find > calls.IndexOf(format));
        var image = calls[find];
        Assert.AreEqual(Win16Imports.Handler.FindResource, image.Binding.Implementation);
        ushort instance = root.Segments.Single(s => s.Source.Number == root.Image.Header.AutomaticDataSegment).Placement.Selector;
        CollectionAssert.AreEqual(new ushort[] { instance, 0, 1900, helper.Instance, 0x76 }, image.Arguments.ToArray());
        Assert.AreNotEqual((ushort)0, image.After.Ax);
        var load = calls[find + 1];
        Assert.AreEqual(Win16Imports.Handler.LoadResource, load.Binding.Implementation);
        CollectionAssert.AreEqual(new[] { instance, image.After.Ax }, load.Arguments.ToArray());
        Assert.AreNotEqual((ushort)0, load.After.Ax);
        var locked = calls[find + 2];
        Assert.AreEqual(Win16Imports.Handler.LockResource, locked.Binding.Implementation);
        Assert.AreEqual(load.After.Ax, locked.Arguments.Single());
        Assert.AreNotEqual((ushort)0, locked.After.Dx);
        var free = calls.Single(c => c.After.Pc == Site(0x2005));
        Assert.AreEqual(Win16Imports.Handler.FreeResource, free.Binding.Implementation);
        Assert.AreEqual(load.After.Ax, free.Arguments.Single());
        Assert.AreEqual(0u, free.Returned);

        var create = calls.Single(c => c.After.Pc == Site(0x0DD0));
        Assert.AreEqual(Win16Imports.Handler.CreateCompatibleBitmap, create.Binding.Implementation);
        CollectionAssert.AreEqual(new ushort[] { AfterDarkHostContract.ReservedHdc, 192, 64 }, create.Arguments.ToArray());
        Assert.AreNotEqual((ushort)0, create.After.Ax);
        var select = calls.Single(c => c.After.Pc == Site(0x0DFA));
        var firstDc = calls.First(c => c.Binding.Implementation == Win16Imports.Handler.CreateCompatibleDC);
        Assert.AreEqual(Win16Imports.Handler.SelectObject, select.Binding.Implementation);
        CollectionAssert.AreEqual(new[] { firstDc.After.Ax, create.After.Ax }, select.Arguments.ToArray());
        Assert.AreEqual(Win16Drawing.DefaultBitmapHandle, select.After.Ax);
        StringAssert.Contains(At(0x18A9), "6A03"); // COLORONCOLOR
        StringAssert.Contains(At(0x18AB), "9A");
        StringAssert.Contains(At(0x192C), "9A"); // StretchDIBits
    }

    private static void VerifySeaFloorTransfer(AfterDarkSession<BitmapModuleState> session,
        NeResourceCatalog catalog, LinkedLibrary helper, List<Win16CallTrace> calls, int width, int height, byte[] frame)
    {
        FarPointer16 Site(ushort ip) => helper.Plan.ResolveCode(new(2, ip));
        ushort hdc = calls.First(c => c.Binding.Implementation == Win16Imports.Handler.CreateCompatibleDC).After.Ax;
        int transferIndex = calls.FindIndex(c => c.Binding.Implementation == Win16Imports.Handler.StretchDIBits);
        Assert.IsTrue(transferIndex >= 3);
        var mode = calls[transferIndex - 3];
        Assert.AreEqual(Win16Imports.Handler.SetStretchBltMode, mode.Binding.Implementation);
        CollectionAssert.AreEqual(new ushort[] { hdc, 3 }, mode.Arguments.ToArray());
        Assert.AreEqual((ushort)1, mode.After.Ax);
        Assert.AreEqual(mode.Before.Sp + 8, (int)mode.After.Sp);
        Assert.AreEqual(Site(0x18B0), mode.After.Pc);

        var info = calls[transferIndex - 2];
        var bits = calls[transferIndex - 1];
        Assert.AreEqual(Win16Imports.Handler.GlobalLock, info.Binding.Implementation);
        Assert.AreEqual(Win16Imports.Handler.GlobalLock, bits.Binding.Implementation);
        Assert.AreEqual(Site(0x18B8), info.After.Pc);
        Assert.AreEqual(Site(0x18D0), bits.After.Pc);
        Assert.AreNotEqual((ushort)0, info.After.Dx);
        Assert.AreNotEqual((ushort)0, bits.After.Dx);
        Assert.AreNotEqual(info.After.Dx, bits.After.Dx);

        var transfer = calls[transferIndex];
        Assert.AreEqual(Site(0x1931), transfer.After.Pc);
        Assert.AreEqual((ushort)64, transfer.After.Ax);
        Assert.AreEqual(transfer.Before.Sp + 36, (int)transfer.After.Sp);
        CollectionAssert.AreEqual(new ushort[]
        {
            hdc, 0, 0, 192, 64, 0, 0, 192, 64,
            bits.After.Dx, 0, info.After.Dx, 4, // four-byte library prefix before BITMAPINFO
            0, 0x00CC, 0x0020 // DIB_RGB_COLORS, SRCCOPY
        }, transfer.Arguments.ToArray());

        // The temporary DIB blocks are gone by the first screen copy. The selected
        // bitmap must own the decoded pixels independently of those guest pointers.
        int firstBlit = calls.FindIndex(transferIndex, c => c.Binding.Implementation == Win16Imports.Handler.BitBlt);
        Assert.IsTrue(firstBlit > transferIndex);
        var beforeBlit = calls.GetRange(transferIndex, firstBlit - transferIndex);
        foreach (var block in new[] { info, bits })
            Assert.IsTrue(beforeBlit.Any(c => c.Binding.Implementation == Win16Imports.Handler.GlobalFree &&
                c.Arguments.Single() == block.Arguments.Single() && c.Returned == 0));

        byte[] file = catalog.Find(new(0x7006, null), new(1900, null))!;
        byte[] tile = session.CopyFaultedDevicePixels(hdc);
        // Independent reference for this pinned 4-bit, bottom-up resource. Avoid
        // using the production decoder on both sides of a pixel comparison.
        Assert.AreEqual(192 * 64 * 3, tile.Length);
        for (int y = 0; y < 64; y++)
        for (int x = 0; x < 192; x++)
        {
            int packed = file[118 + (63 - y) * 96 + x / 2];
            int index = x % 2 == 0 ? packed >> 4 : packed & 15;
            int color = 54 + index * 4, pixel = (y * 192 + x) * 3;
            Assert.IsTrue(tile[pixel] == file[color + 2] && tile[pixel + 1] == file[color + 1] && tile[pixel + 2] == file[color]);
        }
        Assert.IsTrue(tile.Any(value => value != 0));

        const ushort display = AfterDarkHostContract.ReservedHdc;
        var blits = calls.Where(c => c.Binding.Implementation == Win16Imports.Handler.BitBlt).ToArray();
        Assert.AreEqual((width + 191) / 192, blits.Length);
        for (int i = 0; i < blits.Length; i++)
        {
            CollectionAssert.AreEqual(new ushort[] { display, (ushort)(192 * i), (ushort)(height - 64),
                192, 64, hdc, 0, 0, 0x00CC, 0x0020 }, blits[i].Arguments.ToArray());
            Assert.AreEqual(1u, blits[i].Returned);
        }

        Assert.AreEqual(width * height * 3, frame.Length);
        Assert.IsTrue(frame.AsSpan(width * 14 * 3, width * (height - 64 - 14) * 3).IndexOfAnyExcept((byte)0) < 0);
        for (int y = 0; y < 64; y++)
        for (int x = 0; x < width; x += 192)
        {
            int offset = ((height - 64 + y) * width + x) * 3;
            int count = Math.Min(192, width - x) * 3;
            Assert.IsTrue(frame.AsSpan(offset, count).SequenceEqual(tile.AsSpan(y * 192 * 3, count)));
        }
    }

    private static void Capture(string name, int width, int height, byte[] frame)
    {
        if (Environment.GetEnvironmentVariable("AFTER_DARKER_AQUA_CAPTURE") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            using var output = File.Create(Path.Combine(directory, $"{name}.png"));
            PngWriter.Write(output, width, height, frame);
        }
    }
}
