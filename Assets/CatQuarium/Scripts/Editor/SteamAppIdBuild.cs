using System.IO;
using CatQuarium.Core.Net;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CatQuarium.Editor
{
    /// <summary>
    /// Writes steam_appid.txt beside a development build, so it can start Steam without being launched by Steam.
    /// Release builds go out through Steam and must not carry the file.
    /// </summary>
    public class SteamAppIdBuild : IPostprocessBuildWithReport
    {
        private const string FileName = "steam_appid.txt";

        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            BuildTarget target = report.summary.platform;
            if (target != BuildTarget.StandaloneWindows64 && target != BuildTarget.StandaloneLinux64) return;

            string folder = Path.GetDirectoryName(report.summary.outputPath);
            string file = Path.Combine(folder ?? string.Empty, FileName);
            if ((report.summary.options & BuildOptions.Development) == 0)
            {
                File.Delete(file);
                return;
            }

            string[] found = AssetDatabase.FindAssets($"t:{nameof(CoopSO)}");
            if (found.Length != 1)
            {
                Debug.LogError($"Expected one {nameof(CoopSO)} for the Steam app id, found {found.Length}.");
                return;
            }

            CoopSO config = AssetDatabase.LoadAssetAtPath<CoopSO>(AssetDatabase.GUIDToAssetPath(found[0]));
            File.WriteAllText(file, config.SteamAppId.ToString());
        }
    }
}
