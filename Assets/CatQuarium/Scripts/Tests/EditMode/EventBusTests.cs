using CatQuarium.Core.Events;
using NUnit.Framework;

namespace CatQuarium.Tests.EditMode
{
    public class EventBusTests
    {
        private struct Ping
        {
            public int Value;
        }

        private struct Other
        {
        }

        private int _received;

        [SetUp]
        public void SetUp()
        {
            _received = 0;
            EventBus.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
        }

        [Test]
        public void SubscribersReceiveThePayload()
        {
            EventBus<Ping>.Subscribe(Receive);
            EventBus<Ping>.Publish(new Ping { Value = 3 });

            Assert.AreEqual(3, _received);
        }

        [Test]
        public void UnsubscribedAndClearedHandlersReceiveNothing()
        {
            EventBus<Ping>.Subscribe(Receive);
            EventBus<Ping>.Unsubscribe(Receive);
            EventBus<Ping>.Publish(new Ping { Value = 3 });
            EventBus<Ping>.Subscribe(Receive);
            EventBus.Clear();
            EventBus<Ping>.Publish(new Ping { Value = 3 });

            Assert.AreEqual(0, _received);
        }

        [Test]
        public void PayloadTypesAreKeptApart()
        {
            EventBus<Ping>.Subscribe(Receive);
            EventBus<Other>.Publish(new Other());

            Assert.AreEqual(0, _received);
        }

        private void Receive(Ping ping)
        {
            _received += ping.Value;
        }
    }
}
