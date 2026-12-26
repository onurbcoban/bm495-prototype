using System;
using Evo.Core.Fitness;
using Evo.Core.Genomes;
using NUnit.Framework;

namespace Evo.Core.Tests
{
    public class FitnessTests
    {
        private const double Dt = 0.02;
        private const double Fallen = Math.PI / 2;

        [Test]
        public void Steady_walker_is_measured_from_end_of_warmup()
        {
            Measurement m = Run(new FitnessSettings(), n => 0.5 * n * Dt);

            Assert.AreEqual(750, m.Steps);
            Assert.AreEqual(6.5, m.Dx, 1e-9);
            Assert.AreEqual(6.5, m.Horizontal, 1e-9);
            Assert.IsFalse(m.StoppedEarly);
            Assert.AreEqual(6.5f, WalkingFitness.Of(m, new FitnessSettings()), 1e-5f);
        }

        [Test]
        public void Falls_and_air_time_during_warmup_are_ignored()
        {
            Measurement m = Run(new FitnessSettings(), n => 0.5 * n * Dt,
                tilt: n => n <= 100 ? Fallen : 0, airborne: n => n <= 100);

            Assert.AreEqual(0, m.FallenSeconds);
            Assert.AreEqual(0, m.AirborneSeconds);
        }

        [Test]
        public void Fallen_after_second_seven_counts_eight_seconds()
        {
            Measurement m = Run(new FitnessSettings(), n => 0.5 * n * Dt, tilt: n => n > 350 ? Fallen : 0);

            Assert.AreEqual(8, m.FallenSeconds, 1e-9);
            Assert.AreEqual(2.5f, WalkingFitness.Of(m, new FitnessSettings()), 1e-5f);
        }

        [Test]
        public void Tilt_exactly_at_the_limit_is_not_fallen()
        {
            Measurement m = Run(new FitnessSettings(), n => 0.5 * n * Dt, tilt: n => Math.PI / 3);

            Assert.AreEqual(0, m.FallenSeconds);
        }

        [Test]
        public void Walking_backwards_is_negative_but_horizontal_is_positive()
        {
            Measurement m = Run(new FitnessSettings { EarlyStop = false }, n => -0.5 * n * Dt);

            Assert.AreEqual(-6.5, m.Dx, 1e-9);
            Assert.AreEqual(6.5, m.Horizontal, 1e-9);
            Assert.AreEqual(-6.5f, WalkingFitness.Of(m, new FitnessSettings()), 1e-5f);
        }

        [Test]
        public void Horizontal_includes_the_z_axis()
        {
            var tracker = new FitnessTracker(new FitnessSettings(), Dt);
            for (int n = 1; n <= 750; n++)
                tracker.Step(n <= 100 ? 0 : 3, n <= 100 ? 0 : 4, 0, false);
            Measurement m = tracker.Finish();

            Assert.AreEqual(3, m.Dx, 1e-9);
            Assert.AreEqual(5, m.Horizontal, 1e-9);
        }

        [Test]
        public void Motionless_upright_creature_stops_at_step_250_with_zero()
        {
            Measurement m = Run(new FitnessSettings(), n => 0);

            Assert.IsTrue(m.StoppedEarly);
            Assert.AreEqual(250, m.Steps);
            Assert.AreEqual(0, m.FallenSeconds);
            Assert.AreEqual(0f, WalkingFitness.Of(m, new FitnessSettings()));
        }

        [Test]
        public void Creature_past_the_early_stop_distance_keeps_running()
        {
            Measurement m = Run(new FitnessSettings(), n => n < 200 ? 0 : 0.11);

            Assert.IsFalse(m.StoppedEarly);
            Assert.AreEqual(750, m.Steps);
        }

        [Test]
        public void Disabled_early_stop_runs_all_steps()
        {
            Measurement m = Run(new FitnessSettings { EarlyStop = false }, n => 0);

            Assert.IsFalse(m.StoppedEarly);
            Assert.AreEqual(750, m.Steps);
        }

        [Test]
        public void Early_stopped_fallen_creature_is_charged_for_the_remaining_time()
        {
            Measurement m = Run(new FitnessSettings(), n => 0, tilt: n => n > 100 ? Fallen : 0);

            Assert.AreEqual(250, m.Steps);
            Assert.AreEqual(-6.5f, WalkingFitness.Of(m, new FitnessSettings()), 1e-5f);
        }

        [Test]
        public void Fallen_creature_that_moved_before_stopping_runs_to_the_end()
        {
            Measurement m = Run(new FitnessSettings(), n => n <= 100 ? 0 : Math.Min(0.2, (n - 100) * 0.01),
                tilt: n => n > 100 ? Fallen : 0);

            Assert.AreEqual(750, m.Steps);
            Assert.AreEqual(-6.3f, WalkingFitness.Of(m, new FitnessSettings()), 1e-5f);
        }

