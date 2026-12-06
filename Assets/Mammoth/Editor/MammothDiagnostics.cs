using System.IO;
using UnityEngine;

namespace Mammoth.EditorTools
{
    /// <summary>Generated test output stays inside this project, never in a developer workspace.</summary>
    public static class MammothDiagnostics
    {
        public static string PathFor(string relativePath)
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "MammothDiagnostics"));
            string path = Path.GetFullPath(Path.Combine(root, relativePath));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            return path;
        }
    }
}
