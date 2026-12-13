using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RealmOfInk.Editor
{
    public static class ProjectBuild
    {
        public static void WebGL()
        {
            ProjectBootstrap.CreateMissing();
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.dataCaching = false;
            PlayerSettings.WebGL.threadsSupport = false;
            PlayerSettings.WebGL.template = "APPLICATION:Default";
            Build(BuildTarget.WebGL,Argument("-outputPath","../artifacts/WebGL"));
        }

        public static void Windows()
        {
            ProjectBootstrap.CreateMissing();
            Build(BuildTarget.StandaloneWindows64,Argument("-outputPath","../release/Windows/RealmOfInk.exe"));
        }

        private static void Build(BuildTarget target, string output)
        {
            string project=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            string fullPath=Path.GetFullPath(Path.IsPathRooted(output) ? output : Path.Combine(project,output));
            string workspace=Path.GetFullPath(Path.Combine(project,".."))+Path.DirectorySeparatorChar;
            if (!fullPath.StartsWith(workspace,StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Build output must stay inside the workspace.");
            BuildReport report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                target=target, locationPathName=fullPath, options=BuildOptions.StrictMode
            });
            Debug.Log("Build result="+report.summary.result+" bytes="+report.summary.totalSize+" time="+report.summary.totalTime);
            if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("Build failed: "+report.summary.result);
        }

        private static string Argument(string name, string fallback)
        {
            string[] args=Environment.GetCommandLineArgs();
            for (int i=0; i+1<args.Length; ++i) if (args[i] == name) return args[i+1];
            return fallback;
        }
    }
}
