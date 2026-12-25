using System;
using System.IO;
using UnityEngine;

namespace Evo.Runner
{
    public static class Cli
    {
        private const string Usage = "Usage: -config <file> -out <directory>";

        // args: the process's command line. Returns the exit code: 0 when the experiment finished, 1 on any error.
        public static int Run(string[] args)
        {
            try
            {
                string config = Value(args, "-config");
                string output = Value(args, "-out");
                string directory = ExperimentRunner.Run(File.ReadAllText(config), output);
                Debug.Log("Experiment written to " + directory);
                return 0;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return 1;
            }
        }

        // Unity's own arguments share the command line, so anything not asked for is skipped.
        private static string Value(string[] args, string name)
        {
            int i = Array.IndexOf(args, name);
            if (i < 0 || i + 1 >= args.Length || args[i + 1].StartsWith("-", StringComparison.Ordinal))
                throw new ArgumentException("Missing value for " + name + ". " + Usage);
            return args[i + 1];
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Start()
        {
            // Play mode tests also trigger this; only a built player runs the command line.
            if (Application.isEditor)
                return;

            Physics.simulationMode = SimulationMode.Script;
            Application.Quit(Run(Environment.GetCommandLineArgs()));
        }
    }
}
