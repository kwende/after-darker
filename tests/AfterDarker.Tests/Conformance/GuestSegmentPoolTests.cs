using AfterDarker.Core.Win16;
using AfterDarker.Runtime;
using UnicornEngine.Const;

namespace AfterDarker.Tests.Conformance;

[TestClass]
[TestCategory("Conformance")]
public sealed class GuestSegmentPoolTests
{
    [TestMethod]
    public void StaticMappingsCannotOverlapEitherReservedRange()
    {
        using var guest = new SegmentedGuest();
        Assert.Throws<ArgumentException>(() => guest.Map(8, 0x300000, [1], false));
        Assert.Throws<ArgumentException>(() => guest.Map(8, 0x304000, [1], false));
        Assert.Throws<ArgumentException>(() => guest.Map(8, 0x00FFF000, new byte[4097], false));
        Assert.Throws<ArgumentException>(() => guest.Map(8, 0x01000000, [1], false));
        guest.Map(8, 0x10000, [1], false);
        IGuestSegmentPool pool = guest;
        Assert.Throws<InvalidOperationException>(() => pool.Acquire(60));
        guest.Install(16);
        Assert.Throws<InvalidOperationException>(() => pool.Release(8));
        Assert.AreEqual((byte)1, guest.Read(new(8, 0), 1)[0]);
    }

    [TestMethod]
    public void ExactBoundsAndOwnershipSurviveGrowthShrinkAndReuse()
    {
        using var first = new SegmentedGuest();
        using var second = new SegmentedGuest();
        first.Install(8);
        second.Install(8);
        IGuestSegmentPool pool = first;
        ushort selector = pool.Acquire(4097);
        first.Write(new(selector, 4096), [0x77]);
        Assert.Throws<InvalidOperationException>(() => first.Write(new(selector, 4096), [1, 2]));
        Assert.Throws<InvalidOperationException>(() => second.Read(new(selector, 0), 1));
        Assert.Throws<InvalidOperationException>(() => ((IGuestSegmentPool)second).Release(selector));
        pool.Release(selector);
        Assert.Throws<InvalidOperationException>(() => pool.Release(selector));
        Assert.Throws<InvalidOperationException>(() => first.ValidateWrite(new(selector, 0), 1));
        Assert.AreEqual(selector, pool.Acquire(1));
        Assert.Throws<InvalidOperationException>(() => first.Read(new(selector, 1), 1));
        pool.Release(selector);
        Assert.AreEqual(selector, pool.Acquire(4097));
        Assert.AreEqual((byte)0, first.Read(new(selector, 4096), 1)[0]);
        pool.Release(selector);
    }

    [TestMethod]
    public void ProfileSlotLimitLeavesTheRemainingDescriptorsUnavailable()
    {
        using var guest = new SegmentedGuest { DataSlotLimit = 2, ReuseSmallBlockPages = true };
        guest.Install(8);
        IGuestSegmentPool pool = guest;
        ushort first = pool.Acquire(1);
        Assert.AreEqual((ushort)0, pool.Acquire(65537));
        Assert.AreEqual((ushort)(first + 8), pool.Acquire(1));
        Assert.AreEqual((ushort)0, pool.Acquire(1));
        pool.Release(first);
        Assert.AreEqual(first, pool.Acquire(1));
    }

    [TestMethod]
    public void IdlePagesAreInaccessibleClearedOnReuseAndEvictedForLargerRequests()
    {
        using var guest = new SegmentedGuest { ReuseSmallBlockPages = true };
        guest.Install(8);
        IGuestSegmentPool pool = guest;
        ushort first = pool.Acquire(16);
        guest.Write(new(first, 15), [0xA5]);
        pool.Release(first);
        Assert.AreEqual(1, guest.IdlePageCount);
        Assert.AreEqual((ushort)0, pool.FirstSelectorFor(first));
        Assert.Throws<InvalidOperationException>(() => guest.Read(new(first, 0), 1));
        Assert.AreEqual(first, pool.Acquire(32));
        Assert.AreEqual(0, guest.IdlePageCount);
        Assert.AreEqual((byte)0, guest.Read(new(first, 15), 1)[0]);
        Assert.IsTrue(pool.TryGrow(first, 4097));
        pool.Release(first);

        // A multi-selector request overlaps the first 256 slots. The 257th
        // idle page must also be evicted to stay inside the same 16 MiB budget.
        var slots = Enumerable.Range(0, SegmentedGuest.DataByteBudget / 65536 + 1)
            .Select(_ => pool.Acquire(1)).ToArray();
        foreach (ushort selector in slots) pool.Release(selector);
        Assert.AreEqual(slots.Length, guest.IdlePageCount);
        Assert.AreEqual(first, pool.Acquire(SegmentedGuest.DataByteBudget));
        Assert.AreEqual(0, guest.IdlePageCount);
        pool.Release(first);
    }

