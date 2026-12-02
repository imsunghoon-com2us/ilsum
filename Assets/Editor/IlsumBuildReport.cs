using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor.Build.Reporting;

namespace Ilsum.EditorTools
{
    /// <summary>
    /// 빌드 직후 크기 리포트(Logs/ilsum-build-report.txt)를 만든다.
    /// 콘텐츠(아트/오디오/폰트)가 늘어날 때 어디서 용량이 커지는지 바로 보이게 하기 위함.
    /// packedAssets 는 BuildOptions.DetailedBuildReport 로 빌드해야 채워진다.
    /// </summary>
    public static class IlsumBuildReport
    {
        public const string Path = "Logs/ilsum-build-report.txt";
        const int TopAssets = 40;

        public static void Write(BuildReport report, string outputDir)
        {
            var sb = new StringBuilder();
            var s = report.summary;
            sb.AppendLine("# 일섬 WebGL 빌드 리포트");
            sb.AppendLine(string.Format("결과: {0}, 총 {1:F1}MB, {2:F0}초, 오류 {3}, 경고 {4}",
                s.result, s.totalSize / 1048576.0, s.totalTime.TotalSeconds, s.totalErrors, s.totalWarnings));
            sb.AppendLine();

            // 배포 파일별 실제 크기 (전송량 기준)
            sb.AppendLine("## 출력 파일");
            if (Directory.Exists(outputDir))
            {
                foreach (var f in new DirectoryInfo(outputDir).GetFiles("*", SearchOption.AllDirectories).OrderByDescending(x => x.Length))
                    sb.AppendLine(string.Format("{0,9:F2} MB  {1}", f.Length / 1048576.0, f.FullName.Substring(new DirectoryInfo(outputDir).FullName.Length + 1)));
            }
            sb.AppendLine();

            // 에셋별/타입별 합계 (data 파일 구성)
            var byAsset = new Dictionary<string, ulong>();
            var byType = new Dictionary<string, ulong>();
            foreach (var pa in report.packedAssets)
            {
                foreach (var c in pa.contents)
                {
                    string type = c.type != null ? c.type.Name : "(unknown)";
                    string key = string.IsNullOrEmpty(c.sourceAssetPath) ? "(" + type + ")" : c.sourceAssetPath;
                    ulong prev;
                    byAsset.TryGetValue(key, out prev); byAsset[key] = prev + c.packedSize;
                    byType.TryGetValue(type, out prev); byType[type] = prev + c.packedSize;
                }
            }

            if (byAsset.Count == 0)
            {
                sb.AppendLine("(packedAssets 없음: DetailedBuildReport 옵션으로 빌드해야 에셋별 크기가 기록됩니다)");
            }
            else
            {
                sb.AppendLine("## 타입별 크기 (raw, 압축 전)");
                foreach (var kv in byType.OrderByDescending(k => k.Value).Take(15))
                    sb.AppendLine(string.Format("{0,9:F2} MB  {1}", kv.Value / 1048576.0, kv.Key));
                sb.AppendLine();
                sb.AppendLine("## 에셋별 상위 " + TopAssets + " (raw, 압축 전)");
                foreach (var kv in byAsset.OrderByDescending(k => k.Value).Take(TopAssets))
                    sb.AppendLine(string.Format("{0,9:F2} MB  {1}", kv.Value / 1048576.0, kv.Key));
            }

            // 포함된 엔진 모듈 (스트리핑 결과)
            sb.AppendLine();
            sb.AppendLine("## 포함된 엔진 모듈");
            var info = report.strippingInfo;
            if (info != null) sb.AppendLine(string.Join(", ", info.includedModules.OrderBy(m => m)));
            else sb.AppendLine("(strippingInfo 없음)");

            Directory.CreateDirectory("Logs");
            File.WriteAllText(Path, sb.ToString());
        }
    }
}