        [Test]
        public void Early_stopped_airborne_creature_is_charged_for_the_remaining_time()
        {
            Measurement m = Run(new FitnessSettings(), n => 0, airborne: n => n > 100);

            Assert.AreEqual(250, m.Steps);
            Assert.AreEqual(13, m.AirborneSeconds, 1e-9);
            Assert.AreEqual(0, m.FallenSeconds);
            Assert.AreEqual(-6.5f, WalkingFitness.Of(m, new FitnessSettings()), 1e-5f);
        }

        [Test]
        public void Float_step_size_does_not_shift_the_step_counts()
        {
            Measurement stopped = Run(new FitnessSettings(), n => 0, dt: 0.02f);
            Measurement full = Run(new FitnessSettings(), n => 0.5 * n * Dt, dt: 0.02f);

            Assert.AreEqual(250, stopped.Steps);
            Assert.AreEqual(750, full.Steps);
        }

        [TestCase(double.NaN, 0, 0)]
        [TestCase(0, double.PositiveInfinity, 0)]
        [TestCase(0, 0, double.NaN)]
        public void Non_finite_input_during_warmup_is_invalid(double x, double z, double tilt)
        {
            var tracker = new FitnessTracker(new FitnessSettings(), Dt);
            tracker.Step(0, 0, 0, false);
            tracker.Step(x, z, tilt, false);

            Assert.IsTrue(tracker.Done);
            Measurement m = tracker.Finish();
            Assert.IsTrue(m.Invalid);
            Assert.AreEqual(2, m.Steps);
            Assert.AreEqual(0, m.Dx);
            Assert.AreEqual(0, m.Horizontal);
            Assert.AreEqual(-1e6f, WalkingFitness.Of(m, new FitnessSettings()));
        }

        [Test]
        public void Displacement_overflowing_float_is_invalid()
        {
            Measurement m = Run(new FitnessSettings(), n => n <= 100 ? 0 : 1e39);

            Assert.IsTrue(m.Invalid);
            Assert.AreEqual(0, m.Dx);
            Assert.AreEqual(0, m.Horizontal);
        }

        [Test]
        public void Mark_invalid_is_permanent_even_after_done()
        {
            var tracker = new FitnessTracker(new FitnessSettings(), Dt);
            for (int n = 1; n <= 750; n++)
                tracker.Step(0.5 * n * Dt, 0, 0, false);
            tracker.MarkInvalid();
            Measurement m = tracker.Finish();

            Assert.IsTrue(m.Invalid);
            Assert.AreEqual(0, m.Dx);
            Assert.AreEqual(750, m.Steps);
            Assert.AreEqual(-1e6f, WalkingFitness.Of(m, new FitnessSettings()));
        }

        [Test]
        public void Steps_after_done_change_nothing()
        {
            var tracker = new FitnessTracker(new FitnessSettings(), Dt);
            for (int n = 1; n <= 250; n++)
                tracker.Step(0, 0, 0, false);
            Assert.IsTrue(tracker.Done);
            tracker.Step(9, 9, Fallen, true);
            tracker.Step(double.NaN, 0, 0, false);
            Measurement m = tracker.Finish();

            Assert.IsFalse(m.Invalid);
            Assert.AreEqual(250, m.Steps);
            Assert.AreEqual(0, m.Dx);
            Assert.AreEqual(0, m.FallenSeconds);
            Assert.AreEqual(0, m.AirborneSeconds);
        }

        [Test]
        public void Finish_before_done_throws()
        {
            var tracker = new FitnessTracker(new FitnessSettings(), Dt);
            tracker.Step(0, 0, 0, false);

            Assert.IsFalse(tracker.Done);
            Assert.Throws<InvalidOperationException>(() => tracker.Finish());
        }

        // 10 steps of 0.1 s, warmup ends at step 2, so steps 3 to 10 are measured.
        private static FitnessSettings Short(bool earlyStop = false) => new FitnessSettings
        {
            Duration = 1, Warmup = 0.2, EarlyStop = earlyStop, EarlyStopTime = 0.5
        };

        // feet: height of each leg's lower part at step n; null keeps every foot well above the ground.
        private static Measurement RunShort(FitnessSettings settings, Func<int, double> slip = null,
            Func<int, float> torso = null, Func<int, int, float> feet = null)
        {
            var tracker = new FitnessTracker(settings, 0.1);
            var heights = new float[QuadrupedTemplate.PartCount];
            for (int n = 1; !tracker.Done; n++)
            {
                for (int i = 0; i < heights.Length; i++)
                    heights[i] = 0.1f;
                heights[0] = torso?.Invoke(n) ?? 0.1f;
                for (int leg = 0; leg < QuadrupedTemplate.LegCount; leg++)
                    heights[QuadrupedTemplate.LowerPart(leg)] = feet?.Invoke(leg, n) ?? 0.1f;
                tracker.Step(0, 0, 0, false, slip?.Invoke(n) ?? 0, heights);
            }
            return tracker.Finish();
        }

