using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Runner.EditorTools
{
    public static class Builds
    {
        [MenuItem("Runner/Build Android APK")]
        public static void Android()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            Build(BuildTarget.Android, "Builds/Android/SunsetRunner.apk");
        }

        [MenuItem("Runner/Build WebGL")]
        public static void WebGL()
        {
            // GitHub Pages and itch.io serve this without any header configuration.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            Build(BuildTarget.WebGL, "Builds/WebGL");
        }

        private static void Build(BuildTarget target, string path)
        {
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = path,
                target = target
            });
            if (report.summary.result != BuildResult.Succeeded) throw new Exception($"Build failed: {report.summary.result}");
            Debug.Log($"Runner: built {path}, {report.summary.totalSize / 1048576f:0.0} MB.");
        }
    }
}
