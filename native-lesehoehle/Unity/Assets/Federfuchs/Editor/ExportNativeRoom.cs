using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Federfuchs.Native.Editor
{
    internal static class ExportNativeRoom
    {
        public static void ExportIosProject() => Export(BuildTargetGroup.iOS, BuildTarget.iOS, "Federfuchs-Xcode");
        public static void ExportLinuxTestPlayer() => Export(BuildTargetGroup.Standalone, BuildTarget.StandaloneLinux64, "Federfuchs.x86_64");

        private static void Export(BuildTargetGroup group, BuildTarget target, string outputName)
        {
            string outputRoot = Environment.GetEnvironmentVariable("FEDERFUCHS_UNITY_EXPORT");
            if (string.IsNullOrWhiteSpace(outputRoot) || !Path.IsPathRooted(outputRoot))
                throw new InvalidOperationException("Set an absolute FEDERFUCHS_UNITY_EXPORT folder.");
            var dest = Path.Combine(outputRoot, outputName);
            if (File.Exists(dest) || Directory.Exists(dest))
                throw new InvalidOperationException("Choose a fresh output directory instead of overwriting an earlier build.");
            if (!BuildPipeline.IsBuildTargetSupported(group, target))
                throw new InvalidOperationException("Required Unity build support module is not installed for " + target);
            if (EditorUserBuildSettings.activeBuildTarget != target)
                throw new InvalidOperationException("Open batch mode with the requested build target before exporting.");
            Directory.CreateDirectory(outputRoot);
            CaptureReferenceBuild.ConfigureURP();
            MakeReferenceRoom.Build();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Federfuchs/ReferenceFirst.unity" },
                locationPathName = dest,
                target = target,
                options = BuildOptions.StrictMode
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Native export did not succeed: " + report.summary.result);
            var expected = target == BuildTarget.iOS ? Path.Combine(dest, "Unity-iPhone.xcodeproj", "project.pbxproj") : dest;
            if (!File.Exists(expected))
                throw new InvalidOperationException("Native export is missing its expected artifact.");
            File.WriteAllLines(Path.Combine(outputRoot, "Export-" + target + ".txt"), new[]
            {
                "editor=" + Application.unityVersion,
                "target=" + target,
                "status=exported; not a device acceptance",
                target == BuildTarget.iOS ? "distribution=unsigned Xcode project; not an installed iPhone app" : "distribution=local test player"
            });
            Debug.Log("FEDERFUCHS_NATIVE_EXPORT_OK " + target);
        }
    }
}