        [Test]
        public void Slip_is_summed_over_the_measured_steps_only()
        {
            Assert.AreEqual(1.6, RunShort(Short(), slip: n => 2).Slip, 1e-9);
            Assert.AreEqual(0, RunShort(Short(), slip: n => n <= 2 ? 2 : 0).Slip);
        }

        [Test]
        public void Torso_is_grounded_below_five_millimetres()
        {
            Assert.AreEqual(0.3, RunShort(Short(), torso: n => n <= 5 ? 0.0049f : 0.0051f).TorsoSeconds, 1e-9);
            Assert.AreEqual(0, RunShort(Short(), torso: n => 0.005f).TorsoSeconds);
        }

        [Test]
        public void Torso_contact_and_slip_are_penalised_by_their_weights()
        {
            var m = new Measurement { Dx = 1, TorsoSeconds = 0.3, Slip = 1.6 };
            var weighted = new FitnessSettings { TorsoWeight = 0.5, SlipWeight = 0.25 };

            Assert.AreEqual(0.45f, WalkingFitness.Of(m, weighted), 1e-6f);
        }

        [Test]
        public void Zero_weights_give_the_same_float_as_the_old_formula()
        {
            var m = new Measurement
            {
                Dx = 5.8123456789, FallenSeconds = 0.14, AirborneSeconds = 0.06, TorsoSeconds = 12.9, Slip = 7.3
            };

            Assert.AreEqual((float)(m.Dx - 0.5 * m.FallenSeconds - 0.5 * m.AirborneSeconds),
                WalkingFitness.Of(m, new FitnessSettings()));
        }

        [Test]
        public void Early_stop_extends_slip_and_torso_contact_to_the_end()
        {
            Measurement down = RunShort(Short(true), slip: n => 1, torso: n => 0);
            Measurement up = RunShort(Short(true), slip: n => 1, torso: n => n < 5 ? 0 : 0.1f);

            Assert.IsTrue(down.StoppedEarly);
            Assert.AreEqual(0.8, down.Slip, 1e-9);
            Assert.AreEqual(0.8, down.TorsoSeconds, 1e-9);
            Assert.AreEqual(0.2, up.TorsoSeconds, 1e-9);
        }

        // Leg 0 follows the given heights from step 1 (the last one repeats); the other feet stay down.
        private static int Steps0(params float[] path) =>
            RunShort(Short(), feet: (leg, n) => leg == 0 ? path[Math.Min(n, path.Length) - 1] : 0).FootSteps[0];

        [Test]
        public void Foot_step_needs_a_lift_of_one_centimetre_and_a_landing()
        {
            Assert.AreEqual(1, Steps0(0, 0, 0.02f, 0));
            Assert.AreEqual(0, Steps0(0, 0, 0.0099f, 0));
            Assert.AreEqual(1, Steps0(0, 0, 0.01f, 0));
            Assert.AreEqual(0, Steps0(0, 0, 0.02f), "still in the air at the end");
        }

        [Test]
        public void Foot_in_the_air_when_warmup_ends_is_not_counted_until_it_has_landed()
        {
            Assert.AreEqual(0, Steps0(0, 0.02f, 0.02f, 0));
            Assert.AreEqual(1, Steps0(0, 0.02f, 0.02f, 0, 0.02f, 0));
        }

        [Test]
        public void Foot_step_without_another_foot_on_the_ground_does_not_count()
        {
            // All four feet rise at step 4; the torso being down is no support.
            Measurement m = RunShort(Short(), torso: n => 0,
                feet: (leg, n) => n == 4 || (leg == 0 && (n == 3 || n == 5)) ? 0.02f : 0);

            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0 }, m.FootSteps);
        }

        [Test]
        public void Each_leg_counts_its_own_steps()
        {
            Measurement m = RunShort(Short(), feet: (leg, n) =>
                (leg == 1 && (n == 3 || n == 5)) || (leg == 3 && n == 7) ? 0.02f : 0);

            CollectionAssert.AreEqual(new[] { 0, 2, 0, 1 }, m.FootSteps);
        }

        [Test]
        public void Non_finite_slip_speed_is_invalid()
        {
            Assert.IsTrue(RunShort(Short(), slip: n => n == 4 ? double.NaN : 0).Invalid);
        }

        [Test]
        public void Four_argument_step_leaves_the_new_measures_at_zero()
        {
            Measurement m = Run(new FitnessSettings(), n => 0.5 * n * Dt);

            Assert.AreEqual(0, m.TorsoSeconds);
            Assert.AreEqual(0, m.Slip);
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0 }, m.FootSteps);
        }

        private static Measurement Run(FitnessSettings settings, Func<int, double> x,
            Func<int, double> tilt = null, Func<int, bool> airborne = null, double dt = Dt)
        {
            var tracker = new FitnessTracker(settings, dt);
            for (int n = 1; !tracker.Done; n++)
                tracker.Step(x(n), 0, tilt?.Invoke(n) ?? 0, airborne?.Invoke(n) ?? false);
            return tracker.Finish();
        }
    }
}
