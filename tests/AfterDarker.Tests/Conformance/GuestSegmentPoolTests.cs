using AfterDarker.Core.Win16;
using AfterDarker.Runtime;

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
