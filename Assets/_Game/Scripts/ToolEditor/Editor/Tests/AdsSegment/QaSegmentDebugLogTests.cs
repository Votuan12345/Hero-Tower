using NUnit.Framework;

namespace HeroTower.Tests.AdsSegment
{
    public class QaSegmentDebugLogTests
    {
        [SetUp]
        public void SetUp() => QaSegmentDebugLog.Clear();

        [TearDown]
        public void TearDown() => QaSegmentDebugLog.Clear();

        [Test]
        public void Add_KeepsOrderWithTimestamp()
        {
            QaSegmentDebugLog.Add(1.25f, "RC start");
            QaSegmentDebugLog.Add(3.5f, "RC done");

            var entries = QaSegmentDebugLog.Entries;
            Assert.AreEqual(2, entries.Count);
            Assert.AreEqual("[1.3s] RC start", entries[0]);
            Assert.AreEqual("[3.5s] RC done", entries[1]);
        }

        [Test]
        public void Add_DropsOldestBeyondCapacity()
        {
            for (int i = 0; i < QaSegmentDebugLog.Capacity + 5; i++)
                QaSegmentDebugLog.Add(i, "e" + i);

            var entries = QaSegmentDebugLog.Entries;
            Assert.AreEqual(QaSegmentDebugLog.Capacity, entries.Count);
            StringAssert.EndsWith(" e5", entries[0]);
            StringAssert.EndsWith(" e" + (QaSegmentDebugLog.Capacity + 4), entries[entries.Count - 1]);
        }

        [Test]
        public void Clear_ResetsStateAndEntries()
        {
            QaSegmentDebugLog.Add(1f, "x");
            QaSegmentDebugLog.RemoteFetchInfo = "c";

            QaSegmentDebugLog.Clear();

            Assert.AreEqual(0, QaSegmentDebugLog.Entries.Count);
            Assert.IsNull(QaSegmentDebugLog.RemoteFetchInfo);
        }
    }
}
