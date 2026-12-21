using System.Collections.Generic;
using Data;
using LobbyScene;
using NUnit.Framework;

namespace WordOnline.Tests
{
    public class QueueLengthSubscriptionTests
    {
        private const string Zero = "event: queue-length\r\ndata: {\"length\":0}\r\n\r\n";
        private const string Three = "event:queue-length\ndata:{\"length\":3}\n\n";
        private readonly Server server = new Server("test", "localhost", 6209);
        private readonly List<int?> changes = new List<int?>();
        private readonly List<string> connections = new List<string>();
        private QueueLengthSubscription subscription;

        [SetUp]
        public void SetUp()
        {
            changes.Clear();
            connections.Clear();
            subscription = new QueueLengthSubscription(
                (url, token) => connections.Add($"{url} {token}"),
                () => connections.Add("stop"));
            subscription.Subscribe(changes.Add);
            Tick(0);
        }

        private void Tick(float now)
        {
            subscription.Tick(server, "jwt", now);
        }

        [Test]
        public void SplitEventsAndComments_OnlyPublishChangesIncludingZero()
        {
            foreach (char ch in Zero) subscription.Receive(ch.ToString(), 0);
            subscription.Receive(": heartbeat\n\nevent: other\ndata: {\"length\":5}\n\n" + Three + Three, 20);
            subscription.Receive(": heartbeat\n\n", 60);
            Tick(100);

            CollectionAssert.AreEqual(new int?[] { null, 0, 3 }, changes);
            CollectionAssert.AreEqual(new[] { "http://localhost:6209/api/match/length/events jwt" }, connections);
        }

        [Test]
        public void IndicatorsShareSnapshotAndOnlyLastUnsubscribeStopsStream()
        {
            subscription.Receive(Three, 1);
            var second = new List<int?>();
            subscription.Subscribe(second.Add);
            subscription.Unsubscribe(changes.Add);
            Tick(2);
            subscription.Receive(Zero, 2);
            subscription.Unsubscribe(second.Add);
            subscription.Receive(Three, 3);
            Tick(99);

            CollectionAssert.AreEqual(new int?[] { null, 3 }, changes);
            CollectionAssert.AreEqual(new int?[] { 3, 0 }, second);
            Assert.AreEqual(2, connections.Count);
            Assert.AreEqual("stop", connections[1]);

            subscription.Subscribe(second.Add);
            Tick(100);
            Assert.AreEqual(3, connections.Count);
            Assert.IsNull(second[2]);
        }

        [Test]
        public void TimeoutAndNetworkFailure_BackOffUntilSnapshotRestoresStream()
        {
            subscription.Receive(": heartbeat\n\n", 30);
            Tick(45);
            Tick(46);
            subscription.Closed(503);
            Tick(47);
            Tick(48);
            Assert.AreEqual(4, connections.Count);
            Tick(49);
            subscription.Receive(Three, 49);
            Tick(94);
            Tick(95);
            subscription.Receive(Zero, 95);

            Assert.AreEqual(7, connections.Count);
            CollectionAssert.AreEqual(new int?[] { null, 3, null, 0 }, changes);
        }

        [Test]
        public void UnsubscribeDuringBackoff_CancelsRetry()
        {
            subscription.Closed(0);
            Tick(1);
            subscription.Unsubscribe(changes.Add);
            Tick(60);
            Assert.AreEqual(2, connections.Count);
        }

        [Test]
        public void ServerSwitchDropsBufferedEvent_AndTokenRefreshRetriesUnsupportedStream()
        {
            subscription.Receive(Three + "event: queue-length\ndata: {\"length\":", 1);
            var other = new Server("new", "localhost", 6210);
            subscription.Tick(other, "jwt", 2);
            subscription.Receive("9}\n\n", 2);
            subscription.Closed(404);
            subscription.Tick(other, "jwt", 3);
            subscription.Tick(other, "jwt", 90);
            Assert.AreEqual(4, connections.Count);
            subscription.Tick(other, "new", 91);
            subscription.Receive(Zero, 91);

            Assert.AreEqual("http://localhost:6210/api/match/length/events new", connections[4]);
            CollectionAssert.AreEqual(new int?[] { null, 3, null, 0 }, changes);
        }

        [TestCase("{}")]
        [TestCase("{\"length\":null}")]
        [TestCase("{\"length\":-1}")]
        [TestCase("{\"length\":2.5}")]
        [TestCase("{\"length\":\"0\"}")]
        [TestCase("not json")]
        public void IncompatibleData_ClearsNumberAndSuspendsRetries(string data)
        {
            subscription.Receive(Three + "event: queue-length\ndata:" + data + "\n\n", 1);
            Tick(1);
            Tick(120);

            CollectionAssert.AreEqual(new int?[] { null, 3, null }, changes);
            Assert.AreEqual(2, connections.Count);
        }
    }
}
