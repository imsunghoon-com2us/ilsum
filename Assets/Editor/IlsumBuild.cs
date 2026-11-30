using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Ilsum.EditorTools
{
    /// <summary>
    /// WebGL(H5) 빌드 진입점. 에디터 메뉴, 또는 배치 모드 CLI 양쪽에서 호출할 수 있다.
    ///   unity build --target WebGL --execute-method Ilsum.EditorTools.IlsumBuild.BuildWebGL -o Builds/WebGL
    /// 결과 요약은 Logs/ilsum-build.txt 에도 기록한다 (비동기 실행 시 폴링용).
    /// </summary>
    public static class IlsumBuild
    {
        const string DefaultOutput = "Builds/WebGL";
        const string ResultFile = "Logs/ilsum-build.txt";

        [MenuItem("Ilsum/Build WebGL")]
        public static void BuildWebGL()
        {
            string output = GetArg("-buildOutput") ?? DefaultOutput;
            Write("START " + DateTime.Now.ToString("HH:mm:ss") + " -> " + output);

            IlsumSetup.ApplyProjectSettings();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.WebGL, BuildTarget.WebGL);

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Game.unity" },
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            string msg = string.Format("{0} size={1:F1}MB time={2:F0}s errors={3} warnings={4}",
                s.result, s.totalSize / (1024.0 * 1024.0), s.totalTime.TotalSeconds, s.totalErrors, s.totalWarnings);
            Write("DONE " + msg);
            Debug.Log("[Ilsum] WebGL 빌드 " + msg);

            // 배치 모드에서는 종료 코드로 성공/실패를 알린다.
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>메뉴/MCP 에서 즉시 반환하도록 다음 에디터 틱에 빌드를 시작한다.</summary>
        public static void BuildWebGLDeferred()
        {
            Write("QUEUED");
            EditorApplication.delayCall += BuildWebGL;
        }

        static void Write(string line)
        {
            Directory.CreateDirectory("Logs");
            File.AppendAllText(ResultFile, line + "\n");
        }

        static string GetArg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }
    }
}
