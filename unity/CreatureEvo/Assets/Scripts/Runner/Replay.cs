using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Evo.Core.Config;
using Evo.Core.Fitness;
using Evo.Core.Genomes;
using Evo.Core.IO;
using Evo.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evo.Runner
{
    public static class Replay
    {
        // Play mode or a player only. Writes frame_0000.png, frame_0001.png ... and returns the fitness.
        public static float Run(string genomeJson, string configJson, string framesDirectory)
        {
            ExperimentConfig config = ConfigLoader.Parse(configJson);
            Genome genome = GenomeFile.FromJson(genomeJson, out float recorded);
            if (Directory.Exists(framesDirectory) && Directory.EnumerateFileSystemEntries(framesDirectory).Any())
                throw new IOException("The frames directory is not empty: " + framesDirectory);
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException("Frames cannot be drawn with -nographics.");
            Directory.CreateDirectory(framesDirectory);

            Measurement measurement;
            using (var recorder = new FrameRecorder(config.Sim, framesDirectory))
            using (var evaluator = new Evaluator(config.Sim, config.Fitness))
                measurement = evaluator.Evaluate(new[] { genome }, recorder.AfterStep)[0];

            float fitness = WalkingFitness.Of(measurement, config.Fitness);
            // The same code and input give the same bits, so any difference means the replay shows something else.
            if (fitness != recorded)
                throw new InvalidOperationException("The replay does not match the recording: recorded fitness "
                    + recorded.ToString("R", CultureInfo.InvariantCulture) + ", replayed fitness "
                    + fitness.ToString("R", CultureInfo.InvariantCulture));
            return fitness;
        }
    }
}
