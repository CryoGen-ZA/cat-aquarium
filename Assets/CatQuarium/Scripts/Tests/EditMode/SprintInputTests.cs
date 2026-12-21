using CatQuarium.Player;
using NUnit.Framework;

namespace CatQuarium.Tests.EditMode
{
    public class SprintInputTests
    {
        private const float Frame = 0.02f;

        private SprintInput _sprint;

        [SetUp]
        public void SetUp()
        {
            _sprint = new SprintInput();
        }

        [Test]
        public void AGamepadPressTurnsItOnAndTheNextOff()
        {
            Assert.IsTrue(PressPad());
            Assert.IsTrue(Go());
            Assert.IsFalse(PressPad());
            Assert.IsFalse(Go());
        }

        [Test]
        public void HoldingTheGamepadButtonTogglesOnlyOnce()
        {
            PressPad();
            Assert.IsTrue(_sprint.Step(false, true, true, true, Frame));
            Assert.IsTrue(_sprint.Step(false, true, true, true, Frame));
        }

        [Test]
        public void AKeyOnlyCountsWhileHeld()
        {
            Assert.IsTrue(_sprint.Step(true, true, false, true, Frame));
            Assert.IsTrue(_sprint.Step(false, true, false, true, Frame));
            Assert.IsFalse(Go());
        }

        [Test]
        public void StoppingTurnsItOff()
        {
            PressPad();
            _sprint.Step(false, false, false, false, SprintInput.GraceSeconds + Frame);
            Assert.IsFalse(Go());
        }

        [Test]
        public void TurningRoundKeepsItOn()
        {
            PressPad();
            _sprint.Step(false, false, false, false, SprintInput.GraceSeconds * 0.5f);
            Assert.IsTrue(Go());
        }

        [Test]
        public void AKeyDoesNotTurnOffAGamepadsSprint()
        {
            PressPad();
            _sprint.Step(true, true, false, true, Frame);
            Assert.IsTrue(Go());
        }

        [Test]
        public void StopTurnsItOff()
        {
            PressPad();
            _sprint.Stop();
            Assert.IsFalse(Go());
        }

        private bool PressPad()
        {
            return _sprint.Step(true, true, true, true, Frame);
        }

        private bool Go()
        {
            return _sprint.Step(false, false, false, true, Frame);
        }
    }
}
