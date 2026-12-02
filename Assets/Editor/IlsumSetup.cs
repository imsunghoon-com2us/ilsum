using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;

namespace Ilsum.EditorTools
{
    /// <summary>프로젝트 초기 구성을 재현 가능하게 만드는 에디터 메뉴. (Ilsum/Setup All)</summary>
    public static class IlsumSetup
    {
        const string FontSrc = "Assets/Fonts/BlackHanSans-Regular.ttf";
        const string FontAsset = "Assets/Fonts/BlackHanSans SDF.asset";
        const string FallbackSrc = "Assets/Fonts/NotoSansKR-IlsumSubset.ttf";
        const string FallbackAsset = "Assets/Fonts/NotoSansKR Subset SDF.asset";
        const string MatAlpha = "Assets/Materials/IlsumAlpha.mat";
        const string MatAdd = "Assets/Materials/IlsumAdditive.mat";
        const string MatSprite = "Assets/Materials/IlsumSprite.mat";
        const string ScenePath = "Assets/Scenes/Game.unity";

        [MenuItem("Ilsum/Setup All")]
        public static void SetupAll()
        {
            ApplyProjectSettings();
            BuildFontAsset();
            CreateMaterials();
            CreateScene();
            Debug.Log("[Ilsum] Setup 완료");
        }

        [MenuItem("Ilsum/Apply Project Settings")]
        public static void ApplyProjectSettings()
        {
            // 원본 캔버스 색을 그대로 재현하려면 Gamma 가 필요하고, 모바일 WebGL 에도 유리하다.
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.companyName = "Ilsum";
            PlayerSettings.productName = "Ilsum";
            PlayerSettings.defaultWebScreenWidth = 540;
            PlayerSettings.defaultWebScreenHeight = 960;
            PlayerSettings.runInBackground = false;
            PlayerSettings.WebGL.template = "PROJECT:Ilsum";          // Assets/WebGLTemplates/Ilsum
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;       // 서버 헤더 설정이 없는 호스팅에서도 동작
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.None;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);
            PlayerSettings.stripEngineCode = true;
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Ilsum/Build Font Asset")]
        public static void BuildFontAsset()
        {
            // 한자(一閃)와 ◀▶→· 기호는 Black Han Sans 에 없으므로 Noto Sans KR 서브셋(3KB)을 폴백으로 둔다.
            var fallback = CreateSdf(FallbackSrc, FallbackAsset, "NotoSansKR Subset SDF", "一閃◀▶→·", 256);
            var main = CreateSdf(FontSrc, FontAsset, "BlackHanSans SDF", Strings.All(), 1024);
            if (main == null || fallback == null) return;

            main.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { fallback };
            EditorUtility.SetDirty(main);
            AssetDatabase.SaveAssets();
            Debug.Log("[Ilsum] 폰트 에셋 생성 완료 (본 글리프 " + main.characterTable.Count + "개, 폴백 " + fallback.characterTable.Count + "개)");
        }

        /// <summary>
        /// 동적 SDF 폰트 에셋을 만들고 필요한 글자를 미리 구워 둔다.
        /// (런타임 아틀라스 생성은 WebGL 에서 프레임 끊김을 만들 수 있다)
        /// </summary>
        static TMP_FontAsset CreateSdf(string srcPath, string outPath, string name, string chars, int atlasSize)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(srcPath);
            if (font == null) { Debug.LogError("폰트를 찾을 수 없음: " + srcPath); return null; }
            if (File.Exists(outPath)) AssetDatabase.DeleteAsset(outPath);

            var fa = TMP_FontAsset.CreateFontAsset(font, 64, 6, GlyphRenderMode.SDFAA, atlasSize, atlasSize, AtlasPopulationMode.Dynamic, true);
            fa.name = name;
            AssetDatabase.CreateAsset(fa, outPath);
            fa.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            for (int i = 0; i < fa.atlasTextures.Length; i++)
            {
                fa.atlasTextures[i].name = name + " Atlas " + i;
                AssetDatabase.AddObjectToAsset(fa.atlasTextures[i], fa);
            }

            string missing;
            fa.TryAddCharacters(chars, out missing);
            if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("[Ilsum] " + name + " 에 없는 글자: " + missing);
            EditorUtility.SetDirty(fa);
            return fa;
        }

        [MenuItem("Ilsum/Create Materials")]
        public static void CreateMaterials()
        {
            Directory.CreateDirectory("Assets/Materials");
            var shader = Shader.Find("Ilsum/VertexColor");
            if (shader == null) { Debug.LogError("셰이더 Ilsum/VertexColor 를 찾을 수 없음"); return; }
            Make(MatAlpha, shader, 5f, 10f, 3000);   // SrcAlpha, OneMinusSrcAlpha
            Make(MatAdd, shader, 5f, 1f, 3001);      // SrcAlpha, One (가산)

            // 픽셀아트 아틀라스용 스프라이트 머티리얼 (텍스처는 런타임에 PixelArt 가 생성해 연결)
            var sprite = Shader.Find("Ilsum/Sprite");
            if (sprite == null) { Debug.LogError("셰이더 Ilsum/Sprite 를 찾을 수 없음"); return; }
            var m = AssetDatabase.LoadAssetAtPath<Material>(MatSprite);
            if (m == null) { m = new Material(sprite); AssetDatabase.CreateAsset(m, MatSprite); }
            m.shader = sprite; m.renderQueue = 3000;
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssets();
        }

        static void Make(string path, Shader shader, float src, float dst, int queue)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetFloat("_SrcBlend", src); m.SetFloat("_DstBlend", dst);
            m.renderQueue = queue;
            EditorUtility.SetDirty(m);
        }

        [MenuItem("Ilsum/Create Game Scene")]
        public static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color32(5, 7, 15, 255);
            camGo.AddComponent<AudioListener>();
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.None;
            data.renderShadows = false;
            camGo.transform.position = new Vector3(0f, 0f, -10f);

            var go = new GameObject("Game");
            var boot = go.AddComponent<GameBootstrap>();
            var so = new SerializedObject(boot);
            so.FindProperty("alphaMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(MatAlpha);
            so.FindProperty("additiveMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(MatAdd);
            so.FindProperty("spriteMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(MatSprite);
            so.FindProperty("font").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAsset);
            so.FindProperty("gameCamera").objectReferenceValue = cam;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[Ilsum] 씬 생성: " + ScenePath);
        }
    }
}
