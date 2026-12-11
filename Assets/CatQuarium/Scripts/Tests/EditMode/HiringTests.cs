using System.Collections.Generic;
using CatQuarium.Shop.Staff;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class HiringTests
    {
        [Test]
        public void AListingGetsAnApplicantWhoCanBeHiredFromTomorrow()
        {
            HiringState state = default;

            Assert.That(state.Post(), Is.True);
            Assert.That(state.Apply("Mochi", "Hello", 4000), Is.True);
            Assert.That(state.Accept(state.Number, 3), Is.True);

            Assert.That(state.Stage, Is.EqualTo(HiringStage.Hired));
            Assert.That(state.StartDay, Is.EqualTo(4));
        }

        [Test]
        public void DecliningKeepsTheListingUpAndAStaleAnswerIsIgnored()
        {
            HiringState state = default;
            state.Post();
            state.Apply("Mochi", "Hello", 4000);
            int first = state.Number;

            Assert.That(state.Decline(first), Is.True);
            Assert.That(state.Stage, Is.EqualTo(HiringStage.Listed));
            state.Apply("Nori", "Hi", 5000);

            Assert.That(state.Accept(first, 1), Is.False);
            Assert.That(state.Decline(first), Is.False);
            Assert.That(state.Name, Is.EqualTo("Nori"));
        }

        [Test]
        public void StepsOutOfTurnDoNothing()
        {
            HiringState state = default;

            Assert.That(state.Apply("Mochi", "Hello", 4000), Is.False);
            Assert.That(state.Withdraw(), Is.False);
            Assert.That(state.Dismiss(), Is.False);
            state.Post();
            Assert.That(state.Post(), Is.False);
        }

        [Test]
        public void WagesAreOwedFromTheFirstDayOfWork()
        {
            HiringState state = default;
            state.Post();
            state.Apply("Mochi", "Hello", 4000);
            state.Accept(state.Number, 3);

            Assert.That(state.WageDue(3), Is.EqualTo(0));
            Assert.That(state.WageDue(4), Is.EqualTo(4000));
            Assert.That(state.WageDue(9), Is.EqualTo(4000));
            state.Dismiss();
            Assert.That(state.WageDue(9), Is.EqualTo(0));
        }

        [Test]
        public void TheWorkerTakesTheNearestJobFirst()
        {
            List<Vector3> jobs = new List<Vector3> { new Vector3(5f, 0f, 0f), new Vector3(1f, 0f, 1f), Vector3.one * 9f };

            Assert.That(Worker.NearestTo(Vector3.zero, jobs), Is.EqualTo(1));
            Assert.That(Worker.NearestTo(Vector3.zero, new List<Vector3>()), Is.EqualTo(-1));
        }
    }
}