    [TestMethod]
    public void FragmentedPoolNeedsConsecutiveSlotsAndReusesHolesAfterRelease()
    {
        using var guest = new SegmentedGuest();
        guest.Install(8);
        IGuestSegmentPool pool = guest;
        var slots = Enumerable.Range(0, SegmentedGuest.DataSlotCount).Select(_ => pool.Acquire(1)).ToArray();
        for (int i = 0; i < slots.Length; i += 2) pool.Release(slots[i]);

        // More than a thousand free slots, but none adjacent.
        guest.Write(new(slots[3], 0), [0xA5]);
        Assert.AreEqual((ushort)0, pool.Acquire(65537));
        Assert.AreEqual((ushort)0, pool.FirstSelectorFor(slots[0]));
        pool.Release(slots[1]);
        ushort first = pool.Acquire(3 * 65536);
        Assert.AreEqual(slots[0], first);
        Assert.AreEqual(first, pool.FirstSelectorFor(slots[2]));
        Assert.Throws<InvalidOperationException>(() => pool.Release(slots[1]));
        guest.Write(new(slots[2], 65535), [0x42]);
        pool.Release(first);
        Assert.AreEqual((byte)0xA5, guest.Read(new(slots[3], 0), 1)[0]);
        for (int i = 3; i < slots.Length; i += 2) pool.Release(slots[i]);
    }

    [TestMethod]
    public void LargeRequestsChargeRoundedPagesOnceAndReturnTheWholeBudget()
    {
        using var guest = new SegmentedGuest();
        guest.Install(8);
        IGuestSegmentPool pool = guest;
        ushort first = pool.Acquire(1);
        int remaining = SegmentedGuest.DataByteBudget - SegmentedGuest.PageBytes;
        Assert.AreEqual((ushort)0, pool.Acquire(remaining + 1));
        Assert.AreEqual((ushort)0, pool.Acquire(int.MaxValue));
        ushort rest = pool.Acquire(remaining);
        Assert.AreEqual(first + 8, (int)rest);
        Assert.AreEqual((ushort)0, pool.Acquire(1));
        pool.Release(first);
        pool.Release(rest);

        Assert.AreEqual(first, pool.Acquire(SegmentedGuest.DataByteBudget));
        ushort last = (ushort)(first + (SegmentedGuest.DataByteBudget / 65536 - 1) * 8);
        guest.Write(new(last, 65535), [0x42]);
        pool.Release(first);
        Assert.Throws<InvalidOperationException>(() => guest.Read(new(last, 65535), 1));
    }

    [TestMethod]
    public void ReleaseChecksTheWholeRunForTheActiveStackBeforeUnmapping()
    {
        using var guest = new SegmentedGuest();
        guest.Map(8, 0x10000, new byte[4096], false);
        guest.Install(16);
        IGuestSegmentPool pool = guest;
        ushort first = pool.Acquire(2 * 65536);
        ushort second = (ushort)(first + 8);
        guest.Set(X86.UC_X86_REG_SS, second);
        Assert.Throws<InvalidOperationException>(() => pool.Release(first));
        guest.Write(new(first, 0), [1]);
        guest.Write(new(second, 0), [2]);
        guest.Set(X86.UC_X86_REG_SS, 8);
        pool.Release(first);
        Assert.AreEqual((ushort)0, pool.FirstSelectorFor(second));
    }

    [TestMethod]
    [DataRow(1, SegmentedGuest.DataSlotCount)]
    [DataRow(65536, SegmentedGuest.DataByteBudget / 65536)]
    public void BothSelectorAndPageExhaustionAreRecoverable(int size, int count)
    {
        using var guest = new SegmentedGuest();
        guest.Install(8);
        IGuestSegmentPool pool = guest;
        var live = new HashSet<ushort>();
        for (int i = 0; i < count; i++)
        {
            ushort s = pool.Acquire(size);
            Assert.IsTrue(s != 0 && live.Add(s));
        }
        Assert.AreEqual((ushort)0, pool.Acquire(1));
        ushort last = live.Max();
        guest.Write(new(last, 0), [0xAB]);
        pool.Release(last);
        Assert.AreEqual(last, pool.Acquire(size));
        Assert.AreEqual((byte)0, guest.Read(new(last, 0), 1)[0]);
        foreach (ushort s in live) pool.Release(s);
    }
}
