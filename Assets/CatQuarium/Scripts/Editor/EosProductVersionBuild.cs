using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CatQuarium.Editor
{
    /// <summary>
    /// Gives the EOS product config the game's version when it has none. EOS refuses to start without one, and the
    /// EOS Configuration window can leave it empty.
    /// </summary>
    public class EosProductVersionBuild : IPreprocessBuildWithReport
    {
        private const string ConfigPath = "Assets/StreamingAssets/EOS/eos_product_config.json";

        // An empty version only; the rest of the file, ids and secret included, is left as written.
        private static readonly Regex EmptyVersion = new Regex("(\"ProductVersion\"\\s*:\\s*)(null|\"\\s*\")");

        // Before the EOS plugin's own build steps, which read the config.
        public int callbackOrder => -100;

        public void OnPreprocessBuild(BuildReport report)
        {
            BuildTarget target = report.summary.platform;
            if (target != BuildTarget.StandaloneWindows64 && target != BuildTarget.StandaloneLinux64) return;
            // Without a config the game reports online play as not set up.
            if (!File.Exists(ConfigPath)) return;

            string text = File.ReadAllText(ConfigPath);
            if (!EmptyVersion.IsMatch(text)) return;

            string version = PlayerSettings.bundleVersion;
            File.WriteAllText(ConfigPath, EmptyVersion.Replace(text, $"$1\"{version}\"", 1));
            AssetDatabase.ImportAsset(ConfigPath);
            Debug.Log($"The EOS product config had no version, so it now has the game's version, {version}.");
        }
    }
}
