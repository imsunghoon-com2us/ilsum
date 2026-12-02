using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Ilsum.EditorTools
{
    /// <summary>개발 중 시각 검증용 도구: Game 뷰 해상도 고정, 스크린샷 저장.</summary>
    public static class IlsumDebugTools
    {
        [MenuItem("Ilsum/Debug/Game View 390x844 (Mobile)")]
        public static void GameViewMobile() { SetGameViewSize(390, 844, "Ilsum Mobile 390x844"); }

        [MenuItem("Ilsum/Debug/Game View 1280x720 (Desktop)")]
        public static void GameViewDesktop() { SetGameViewSize(1280, 720, "Ilsum Desktop 1280x720"); }

        public static void SetGameViewSize(int w, int h, string label)
        {
            var asm = typeof(EditorWindow).Assembly;
            var sizesT = asm.GetType("UnityEditor.GameViewSizes");
            var singT = typeof(ScriptableSingleton<>).MakeGenericType(sizesT);
            var inst = singT.GetProperty("instance").GetValue(null);
            var group = sizesT.GetMethod("GetGroup").Invoke(inst, new object[] { 0 });   // Standalone
            var groupT = group.GetType();

            // 이미 같은 이름의 크기가 있으면 재사용
            int total = (int)groupT.GetMethod("GetTotalCount").Invoke(group, null);
            var texts = (string[])groupT.GetMethod("GetDisplayTexts").Invoke(group, null);
            int index = -1;
            for (int i = 0; i < texts.Length; i++) if (texts[i].Contains(label)) { index = i; break; }
            if (index < 0)
            {
                var sizeT = asm.GetType("UnityEditor.GameViewSize");
                var typeT = asm.GetType("UnityEditor.GameViewSizeType");
                var ctor = sizeT.GetConstructor(new[] { typeT, typeof(int), typeof(int), typeof(string) });
                var size = ctor.Invoke(new object[] { Enum.ToObject(typeT, 1), w, h, label });   // 1 = FixedResolution
                groupT.GetMethod("AddCustomSize").Invoke(group, new object[] { size });
                index = total;
            }

            var gvT = asm.GetType("UnityEditor.GameView");
            var gv = EditorWindow.GetWindow(gvT, false, null, false);
            gvT.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(gv, index);
            gv.Repaint();
        }

        public static void Screenshot(string path)
        {
            ScreenCapture.CaptureScreenshot(path);
        }

        /// <summary>스프라이트 아틀라스를 PNG 로 내보낸다 (아트 확인/수정용).</summary>
        public static void ExportAtlas(string pngPath)
        {
            var atlas = PixelArt.Atlas;
            System.IO.File.WriteAllBytes(pngPath, atlas.EncodeToPNG());
        }

        /// <summary>
        /// 플레이 모드 없이 시뮬레이션을 결정적으로 진행시키고 월드 렌더링을 PNG 로 저장한다.
        /// (에디터가 백그라운드일 때는 플레이어 루프가 돌지 않으므로 이 방식으로 검증한다)
        /// 간단한 봇이 가장 가까운 적에게 접근해 공격/회피한다. HUD(UGUI)는 포함되지 않는다.
        /// </summary>
        /// <returns>요약 문자열 (웨이브, 처치 수, 체력 등)</returns>
        public static string SimulateAndCapture(string pngPath, float seconds, int width, int height, int seed, int dpr = 2)
        {
            UnityEngine.Random.InitState(seed);
            var alpha = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/IlsumAlpha.mat");
            var add = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/IlsumAdditive.mat");
            var spriteMat = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/IlsumSprite.mat")) { mainTexture = PixelArt.Atlas };

            // 실제 게임(PixelView)과 같은 규칙: 월드 1픽셀 = K.WorldPerPx, 화면 정수배 k
            // width/height 는 CSS px, dpr 은 디바이스 픽셀 비율 (기본 2 = 일반적인 폰). 출력 PNG 는 물리 픽셀 크기.
            float S = Mathf.Clamp(Mathf.Min(width, height) / 440f, 0.7f, 1.7f);
            int k = Mathf.Max(1, Mathf.RoundToInt(S * dpr * K.WorldPerPx));
            int rtW = Mathf.CeilToInt((float)width * dpr / k), rtH = Mathf.CeilToInt((float)height * dpr / k);
            rtW += rtW & 1; rtH += rtH & 1;

            var root = new GameObject("__SimHarness") { hideFlags = HideFlags.HideAndDontSave };
            var camGo = new GameObject("cam"); camGo.transform.SetParent(root.transform);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = K.Hex(0x08060c);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 50f;
            var rt = new RenderTexture(rtW, rtH, 16, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point };
            cam.targetTexture = rt;

            var gfx = new Gfx(alpha, add, spriteMat, root.transform);
            var scene = new SceneRenderer(gfx);
            var sim = new GameSim();
            string log = "";
            sim.OnSfx += id => { };
            try
            {
                sim.NewGame();
                float t = 0f, dt = 1f / 60f, atkT = 0f, dashT = 0f;
                int guard = 0;
                while (t < seconds && guard++ < 100000)
                {
                    // 간단한 봇: 가장 가까운 적을 향해 이동, 주기적으로 공격, 가끔 회피
                    Enemy tg = null; float best = 1e9f;
                    for (int i = 0; i < sim.enemies.Count; i++)
                    {
                        var e = sim.enemies[i]; if (e.spawnT > 0f) continue;
                        float d = Mathf.Sqrt((e.x - sim.P.x) * (e.x - sim.P.x) + (e.y - sim.P.y) * (e.y - sim.P.y));
                        if (d < best) { best = d; tg = e; }
                    }
                    if (tg != null)
                    {
                        float dx = tg.x - sim.P.x, dy = tg.y - sim.P.y, len = Mathf.Max(1f, Mathf.Sqrt(dx * dx + dy * dy));
                        sim.In.joyOn = true; sim.In.joyVx = dx / len; sim.In.joyVy = dy / len;
                    }
                    else sim.In.joyOn = false;
                    atkT -= dt; dashT -= dt;
                    if (atkT <= 0f && best < 120f) { sim.TryAttack(); atkT = 0.12f; }
                    if (dashT <= 0f && tg != null && tg.state == EState.Wind && tg.st < 0.4f && best < 200f)
                    {
                        sim.StartDash(sim.P.x - tg.x, sim.P.y - tg.y); dashT = 0.6f;
                    }
                    sim.Tick(dt, t);
                    t += dt;
                    if (sim.state == GState.Dead && sim.deadT > 1.5f) break;
                }
                log = string.Format("t={0:F1}s state={1} wave={2} kills={3} lvl={4} gold={5} hp={6:F0}/{7:F0} enemies={8} parts={9} fx={10}",
                    t, sim.state, sim.G.wave, sim.G.kills, sim.G.lvl, sim.G.gold, sim.P.hp, sim.P.maxHp,
                    sim.enemies.Count, sim.parts.Count, sim.fx.Count);

                // 카메라/렌더 (GameBootstrap/PixelView 와 동일한 변환: 월드 1픽셀 = WorldPerPx, 카메라 픽셀 스냅)
                float px = K.WorldPerPx;
                cam.orthographicSize = rtH * 0.5f * px;
                camGo.transform.position = new Vector3(Mathf.Round(sim.cam.x / px) * px, Mathf.Round(-sim.cam.y / px) * px, -10f);
                scene.Draw(sim, rtW * px * 0.5f + 40f, rtH * px * 0.5f + 40f, t * 1000f);
                cam.Render();

                // RT(저해상도)를 읽어 정수배(nearest)로 확대해 PNG 로 저장 — 화면에 보이는 모습과 같다
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var small = new Texture2D(rtW, rtH, TextureFormat.RGB24, false) { filterMode = FilterMode.Point };
                small.ReadPixels(new Rect(0, 0, rtW, rtH), 0, 0);
                small.Apply();
                RenderTexture.active = prev;

                var src = small.GetPixels32();
                int outW = rtW * k, outH = rtH * k;
                var big = new Texture2D(outW, outH, TextureFormat.RGB24, false);
                var dst = new Color32[outW * outH];
                for (int y = 0; y < outH; y++)
                    for (int x = 0; x < outW; x++) dst[y * outW + x] = src[(y / k) * rtW + (x / k)];
                big.SetPixels32(dst); big.Apply();
                System.IO.File.WriteAllBytes(pngPath, big.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(small);
                UnityEngine.Object.DestroyImmediate(big);
                log += string.Format(" | pixel k={0} rt={1}x{2}", k, rtW, rtH);
            }
            finally
            {
                cam.targetTexture = null;   // 해제 전에 참조를 끊어야 경고가 나지 않는다
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(root);
            }
            return log;
        }
    }
}
