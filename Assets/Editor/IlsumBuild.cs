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
    ///   unity build --target WebGL --execute-method Ilsum.EditorTools.IlsumBuild.BuildWebGLRelease -o Builds/WebGL
    ///
    /// 두 가지 프로파일:
    ///  - Dev     : 빌드가 빠른 설정. 개발 중 반복 확인용 (기본)
    ///  - Release : 용량 최우선(DiskSizeLTO / OptimizeSize / Strip High). 빌드가 오래 걸리므로 배포 직전에만 사용
    /// 설정은 빌드마다 명시적으로 덮어써서 직전 프로파일의 상태가 남지 않게 한다.
    /// 결과 요약은 Logs/ilsum-build.txt, 크기 리포트는 Logs/ilsum-build-report.txt 에 기록한다.
    /// </summary>
    public static class IlsumBuild
    {
        const string DefaultOutput = "Builds/WebGL";
        const string ResultFile = "Logs/ilsum-build.txt";

        [MenuItem("Ilsum/Build WebGL (Dev)")]
        public static void BuildWebGL() { Run(false); }

        [MenuItem("Ilsum/Build WebGL (Release)")]
        public static void BuildWebGLRelease() { Run(true); }

        /// <summary>메뉴/MCP 에서 즉시 반환하도록 다음 에디터 틱에 빌드를 시작한다.</summary>
        public static void BuildWebGLDeferred()
        {
            Write("QUEUED dev");
            EditorApplication.delayCall += BuildWebGL;
        }

        public static void BuildWebGLReleaseDeferred()
        {
            Write("QUEUED release");
            EditorApplication.delayCall += BuildWebGLRelease;
        }

        static void ApplyProfile(bool release)
        {
            IlsumSetup.ApplyProjectSettings();
            UnityEditor.WebGL.UserBuildSettings.codeOptimization = release
                ? UnityEditor.WebGL.WasmCodeOptimization.DiskSizeLTO
                : UnityEditor.WebGL.WasmCodeOptimization.BuildTimes;
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL,
                release ? Il2CppCodeGeneration.OptimizeSize : Il2CppCodeGeneration.OptimizeSpeed);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL,
                release ? ManagedStrippingLevel.High : ManagedStrippingLevel.Medium);
        }

        static void Run(bool release)
        {
            string output = GetArg("-buildOutput") ?? DefaultOutput;
            string profile = release ? "release" : "dev";
            Write("START " + profile + " " + DateTime.Now.ToString("HH:mm:ss") + " -> " + output);

            ApplyProfile(release);
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.WebGL, BuildTarget.WebGL);

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Game.unity" },
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.DetailedBuildReport   // 에셋별 크기 리포트용
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            try { IlsumBuildReport.Write(report, output); }
            catch (Exception e) { Debug.LogWarning("[Ilsum] 빌드 리포트 작성 실패: " + e.Message); }

            string msg = string.Format("{0} profile={1} size={2:F1}MB time={3:F0}s errors={4} warnings={5}",
                s.result, profile, s.totalSize / (1024.0 * 1024.0), s.totalTime.TotalSeconds, s.totalErrors, s.totalWarnings);
            Write("DONE " + msg);
            Debug.Log("[Ilsum] WebGL 빌드 " + msg + " (리포트: " + IlsumBuildReport.Path + ")");

            // 배치 모드에서는 종료 코드로 성공/실패를 알린다.
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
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
