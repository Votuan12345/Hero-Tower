using System.Collections.Generic;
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
            QaSegmentDebugLog.Add(1.25f, "AF callback");
            QaSegmentDebugLog.Add(3.5f, "RC done");

            var entries = QaSegmentDebugLog.Entries;
            Assert.AreEqual(2, entries.Count);
            Assert.AreEqual("[1.3s] AF callback", entries[0]);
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
        public void DescribeConversion_ShowsRawFields()
        {
            var data = new Dictionary<string, object>
            {
                { "af_status", "Non-organic" },
                { "media_source", "tapjoy_int" },
                { "campaign", "TJ_CPE_DR_com.count.conquer.hero.power_AND" },
            };

            Assert.AreEqual(
                "af_status=Non-organic, media_source=tapjoy_int, campaign=TJ_CPE_DR_com.count.conquer.hero.power_AND",
                QaSegmentDebugLog.DescribeConversion(data));
        }

        [Test]
        public void DescribeConversion_MissingFieldsShownAsDash()
        {
            var data = new Dictionary<string, object> { { "af_status", "Organic" }, { "campaign", null } };

            Assert.AreEqual("af_status=Organic, media_source=-, campaign=-", QaSegmentDebugLog.DescribeConversion(data));
            Assert.AreEqual("af_status=-, media_source=-, campaign=-", QaSegmentDebugLog.DescribeConversion(null));
        }

        [Test]
        public void Clear_ResetsStateAndEntries()
        {
            QaSegmentDebugLog.Add(1f, "x");
            QaSegmentDebugLog.AfCallback = "a";
            QaSegmentDebugLog.FirebaseCampaignName = "b";
            QaSegmentDebugLog.RemoteFetchInfo = "c";

            QaSegmentDebugLog.Clear();

            Assert.AreEqual(0, QaSegmentDebugLog.Entries.Count);
            Assert.IsNull(QaSegmentDebugLog.AfCallback);
            Assert.IsNull(QaSegmentDebugLog.FirebaseCampaignName);
            Assert.IsNull(QaSegmentDebugLog.RemoteFetchInfo);
        }
    }
}
