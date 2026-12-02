using TMPro;
using UnityEngine;

namespace Ilsum
{
    /// <summary>
    /// 씬의 유일한 진입점. 시뮬레이션/렌더러/HUD/입력/오디오를 생성하고 매 프레임 순서대로 구동한다.
    /// 머티리얼과 폰트는 에디터 메뉴 Ilsum/Setup 이 만든 에셋을 인스펙터로 연결한다.
    /// 월드는 디바이스 해상도 RenderTexture(PixelView)에 그려지고, HUD 캔버스가 그것을 1:1 로 보여준다.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] Material alphaMaterial;
        [SerializeField] Material additiveMaterial;
        [SerializeField] Material spriteMaterial;
        [SerializeField] TMP_FontAsset font;
        [SerializeField] Camera gameCamera;

        GameSim _sim;

        /// <summary>자동화/디버그용 접근자 (에디터 도구에서 상태를 구동·검증할 때 사용).</summary>
        public GameSim Sim { get { return _sim; } }

        Gfx _gfx;
        SceneRenderer _scene;
        PixelView _pv;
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
            gameCamera.backgroundColor = K.Hex(0x08060c);          // 던전 바깥의 공허
            gameCamera.nearClipPlane = 0.1f; gameCamera.farClipPlane = 50f;
            gameCamera.depth = -1f;                                // 월드 RT 먼저, 화면 카메라가 나중에

            // 월드 카메라는 RT 로만 그리므로, 화면은 별도의 빈 카메라가 지우고 HUD 캔버스가 RT 를 덮는다.
            var screenGo = new GameObject("ScreenCamera");
            screenGo.transform.SetParent(transform, false);
            var screenCam = screenGo.AddComponent<Camera>();
            screenCam.clearFlags = CameraClearFlags.SolidColor;
            screenCam.backgroundColor = Color.black;
            screenCam.cullingMask = 0;
            screenCam.depth = 0f;

            UiKit.Font = font;
            Display.Refresh();

            // 스프라이트 아틀라스는 공유 머티리얼 에셋을 건드리지 않도록 인스턴스에 연결한다.
            var spriteMat = new Material(spriteMaterial) { mainTexture = PixelArt.Atlas };

            _sim = new GameSim();
            _gfx = new Gfx(alphaMaterial, additiveMaterial, spriteMat, transform);
            _scene = new SceneRenderer(_gfx);
            _pv = new PixelView();
            _hud = new HudView();
            _texts = new TextLayer(_hud.WorldTextRoot, font);
            _input = new GameInput(_sim, _hud);
            _audio = new AudioPlayer(gameObject);

            _sim.OnSfx += _audio.Play;
            _sim.OnBanner += _hud.ShowBanner;
            _sim.OnNewGame += _hud.ShowHint;
        }

        void Update()
        {
            Display.Refresh();
            if (_pv.Refresh(gameCamera))
                _hud.SetWorld(_pv.RT, _pv.Width * _pv.K_ / Display.Scale, _pv.Height * _pv.K_ / Display.Scale);

            float real = Mathf.Clamp(Time.unscaledDeltaTime, 0.001f, 0.033f);

            _input.Update();
            _sim.Tick(real, Time.unscaledTime);

            // 카메라: 월드 1픽셀 = K.WorldPerPx, 위치는 픽셀 격자에 스냅 (확대 펀치 zoomP 는 픽셀 모드에서 사용하지 않음)
            _pv.Apply(gameCamera, _sim.cam.x, _sim.cam.y, _sim.shk);
            _hud.SetWorldOffset(_pv.ImageOffsetCss);     // 서브픽셀 스크롤 보정

            float hw = _pv.Width * K.WorldPerPx * 0.5f + 40f, hh = _pv.Height * K.WorldPerPx * 0.5f + 40f;
            _scene.Draw(_sim, hw, hh, Time.unscaledTime * 1000f);
            _texts.Sync(_sim, _pv);
            _hud.Sync(_sim, _input, real);
        }
    }
}
