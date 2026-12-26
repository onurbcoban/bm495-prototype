using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Evo.Core.Fitness;
using Evo.Core.GA;
using Evo.Core.Genomes;
using Evo.Core.IO;

namespace Evo.Core.Config
{
    public static class ConfigLoader
    {
        private const int DefaultNnHidden = 16;

        public static ExperimentConfig Parse(string json)
        {
            var errors = new List<string>();
            var root = new JsonFields(JsonFields.ParseObject(json), "", errors, required: false);
            var config = new ExperimentConfig();
            GaSettings ga = config.Ga;

            if (!root.Has("id"))
                root.Error("id", "missing");
            root.Read("id", ref config.Id, v => Regex.IsMatch(v, @"^[A-Za-z0-9_-]+\z"),
                "may contain only ASCII letters, digits, '-' and '_'");
            root.Read("seed", ref config.Seed);
            AtLeastOne(root, "generations", ref config.Generations);
            AtLeastOne(root, "population_size", ref ga.PopulationSize);
            AtLeastOne(root, "tournament_size", ref ga.TournamentSize);
            root.Read("elite_count", ref ga.EliteCount, v => v >= 0, "must be at least 0");
            if (ga.EliteCount >= ga.PopulationSize)
                root.Error("elite_count", FormattableString.Invariant(
                    $"must be less than population_size ({ga.PopulationSize}), got {ga.EliteCount}"));
            root.Read("crossover", ref ga.Crossover);
            root.Read("freeze_body", ref ga.FreezeBody);
            ReadController(root, config);
            root.Read("start_from_reference", ref config.StartFromReference);
            if (config.StartFromReference && config.Controller != ControllerKind.Sine)
                root.Error("start_from_reference", "only allowed when controller is \"sine\"");

            JsonFields mutation = root.Object("mutation");
            ReadMutation(mutation.Object("body"), ga.Body);
            ReadMutation(mutation.Object("controller"), ga.Controller);

            ReadFitness(root, config.Fitness);
            ReadSim(root.Object("sim"), config.Sim);
            CheckTimes(root, config);

            root.ReportUnknown();
            if (errors.Count > 0)
                throw new ArgumentException(string.Join("\n", errors));
            return config;
        }

        private static void ReadController(JsonFields root, ExperimentConfig config)
        {
            string controller = "sine";
            root.Read("controller", ref controller, v => v == "sine" || v == "nn", "must be \"sine\" or \"nn\"");
            if (controller == "nn")
            {
                config.Controller = ControllerKind.NeuralNet;
                config.NnHidden = DefaultNnHidden;
                AtLeastOne(root, "nn_hidden", ref config.NnHidden);
            }
            else if (root.Has("nn_hidden"))
            {
                int ignored = 0;
                root.Read("nn_hidden", ref ignored);
                root.Error("nn_hidden", "only allowed when controller is \"nn\"");
            }
        }

        private static void ReadMutation(JsonFields fields, MutationSettings settings)
        {
            fields.Read("rate", ref settings.Rate, v => v >= 0 && v <= 1, "must be between 0 and 1");
            NonNegative(fields, "sigma", ref settings.Sigma);
        }

        private static void ReadFitness(JsonFields root, FitnessSettings settings)
        {
            JsonFields fitness = root.Object("fitness");
            string type = "walking";
            fitness.Read("type", ref type, v => v == "walking", "must be \"walking\"");
            Positive(fitness, "duration", ref settings.Duration);
            Positive(fitness, "warmup", ref settings.Warmup);
            NonNegative(fitness, "w_fallen", ref settings.FallenWeight);
            NonNegative(fitness, "w_airborne", ref settings.AirborneWeight);
            NonNegative(fitness, "w_torso", ref settings.TorsoWeight);
            NonNegative(fitness, "w_slip", ref settings.SlipWeight);

            JsonFields earlyStop = root.Object("early_stop");
            earlyStop.Read("enabled", ref settings.EarlyStop);
            Positive(earlyStop, "time", ref settings.EarlyStopTime);
            NonNegative(earlyStop, "min_distance", ref settings.EarlyStopDistance);
        }

        private static void ReadSim(JsonFields fields, SimSettings settings)
        {
            string placement = "lanes";
            fields.Read("placement", ref placement, v => v == "lanes" || v == "scenes", "must be \"lanes\" or \"scenes\"");
            settings.Placement = placement == "scenes" ? Placement.Scenes : Placement.Lanes;
            AtLeastOne(fields, "group_size", ref settings.GroupSize);
            NonNegative(fields, "lane_spacing", ref settings.LaneSpacing);
            Positive(fields, "stiffness", ref settings.Stiffness);
            NonNegative(fields, "damping", ref settings.Damping);
            Positive(fields, "force_limit", ref settings.ForceLimit);
            Positive(fields, "time_step", ref settings.TimeStep);
            fields.Read("solver_iterations", ref settings.SolverIterations, v => v >= 1 && v <= 255,
                "must be between 1 and 255");
        }

        private static void CheckTimes(JsonFields root, ExperimentConfig config)
        {
            FitnessSettings fitness = config.Fitness;
            // Times are compared as step counts: different seconds can fall on the same step and measure nothing.
            double dt = config.Sim.TimeStep;
            double duration = FitnessTracker.StepCount(fitness.Duration, dt);
            double warmup = FitnessTracker.StepCount(fitness.Warmup, dt);
            if (warmup >= duration)
                root.Error("fitness.warmup", "must be less than fitness.duration");
            if (config.Sim.TimeStep > fitness.Warmup)
                root.Error("sim.time_step", "must not exceed fitness.warmup");
            if (fitness.EarlyStop && (FitnessTracker.StepCount(fitness.EarlyStopTime, dt) <= warmup
                || fitness.EarlyStopTime >= fitness.Duration))
                root.Error("early_stop.time", "must be between fitness.warmup and fitness.duration (both exclusive)");
            if (duration > int.MaxValue)
                root.Error("sim.time_step", "gives more steps in fitness.duration than can be counted");
            // Otherwise the penalties could push a valid individual below an invalid one.
            double limit = -(double)fitness.InvalidFitness;
            // Metres of slip a second with every part grounded and at the speed limit; the spin of a part is ignored.
            double maxSlipSpeed = QuadrupedTemplate.PartCount * config.Sim.MaxSpeed;
            double penalty = fitness.FallenWeight + fitness.AirborneWeight + fitness.TorsoWeight
                + fitness.SlipWeight * maxSlipSpeed;
            if (penalty * fitness.Duration >= limit)
                root.Error("fitness", FormattableString.Invariant(
                    $"(w_fallen + w_airborne + w_torso + w_slip * {maxSlipSpeed}) * duration must be less than {limit}"));
        }

        private static void AtLeastOne(JsonFields fields, string name, ref int target) =>
            fields.Read(name, ref target, v => v >= 1, "must be at least 1");

        private static void Positive(JsonFields fields, string name, ref double target) =>
            fields.Read(name, ref target, v => v > 0, "must be greater than 0");

        private static void NonNegative(JsonFields fields, string name, ref double target) =>
            fields.Read(name, ref target, v => v >= 0, "must be at least 0");
    }
}
