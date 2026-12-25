using System;
using Evo.Core.Fitness;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    // Expected values are derived by hand from faz-03 step 1. With dt = 0.02: warmup = step 100,
    // early stop = step 250, end = step 750; steps 101..750 are measured (650 steps = 13 s).
    public class AuditPhase3FitnessTests
    {
        const double Dt = 0.02;
        const double Tol = 1e-9;
        const double Upright = 0;
        const double Fallen = 1.5;

        static FitnessTracker Drive(FitnessSettings settings, int steps, Func<int, double> x,
            Func<int, bool> fallen = null, Func<int, bool> airborne = null, Func<int, double> z = null, double dt = Dt)
        {
            var tracker = new FitnessTracker(settings, dt);
            for (int n = 1; n <= steps; n++)
                tracker.Step(x(n), z == null ? 0 : z(n), fallen != null && fallen(n) ? Fallen : Upright,
                    airborne != null && airborne(n));
            return tracker;
        }

        static double Walk(int n) => 0.5 * n * Dt;

        [Test]
        public void StartPositionIsThePositionAtTheWarmupStep()
        {
            // Position 99 before warmup must not matter; step 100 is at 3, step 750 at 10.
            var m = Drive(new FitnessSettings(), 750, n => n < 100 ? 99 : n == 100 ? 3 : 10).Finish();
            Assert.That(m.Dx, Is.EqualTo(7).Within(Tol));
        }

        [Test]
        public void HorizontalUsesBothAxes()
        {
            var m = Drive(new FitnessSettings(), 750, n => n <= 100 ? 1 : 4, z: n => n <= 100 ? 1 : 5).Finish();
            Assert.That(m.Dx, Is.EqualTo(3).Within(Tol));
            Assert.That(m.Horizontal, Is.EqualTo(5).Within(Tol));
        }

        [Test]
        public void WarmupStepItselfIsNotPenalisedButTheNextOneIs()
        {
            var s = new FitnessSettings();
            var at100 = Drive(s, 750, Walk, n => n == 100, n => n == 100).Finish();
            Assert.That(at100.FallenSeconds, Is.EqualTo(0));
            Assert.That(at100.AirborneSeconds, Is.EqualTo(0));

            var at101 = Drive(s, 750, Walk, n => n == 101, n => n == 101).Finish();
            Assert.That(at101.FallenSeconds, Is.EqualTo(0.02).Within(Tol));
            Assert.That(at101.AirborneSeconds, Is.EqualTo(0.02).Within(Tol));
        }

        [Test]
        public void FallenAndAirborneAreCountedIndependentlyAndBothPenalised()
        {
            // Fallen 13 s, airborne steps 701..750 = 1 s, Dx = 6.5.
            var s = new FitnessSettings { FallenWeight = 0.25, AirborneWeight = 2 };
            var m = Drive(s, 750, Walk, n => true, n => n > 700).Finish();
            Assert.That(m.FallenSeconds, Is.EqualTo(13).Within(Tol));
            Assert.That(m.AirborneSeconds, Is.EqualTo(1).Within(Tol));
            Assert.That(WalkingFitness.Of(m, s), Is.EqualTo(6.5 - 0.25 * 13 - 2 * 1).Within(1e-5));
        }

        [Test]
        public void TiltThresholdIsStrict()
        {
            var s = new FitnessSettings { FallenAngle = 1 };
            var at = new FitnessTracker(s, Dt);
            var above = new FitnessTracker(s, Dt);
            for (int n = 1; n <= 750; n++) { at.Step(Walk(n), 0, 1, false); above.Step(Walk(n), 0, 1.0000001, false); }
            Assert.That(at.Finish().FallenSeconds, Is.EqualTo(0));
            Assert.That(above.Finish().FallenSeconds, Is.EqualTo(13).Within(Tol));
        }

        [Test]
        public void ExactlyTheMinimumDistanceIsNotStopped()
        {
            var t = Drive(new FitnessSettings(), 250, n => n <= 100 ? 0 : 0.1);
            Assert.That(t.Done, Is.False);
            var below = Drive(new FitnessSettings(), 250, n => n <= 100 ? 0 : 0.0999);
            Assert.That(below.Done, Is.True);
        }

        [Test]
        public void EarlyStopIsDecidedOnlyAtTheEarlyStopStep()
        {
            // Behind before step 250 is fine, falling back after it is fine too.
            var t = Drive(new FitnessSettings(), 750, n => n == 250 ? 5 : 0);
            var m = t.Finish();
            Assert.That(m.StoppedEarly, Is.False);
            Assert.That(m.Steps, Is.EqualTo(750));
            Assert.That(m.Dx, Is.EqualTo(0).Within(Tol));
        }

        [Test]
        public void EarlyStopComparesDxNotHorizontalDistance()
        {
            var m = Drive(new FitnessSettings(), 250, n => 0, z: n => n * 0.1).Finish();
            Assert.That(m.StoppedEarly, Is.True);
            Assert.That(m.Horizontal, Is.EqualTo(15).Within(1e-6));
        }

        [Test]
        public void RemainderIsAddedOnlyForTheStateAtTheStopStep()
        {
            // Fallen 101..249 = 149 steps = 2.98 s, upright at 250: no remainder.
            var upright = Drive(new FitnessSettings(), 250, n => 0, n => n < 250, n => n == 250).Finish();
            Assert.That(upright.StoppedEarly, Is.True);
            Assert.That(upright.Steps, Is.EqualTo(250));
            Assert.That(upright.FallenSeconds, Is.EqualTo(2.98).Within(Tol));
            // Airborne only at step 250: 0.02 + 10 s.
            Assert.That(upright.AirborneSeconds, Is.EqualTo(10.02).Within(Tol));
        }

        [Test]
        public void EarlyStoppedDxIsTheValueAtTheStopStep()
        {
            var s = new FitnessSettings();
            var m = Drive(s, 250, n => n <= 100 ? 0 : -0.01 * (n - 100)).Finish();
            Assert.That(m.Dx, Is.EqualTo(-1.5).Within(Tol));
            Assert.That(WalkingFitness.Of(m, s), Is.EqualTo(-1.5f).Within(1e-6f));
        }

        [Test]
        public void NothingChangesAfterDoneNotEvenNaN()
        {
            var t = Drive(new FitnessSettings(), 750, Walk);
            Assert.That(t.Done, Is.True);
            t.Step(double.NaN, 0, 0, true);
            t.Step(1000, 1000, Fallen, true);
            var m = t.Finish();
            Assert.That(m.Invalid, Is.False);
            Assert.That(m.Steps, Is.EqualTo(750));
            Assert.That(m.Dx, Is.EqualTo(6.5).Within(Tol));
            Assert.That(m.AirborneSeconds, Is.EqualTo(0));
        }

        [Test]
        public void MarkInvalidWorksAfterDoneAndIsPermanent()
        {
            var s = new FitnessSettings();
            var t = Drive(s, 750, Walk);
            t.MarkInvalid();
            t.Step(1, 1, 0, false);
            var m = t.Finish();
            Assert.That(m.Invalid, Is.True);
            Assert.That(m.Dx, Is.EqualTo(0));
            Assert.That(m.Horizontal, Is.EqualTo(0));
            Assert.That(m.Steps, Is.EqualTo(750));
            Assert.That(WalkingFitness.Of(m, s), Is.EqualTo(-1e6f));
        }

        [Test]
        public void MarkInvalidAfterFinishIsStillHonoured()
        {
            var t = Drive(new FitnessSettings(), 750, Walk);
            t.Finish();
            t.MarkInvalid();
            Assert.That(t.Finish().Invalid, Is.True);
        }

        [Test]
        public void MarkInvalidBeforeAnyStepAllowsFinish()
        {
            var t = new FitnessTracker(new FitnessSettings(), Dt);
            t.MarkInvalid();
            Assert.That(t.Done, Is.True);
            var m = t.Finish();
            Assert.That(m.Invalid, Is.True);
            Assert.That(m.Steps, Is.EqualTo(0));
        }

        [Test]
        public void NonFiniteInputInvalidatesAtThatStep(
            [Values(double.NaN, double.PositiveInfinity, double.NegativeInfinity)] double bad,
            [Values(0, 1, 2)] int argument, [Values(10, 100, 250, 400, 750)] int badStep)
        {
            var t = new FitnessTracker(new FitnessSettings(), Dt);
            for (int n = 1; n <= badStep; n++)
            {
                Assert.That(t.Done, Is.False, "step " + n);
                bool now = n == badStep;
                t.Step(now && argument == 0 ? bad : Walk(n), now && argument == 1 ? bad : 0,
                    now && argument == 2 ? bad : n > 100 && n <= 150 ? Fallen : 0, false);
            }
            Assert.That(t.Done, Is.True);
            t.Step(1, 1, 0, false);
            var m = t.Finish();
            Assert.That(m.Invalid, Is.True);
            Assert.That(m.Steps, Is.EqualTo(badStep));
            Assert.That(m.Dx, Is.EqualTo(0));
            Assert.That(m.Horizontal, Is.EqualTo(0));
            if (badStep >= 250) Assert.That(m.FallenSeconds, Is.EqualTo(1).Within(Tol));
            Assert.That(double.IsNaN(m.AirborneSeconds), Is.False);
            Assert.That(WalkingFitness.Of(m, new FitnessSettings()), Is.EqualTo(-1e6f));
        }

        [TestCase(-1e308, 1e308, 0, Description = "double overflow in the subtraction")]
        [TestCase(0, 1e39, 0, Description = "finite double, infinite float")]
        [TestCase(0, 3e38, 3e38, Description = "Dx fits a float, Horizontal does not")]
        [TestCase(0, 1, 1e200, Description = "z squared overflows")]
        public void OverflowingDistanceIsInvalid(double x0, double x1, double z1)
        {
            var m = Drive(new FitnessSettings(), 750, n => n <= 100 ? x0 : x1, z: n => n <= 100 ? 0 : z1).Finish();
            Assert.That(m.Invalid, Is.True);
            Assert.That(m.Dx, Is.EqualTo(0));
            Assert.That(m.Horizontal, Is.EqualTo(0));
        }

        [Test]
        public void OverflowDuringEarlyStopIsInvalid()
        {
            var m = Drive(new FitnessSettings(), 250, n => n <= 100 ? 1e308 : -1e308).Finish();
            Assert.That(m.Invalid, Is.True);
            Assert.That(m.Dx, Is.EqualTo(0));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(249)]
        [TestCase(749)]
        public void FinishBeforeDoneThrows(int steps)
        {
            var t = Drive(new FitnessSettings(), steps, Walk);
            Assert.That(t.Done, Is.False);
            Assert.Throws<InvalidOperationException>(() => t.Finish());
        }

        // steps = ceil(duration / dt - 0.001)
        [TestCase(0.01, 1500, 500)]
        [TestCase(1.0 / 60, 900, 300)]
        [TestCase(0.03, 500, 167)]
        [TestCase(0.3, 50, 17)]
        [TestCase(0.4, 38, 13)]
        public void StepCountsFollowTheCeilingRule(double dt, int total, int early)
        {
            var walker = new FitnessTracker(new FitnessSettings(), dt);
            int n = 0;
            while (!walker.Done && n < 5000) { n++; walker.Step(n * dt, 0, 0, false); }
            Assert.That(n, Is.EqualTo(total));
            Assert.That(walker.Finish().Steps, Is.EqualTo(total));

            var still = new FitnessTracker(new FitnessSettings(), dt);
            n = 0;
            while (!still.Done && n < 5000) { n++; still.Step(0, 0, Fallen, false); }
            Assert.That(n, Is.EqualTo(early));
            // Fallen from warmup to the end of the full run, whichever step it stopped at.
            int warmup = (int)Math.Ceiling(2 / dt - 0.001);
            Assert.That(still.Finish().FallenSeconds, Is.EqualTo((total - warmup) * dt).Within(Tol));
        }

        [Test]
        public void EarlyStopOffIgnoresItsTimeAndDistance()
        {
            var s = new FitnessSettings { EarlyStop = false, EarlyStopTime = 1, EarlyStopDistance = 100 };
            var m = Drive(s, 750, n => 0).Finish();
            Assert.That(m.StoppedEarly, Is.False);
            Assert.That(m.Steps, Is.EqualTo(750));
        }

        [Test]
        public void InvalidMeasurementGivesTheConfiguredFitness()
        {
            var s = new FitnessSettings { InvalidFitness = -5 };
            Assert.That(WalkingFitness.Of(new Measurement { Dx = 3, Invalid = true }, s), Is.EqualTo(-5f));
        }

        [Test]
        public void SameInputGivesTheSameMeasurement()
        {
            Func<Measurement> run = () => Drive(new FitnessSettings(), 750, n => Math.Sin(n) + n * 0.01,
                n => n % 7 == 0, n => n % 5 == 0, n => Math.Cos(n)).Finish();
            var a = run();
            var b = run();
            Assert.That(b.Dx, Is.EqualTo(a.Dx));
            Assert.That(b.Horizontal, Is.EqualTo(a.Horizontal));
            Assert.That(b.FallenSeconds, Is.EqualTo(a.FallenSeconds));
            Assert.That(b.AirborneSeconds, Is.EqualTo(a.AirborneSeconds));
        }
    }
}
