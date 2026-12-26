using System;
using System.Collections.Generic;
using Evo.Core.Fitness;
using Evo.Core.Genomes;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    // Expected values are derived by hand from faz-08a1-denetim-sartnamesi.md, section 1.
    public class AuditPhase8a1MeasureTests
    {
        private const double Dt = 0.02;
        private const int WarmupSteps = 10, TotalSteps = 50;    // the Short() settings
        private const float Down = 0f, Up = 0.05f;

        private static FitnessSettings Short() =>
            new FitnessSettings { Duration = 1, Warmup = 0.2, EarlyStop = false };

        // Steps are numbered from 1; steps 11..50 are measured with Short().
        private static Measurement Run(FitnessSettings settings, Func<int, float[]> heights,
            Func<int, double> slip = null, Func<int, double> x = null)
        {
            var tracker = new FitnessTracker(settings, Dt);
            for (int i = 1; !tracker.Done; i++)
            {
                Assert.That(i, Is.LessThan(5000), "the tracker never finished");
                tracker.Step(x?.Invoke(i) ?? 0, 0, 0, false, slip?.Invoke(i) ?? 0, heights?.Invoke(i));
            }
            return tracker.Finish();
        }

        private static float[] Heights(float torso, params float[] feet)
        {
            var heights = new float[QuadrupedTemplate.PartCount];
            for (int i = 0; i < heights.Length; i++)
                heights[i] = 1f;
            heights[0] = torso;
            for (int leg = 0; leg < feet.Length; leg++)
                heights[QuadrupedTemplate.LowerPart(leg)] = feet[leg];
            return heights;
        }

        // Foot 0 follows `foot`; the other three stay on the ground.
        private static int[] FootZero(Func<int, float> foot, FitnessSettings settings = null) =>
            Run(settings ?? Short(), i => Heights(1f, foot(i), Down, Down, Down)).FootSteps;

        [Test]
        public void Constants_HaveTheSpecifiedValues()
        {
            Assert.That(QuadrupedTemplate.GroundedHeight, Is.EqualTo(0.005f));
            Assert.That(QuadrupedTemplate.StepHeight, Is.EqualTo(0.01f));
            Assert.That(QuadrupedTemplate.ContactHeight, Is.EqualTo(0.02f));
        }

        [TestCase(0f, 40)]
        [TestCase(-0.1f, 40)]
        [TestCase(0.00499f, 40)]
        [TestCase(0.005f, 0)]
        [TestCase(0.0051f, 0)]
        public void TorsoSeconds_CountsOnlyStrictlyBelowTheGroundedHeight(float height, int steps)
        {
            Measurement m = Run(Short(), i => Heights(height, Down, Down, Down, Down));
            Assert.That(m.TorsoSeconds, Is.EqualTo(steps * Dt).Within(1e-9));
        }

        [TestCase(WarmupSteps, 0)]
        [TestCase(WarmupSteps + 1, 1)]
        [TestCase(TotalSteps, 1)]
        public void TorsoSeconds_StartsAfterTheLastWarmupStep(int touchedStep, int steps)
        {
            Measurement m = Run(Short(), i => Heights(i == touchedStep ? Down : 1f, Down, Down, Down, Down));
            Assert.That(m.TorsoSeconds, Is.EqualTo(steps * Dt).Within(1e-9));
        }

        [Test]
        public void TorsoSeconds_IgnoresOtherPartsOnTheGround()
        {
            var heights = new float[QuadrupedTemplate.PartCount];
            heights[0] = 1f;
            Assert.That(Run(Short(), i => heights).TorsoSeconds, Is.Zero);
        }

        [Test]
        public void Slip_IsTheSpeedTimesTheStepOverMeasuredStepsOnly()
        {
            // Warm-up 100 m/s is ignored; 40 measured steps with speeds 11..50 sum to 1220.
            Measurement m = Run(Short(), null, i => i <= WarmupSteps ? 100 : i);
            Assert.That(m.Slip, Is.EqualTo(1220 * Dt).Within(1e-9));
        }

        [TestCase(double.NaN, 5)]
        [TestCase(double.NaN, 30)]
        [TestCase(double.PositiveInfinity, 30)]
        [TestCase(double.NegativeInfinity, 30)]
        public void NonFiniteSlipSpeed_InvalidatesTheIndividual(double speed, int step)
        {
            FitnessSettings settings = Short();
            Measurement m = Run(settings, null, i => i == step ? speed : 0);
            Assert.That(m.Invalid, Is.True);
            Assert.That(WalkingFitness.Of(m, settings), Is.EqualTo(-1e6f));
        }

        [Test]
        public void HeightsNotMeasured_LeaveTheNewMeasuresAtZero()
        {
            Measurement m = Run(Short(), null);
            Assert.That(m.TorsoSeconds, Is.Zero);
            Assert.That(m.Slip, Is.Zero);
            Assert.That(m.FootSteps, Is.EqualTo(new[] { 0, 0, 0, 0 }));
        }

        [TestCase(0.01f, 1)]
        [TestCase(0.00999f, 0)]
        [TestCase(0.005f, 0)]
        public void FootStep_NeedsTheStepHeightInclusive(float peak, int expected)
        {
            Assert.That(FootZero(i => i >= 20 && i < 25 ? (i == 22 ? peak : 0.006f) : Down),
                Is.EqualTo(new[] { expected, 0, 0, 0 }));
        }

        [Test]
        public void FootStep_OfASingleAirborneStepCounts()
        {
            Assert.That(FootZero(i => i == 20 ? Up : Down)[0], Is.EqualTo(1));
        }

        [Test]
        public void FootStep_ExactlyAtTheGroundedHeightIsNotATouchdown()
        {
            // 0.005 is not below 0.005, so the foot stays in the air at step 22: one step, not two.
            Assert.That(FootZero(i => i == 22 ? 0.005f : i >= 20 && i < 25 ? Up : Down)[0], Is.EqualTo(1));
        }

        [Test]
        public void FootStep_LeavingOnTheFirstMeasuredStepCounts()
        {
            Assert.That(FootZero(i => i == WarmupSteps + 1 ? Up : Down)[0], Is.EqualTo(1));
        }

        [Test]
        public void FootStep_InTheAirAtTheEndOfWarmup_SkipsOnlyTheFirstTouchdown()
        {
            Assert.That(FootZero(i => i >= 5 && i < 15 || i >= 20 && i < 25 ? Up : Down)[0], Is.EqualTo(1));
        }

        [Test]
        public void FootStep_FinishedDuringWarmup_IsNotCounted()
        {
            Assert.That(FootZero(i => i >= 3 && i < 7 ? Up : Down)[0], Is.Zero);
        }

        [Test]
        public void FootStep_LandingOnTheLastStepCounts_InTheAirAtTheEndDoesNot()
        {
            Assert.That(FootZero(i => i >= 45 && i < TotalSteps ? Up : Down)[0], Is.EqualTo(1));
            Assert.That(FootZero(i => i >= 45 ? Up : Down)[0], Is.Zero);
        }

        [Test]
        public void FootStep_WithoutWarmup_NeedsTheFootToLeaveTheGroundFirst()
        {
            FitnessSettings settings = Short();
            settings.Warmup = 0;
            Assert.That(FootZero(i => i < 10 ? Up : Down, settings)[0], Is.Zero);
            Assert.That(FootZero(i => i >= 2 && i < 10 ? Up : Down, settings)[0], Is.EqualTo(1));
        }

        [Test]
        public void FootStep_WithoutAnotherFootOnTheGroundAtOneStep_IsNotCounted()
        {
            // All feet are up at step 22; foot 0 swings 20..24 and again, supported, 30..34.
            Measurement m = Run(Short(), i =>
            {
                float others = i == 22 ? Up : Down;
                return Heights(1f, i >= 20 && i < 25 || i >= 30 && i < 35 ? Up : Down, others, others, others);
            });
            Assert.That(m.FootSteps, Is.EqualTo(new[] { 1, 0, 0, 0 }));
        }

        [Test]
        public void FootStep_SupportOnlyMattersWhileTheFootIsInTheAir()
        {
            // At steps 19 and 25 foot 0 is the only foot on the ground; each other foot is in the air exactly then,
            // supported by foot 0, so all of them make two steps.
            Measurement m = Run(Short(), i =>
            {
                float others = i == 19 || i == 25 ? Up : Down;
                return Heights(1f, i >= 20 && i < 25 ? Up : Down, others, others, others);
            });
            Assert.That(m.FootSteps, Is.EqualTo(new[] { 1, 2, 2, 2 }));
        }

        [Test]
        public void FootStep_SupportMayPassBetweenFeet()
        {
            // Foot 0 swings 20..29. Foot 1 supports 20..24, foot 2 supports 25..29, foot 3 is up throughout.
            Measurement m = Run(Short(), i => i < 20 || i >= 30
                ? Heights(1f, Down, Down, Down, Down)
                : Heights(1f, Up, i < 25 ? Down : Up, i < 25 ? Up : Down, Up));
            Assert.That(m.FootSteps, Is.EqualTo(new[] { 1, 1, 1, 1 }));
        }

        [Test]
        public void FootStep_TorsoAndUpperLegsDoNotSupport()
        {
            Measurement m = Run(Short(), i =>
            {
                float feet = i >= 20 && i < 25 ? Up : Down;
                float[] heights = Heights(Down, feet, feet, feet, feet);
                for (int leg = 0; leg < 4; leg++)
                    heights[QuadrupedTemplate.UpperPart(leg)] = Down;
                return heights;
            });
            Assert.That(m.FootSteps, Is.EqualTo(new[] { 0, 0, 0, 0 }));
        }

        [Test]
        public void FootStep_SupportNeedsTheGroundedHeight_NotTheContactHeight()
        {
            Measurement m = Run(Short(), i => i >= 20 && i < 25
                ? Heights(1f, Up, 0.005f, 0.005f, 0.005f)
                : Heights(1f, Down, Down, Down, Down));
            Assert.That(m.FootSteps[0], Is.Zero);
        }

        [Test]
        public void FootSteps_MatchAnIndependentCountOnRandomSequences()
        {
            float[] levels = { 0f, 0.0049f, 0.005f, 0.0075f, 0.00999f, 0.01f, 0.03f };
            var random = new Random(8101);
            int counted = 0;
            for (int trial = 0; trial < 400; trial++)
            {
                int warmup = trial % 4 == 0 ? 0 : WarmupSteps;
                var feet = new float[TotalSteps + 1][];
                for (int i = 1; i <= TotalSteps; i++)
                {
                    feet[i] = new float[4];
                    for (int leg = 0; leg < 4; leg++)
                        feet[i][leg] = i > 1 && random.Next(3) > 0 ? feet[i - 1][leg] : levels[random.Next(levels.Length)];
                }
                FitnessSettings settings = Short();
                settings.Warmup = warmup * Dt;
                int[] expected = CountSteps(feet, warmup);
                Assert.That(Run(settings, i => Heights(1f, feet[i])).FootSteps, Is.EqualTo(expected), "trial " + trial);
                foreach (int n in expected)
                    counted += n;
            }
            Assert.That(counted, Is.GreaterThan(500), "the sequences hold too few steps to test anything");
        }

        // Works on whole airborne intervals instead of a running state.
        private static int[] CountSteps(float[][] feet, int warmup)
        {
            var result = new int[4];
            for (int leg = 0; leg < 4; leg++)
                for (int start = warmup + 1; start <= TotalSteps; start++)
                {
                    if (start == 1 || feet[start - 1][leg] >= 0.005f || feet[start][leg] < 0.005f)
                        continue;
                    int end = start;
                    bool high = false, supported = true;
                    for (; end <= TotalSteps && feet[end][leg] >= 0.005f; end++)
                    {
                        high |= feet[end][leg] >= 0.01f;
                        bool support = false;
                        for (int other = 0; other < 4; other++)
                            support |= other != leg && feet[end][other] < 0.005f;
                        supported &= support;
                    }
                    if (end <= TotalSteps && high && supported)
                        result[leg]++;
                }
            return result;
        }

        // Defaults: 750 steps, 100 of them warm-up. Standing still stops at 5 s = step 250, so 150 steps are
        // measured and 500 remain.
        [Test]
        public void EarlyStop_ExtendsTorsoSecondsOnlyWhenTheTorsoIsDownAtTheStop()
        {
            Measurement down = Run(new FitnessSettings(), i => Heights(i > 240 ? Down : 1f, Down, Down, Down, Down));
            Assert.That(down.StoppedEarly, Is.True);
            Assert.That(down.Steps, Is.EqualTo(250));
            Assert.That(down.TorsoSeconds, Is.EqualTo((10 + 500) * Dt).Within(1e-9));

            Measurement up = Run(new FitnessSettings(), i => Heights(i > 200 && i < 250 ? Down : 1f, Down, Down, Down, Down));
            Assert.That(up.StoppedEarly, Is.True);
            Assert.That(up.TorsoSeconds, Is.EqualTo(49 * Dt).Within(1e-9));
        }

        [Test]
        public void EarlyStop_ExtendsSlipAtTheMeanSpeed()
        {
            // 50 measured steps at 2 m/s are 2 m in 150 steps; the mean speed over 650 steps gives 2 * 650 / 150.
            Measurement m = Run(new FitnessSettings(), null, i => i <= 100 ? 7 : i <= 150 ? 2 : 0);
            Assert.That(m.StoppedEarly, Is.True);
            Assert.That(m.Slip, Is.EqualTo(2 * 650 / 150.0).Within(1e-9));
        }

        [Test]
        public void EarlyStop_DoesNotExtendFootSteps()
        {
            // One step ends before the stop, a second swing is still in the air at the stop.
            Measurement m = Run(new FitnessSettings(),
                i => Heights(1f, i >= 150 && i < 160 || i >= 245 ? Up : Down, Down, Down, Down));
            Assert.That(m.StoppedEarly, Is.True);
            Assert.That(m.FootSteps, Is.EqualTo(new[] { 1, 0, 0, 0 }));
        }

        [Test]
        public void NoEarlyStop_LeavesTheMeasuresAsCounted()
        {
            Measurement m = Run(new FitnessSettings(), i => Heights(Down, Down, Down, Down, Down), i => 1, i => i * Dt);
            Assert.That(m.StoppedEarly, Is.False);
            Assert.That(m.Steps, Is.EqualTo(750));
            Assert.That(m.TorsoSeconds, Is.EqualTo(13).Within(1e-9));
            Assert.That(m.Slip, Is.EqualTo(13).Within(1e-9));
        }

        [Test]
        public void NewArguments_DoNotChangeTheOldMeasures()
        {
            var random = new Random(8102);
            var plain = new FitnessTracker(new FitnessSettings(), Dt);
            var full = new FitnessTracker(new FitnessSettings(), Dt);
            double x = 0;
            while (!plain.Done)
            {
                Assert.That(full.Done, Is.False);
                x += random.NextDouble() * 0.02;
                double z = random.NextDouble(), tilt = random.NextDouble() * 2;
                bool airborne = random.Next(2) == 0;
                plain.Step(x, z, tilt, airborne);
                full.Step(x, z, tilt, airborne, random.NextDouble(), Heights(Down, Up, Down, Up, Down));
            }
            Assert.That(full.Done, Is.True);
            Measurement a = plain.Finish(), b = full.Finish();
            Assert.That(new[] { b.Dx, b.Horizontal, b.FallenSeconds, b.AirborneSeconds, b.Steps },
                Is.EqualTo(new[] { a.Dx, a.Horizontal, a.FallenSeconds, a.AirborneSeconds, a.Steps }));
            Assert.That(b.Invalid || b.StoppedEarly, Is.False);
        }
    }
}
