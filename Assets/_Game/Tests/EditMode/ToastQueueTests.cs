using Deadzone.UI;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>02.5.7 notification priority: a refusal is never hidden by a background event, background events are never lost, equal messages replace each other.</summary>
    public sealed class ToastQueueTests
    {
        private ToastQueue queue;

        [SetUp]
        public void SetUp() => queue = new ToastQueue();

        [Test]
        public void FirstMessage_IsShown_AndEndsAfterItsTime()
        {
            queue.Post("saved", ToastPriority.Info);
            Assert.AreEqual("saved", queue.Current);
            Assert.IsFalse(queue.Tick(2.5f));
            Assert.IsTrue(queue.Tick(0.2f), "the message ended");
            Assert.IsNull(queue.Current);
        }

        [Test]
        public void EqualPriority_ReplacesTheVisibleMessage_AsBefore()
        {
            queue.Post("first", ToastPriority.Info);
            queue.Post("second", ToastPriority.Info);
            Assert.AreEqual("second", queue.Current);
            Assert.AreEqual(0, queue.Waiting);
        }

        [Test]
        public void ARefusalIsNotHiddenByABackgroundEvent_ButWaitsAndAppearsAfterIt()
        {
            queue.Post("not enough steel", ToastPriority.Warning);
            queue.Post("construction finished", ToastPriority.Background);
            Assert.AreEqual("not enough steel", queue.Current, "the refusal stays readable");
            Assert.AreEqual(1, queue.Waiting);
            Assert.IsTrue(queue.Tick(ToastQueue.VisibleSeconds + 0.01f));
            Assert.AreEqual("construction finished", queue.Current, "the background event is shown next, not lost");
        }

        [Test]
        public void AWarningInterruptsInfo_AndAnInterruptedBackgroundMessageComesBack()
        {
            queue.Post("construction finished", ToastPriority.Background);
            queue.Post("not enough steel", ToastPriority.Warning);
            Assert.AreEqual("not enough steel", queue.Current);
            Assert.AreEqual(1, queue.Waiting, "the interrupted background message is kept");
            queue.Tick(ToastQueue.VisibleSeconds + 0.01f);
            Assert.AreEqual("construction finished", queue.Current);

            queue.Clear();
            queue.Post("saved", ToastPriority.Info);
            queue.Post("rejected", ToastPriority.Warning);
            Assert.AreEqual("rejected", queue.Current);
            Assert.AreEqual(0, queue.Waiting, "a stale info message is dropped, not queued");
        }

        [Test]
        public void SameMessageAgain_KeepsItOnScreenLonger_WithoutQueueing()
        {
            queue.Post("collected", ToastPriority.Info);
            queue.Tick(2f);
            queue.Post("collected", ToastPriority.Info);
            Assert.AreEqual(ToastQueue.VisibleSeconds, queue.Remaining, 0.001f);
            Assert.AreEqual(0, queue.Waiting);
        }

        [Test]
        public void TheWaitingLine_CollapsesDuplicates_ServesImportantFirst_AndIsLimited()
        {
            queue.Post("current", ToastPriority.Warning);
            queue.Post("b1", ToastPriority.Background);
            queue.Post("b1", ToastPriority.Background);                 // duplicate
            queue.Post("i1", ToastPriority.Info);
            queue.Post("b2", ToastPriority.Background);
            queue.Post("b3", ToastPriority.Background);                 // past the limit: the least important and newest goes
            Assert.AreEqual(ToastQueue.WaitingLimit, queue.Waiting);

            queue.Tick(ToastQueue.VisibleSeconds + 0.01f);
            Assert.AreEqual("i1", queue.Current, "info goes before background");
            queue.Tick(ToastQueue.VisibleSeconds + 0.01f);
            Assert.AreEqual("b1", queue.Current);
            queue.Tick(ToastQueue.VisibleSeconds + 0.01f);
            Assert.AreEqual("b2", queue.Current);
            queue.Tick(ToastQueue.VisibleSeconds + 0.01f);
            Assert.IsNull(queue.Current, "b3 was dropped");
        }

        [Test]
        public void EmptyMessages_AreIgnored()
        {
            queue.Post("", ToastPriority.Warning);
            queue.Post(null, ToastPriority.Info);
            Assert.IsNull(queue.Current);
        }
    }
}
