using System;
using System.Globalization;
using System.IO;

namespace Evo.Core.IO
{
    public static class RunDirectory
    {
        public static string Create(string root, string id, ulong seed, DateTime now)
        {
            string name = FormattableString.Invariant($"{id}_s{seed}_") +
                now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string path = Path.Combine(root, name);
            for (int suffix = 2; Directory.Exists(path) || File.Exists(path); suffix++)
                path = Path.Combine(root, FormattableString.Invariant($"{name}_{suffix}"));

            // shortcut: two processes starting in the same second could both get this path; ResultWriter's
            // CreateNew then makes the second one fail. Lock here if runs are ever launched in parallel.
            Directory.CreateDirectory(path);
            return path;
        }
    }
}
