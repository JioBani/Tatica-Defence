using NUnit.Framework;
using Tatica.Battle.Waves.Application;

namespace Tatica.Tests.Editor.Battle.Waves
{
    /// <summary>남은 침략자 수와 웨이브 완료 판정을 씬 없이 확인한다.</summary>
    public class WaveProgressTests
    {
        private WaveProgress _progress;

        [SetUp]
        public void SetUp()
        {
            _progress = new WaveProgress();
        }

        [Test]
        public void TryRecordDefeat_MoreThanTotal_StopsAtZero()
        {
            _progress.Begin(2);
            Assert.That(_progress.RemainingCount, Is.EqualTo(2));

            Assert.That(_progress.TryRecordDefeat(), Is.True);
            Assert.That(_progress.RemainingCount, Is.EqualTo(1));

            Assert.That(_progress.TryRecordDefeat(), Is.True);
            Assert.That(_progress.RemainingCount, Is.Zero);

            Assert.That(_progress.TryRecordDefeat(), Is.False);
            Assert.That(_progress.RemainingCount, Is.Zero);
        }

        [Test]
        public void TryRecordDefeat_AfterEnd_IsIgnoredAndNotCarriedOver()
        {
            _progress.Begin(2);
            _progress.End();

            Assert.That(_progress.TryRecordDefeat(), Is.False);
            Assert.That(_progress.RemainingCount, Is.Zero);

            _progress.Begin(2);
            Assert.That(_progress.RemainingCount, Is.EqualTo(2));
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void TryComplete_SpawnPendingOrInvaderActive_WaitsThenCompletes(bool isSpawnFinished, bool hasActiveInvader)
        {
            _progress.Begin(1);

            Assert.That(_progress.TryComplete(isSpawnFinished, hasActiveInvader), Is.False);
            Assert.That(_progress.TryComplete(true, false), Is.True);
        }

        [Test]
        public void TryComplete_Repeated_CompletesOnce()
        {
            _progress.Begin(1);

            Assert.That(_progress.TryComplete(true, false), Is.True);
            Assert.That(_progress.TryComplete(true, false), Is.False);
        }

        [Test]
        public void TryComplete_AllDefeatedButStillActive_Waits()
        {
            _progress.Begin(1);
            _progress.TryRecordDefeat();

            Assert.That(_progress.TryComplete(true, true), Is.False, "쓰러지는 침략자가 사라져야 완료한다.");
        }

        [Test]
        public void TryComplete_EmptyWave_Completes()
        {
            _progress.Begin(0);

            Assert.That(_progress.TryComplete(true, false), Is.True);
        }

        [Test]
        public void TryComplete_BeforeBeginOrAfterEnd_DoesNothing()
        {
            Assert.That(_progress.TryComplete(true, false), Is.False);

            _progress.Begin(3);
            _progress.End();

            Assert.That(_progress.TryComplete(true, false), Is.False);
            Assert.That(_progress.RemainingCount, Is.Zero);
        }

        [Test]
        public void Begin_AfterCompletedWave_StartsFresh()
        {
            _progress.Begin(3);
            _progress.TryRecordDefeat();
            _progress.TryComplete(true, false);
            _progress.End();

            _progress.Begin(2);

            Assert.That(_progress.RemainingCount, Is.EqualTo(2));
            Assert.That(_progress.TryComplete(true, false), Is.True);
        }
    }
}
