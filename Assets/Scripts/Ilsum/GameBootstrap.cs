using TMPro;
using UnityEngine;

namespace Ilsum
{
    /// <summary>
    /// 씬의 유일한 진입점. 시뮬레이션/렌더러/HUD/입력/오디오를 생성하고 매 프레임 순서대로 구동한다.
    /// 머티리얼과 폰트는 에디터 메뉴 Ilsum/Setup 이 만든 에셋을 인스펙터로 연결한다.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] Material alphaMaterial;
        [SerializeField] Material additiveMaterial;
        [SerializeField] TMP_FontAsset font;
        [SerializeField] Camera gameCamera;

        GameSim _sim;

        /// <summary>자동화/디버그용 접근자 (에디터 도구에서 상태를 구동·검증할 때 사용).</summary>
        public GameSim Sim { get { return _sim; } }

        Gfx _gfx;
        SceneRenderer _scene;
        HudView _hud;
        TextLayer _texts;
        GameInput _input;
        AudioPlayer _audio;

        void Awake()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            // WebGL 은 requestAnimationFrame 에 맡긴다 (targetFrameRate 지정 시 setTimeout 방식이 되어 끊긴다)
            Application.targetFrameRate = 60;
#endif
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            if (gameCamera == null) gameCamera = Camera.main;
            gameCamera.orthographic = true;
            gameCamera.clearFlags = CameraClearFlags.SolidColor;
            gameCamera.backgroundColor = K.Hex(0x05070f);
            gameCamera.nearClipPlane = 0.1f; gameCamera.farClipPlane = 50f;

            UiKit.Font = font;
            Display.Refresh();

            _sim = new GameSim();
            _gfx = new Gfx(alphaMaterial, additiveMaterial, transform);
            _scene = new SceneRenderer(_gfx);
            _texts = new TextLayer(transform, font);
            _hud = new HudView();
            _input = new GameInput(_sim, _hud);
            _audio = new AudioPlayer(gameObject);

            _sim.OnSfx += _audio.Play;
            _sim.OnBanner += _hud.ShowBanner;
            _sim.OnNewGame += _hud.ShowHint;
        }

        void Update()
        {
            Display.Refresh();
            float real = Mathf.Clamp(Time.unscaledDeltaTime, 0.001f, 0.033f);

            _input.Update();
            _sim.Tick(real, Time.unscaledTime);

            // 카메라: 원본 render() 의 setTransform 과 동일하게 월드 1단위 = 원본 1px
            float k = 1f / (Display.S * (1f + _sim.zoomP));
            gameCamera.orthographicSize = Display.H * 0.5f * k;
            float ox = (Random.value - 0.5f) * 2f * _sim.shk, oy = (Random.value - 0.5f) * 2f * _sim.shk;
            gameCamera.transform.position = new Vector3(_sim.cam.x - ox * k, -_sim.cam.y + oy * k, -10f);

            float hw = Display.W * 0.5f * k + 30f, hh = Display.H * 0.5f * k + 30f;
            _scene.Draw(_sim, hw, hh, Time.unscaledTime * 1000f);
            _texts.Sync(_sim);
            _hud.Sync(_sim, _input, real);
        }
    }
}
