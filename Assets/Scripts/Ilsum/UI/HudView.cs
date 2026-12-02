using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ilsum
{
    /// <summary>
    /// 원본 DOM HUD(#hud, #title, #over)를 UGUI 로 옮긴 것. 모든 치수는 CSS px 기준이며
    /// CanvasScaler.scaleFactor = Display.Scale 로 실제 픽셀에 맞춘다.
    /// </summary>
    public sealed class HudView
    {
        // 색상
        static readonly Color Panel = new Color(12f / 255f, 16f / 255f, 38f / 255f, 0.86f);
        static readonly Color Line = new Color(190f / 255f, 205f / 255f, 255f / 255f, 0.2f);
        static readonly Color Paper = UiKit.C(K.Paper);
        static readonly Color Muted = UiKit.C(K.Muted);
        static readonly Color Blade = UiKit.C(K.Blade);
        static readonly Color GoldC = UiKit.C(K.Gold);

        readonly Canvas _canvas;
        readonly CanvasScaler _scaler;
        readonly RectTransform _root;

        // 비네트/오버레이
        Image _slowVig, _redVig, _whiteFlash;
        // 조이스틱/콤보
        Image _joyRing, _joyKnob;
        readonly Image[] _pipFill = new Image[3];
        readonly Image[] _pipLine = new Image[3];

        // HUD 요소
        GameObject _hudGroup;
        RectTransform _leftBlock, _rightBlock, _bossBlock, _bannerRt, _hintRt, _upgBar;
        RectTransform _hpBar, _xpBar, _bossBar, _hpFill, _xpFill, _bossFill, _goldDot;
        TextMeshProUGUI _lvT, _hpT, _waveT, _goldT, _bannerT, _bannerS, _hintL, _hintR, _bossLabel;
        CanvasGroup _bannerCg, _hintCg;

        sealed class UpBtn
        {
            public RectTransform rt;
            public Image bg, line;
            public TextMeshProUGUI nm, lvl, cs;
            public string key;
            public float nope = -1f;
            public float baseX;
        }
        readonly UpBtn[] _up = new UpBtn[3];

        // 오버레이
        GameObject _titleGroup, _overGroup;
        RectTransform _startBtn, _retryBtn;
        TextMeshProUGUI _sWave, _sKill, _sLv;
        bool _overShown;

        // 애니메이션 타이머
        float _bannerAge = -1f, _hintAge = -1f;
        bool _bannerBoss;

        // 레이아웃 캐시
        float _lastW = -1f, _lastH = -1f, _lastSt = -1f, _lastSb = -1f;

        /// <summary>업그레이드 바 높이 (CSS px). 입력 영역 분리/콤보 표시 위치에 사용.</summary>
        public float UpgH { get; private set; }

        // 값 캐시 (불필요한 TMP 재생성 방지)
        int _cHp = -1, _cMaxHp = -1, _cLv = -1, _cWave = -1, _cGold = -1;
        readonly string[] _cUp = new string[3];

        public HudView()
        {
            var go = new GameObject("HUD");
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;
            _scaler = go.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            _root = (RectTransform)go.transform;
            Object.DontDestroyOnLoad(go);

            BuildWorld();
            BuildVignettes();
            BuildHud();
            BuildTitle();
            BuildOver();
            Layout();
        }

        // ───────── 구성 ─────────
        RawImage _worldImg;

        /// <summary>월드 데미지/상태 텍스트가 붙는 루트(화면 중심 기준 CSS px 좌표).</summary>
        public RectTransform WorldTextRoot { get; private set; }

        void BuildWorld()
        {
            // 맨 아래: 저해상도 월드 RenderTexture 를 정수배로 확대해 보여주는 이미지
            var rt = UiKit.Rect("World", _root);
            _worldImg = rt.gameObject.AddComponent<RawImage>();
            _worldImg.raycastTarget = false;
            UiKit.Anchor(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 100));

            // 그 위: 월드 텍스트 (HUD 해상도로 또렷하게 그림)
            var tr = UiKit.Rect("WorldTexts", _root);
            UiKit.Anchor(tr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            WorldTextRoot = tr;
        }

        /// <summary>월드 RT 와 표시 크기(CSS px)를 지정한다. RT 가 다시 만들어질 때마다 호출.</summary>
        public void SetWorld(RenderTexture rt, float cssW, float cssH)
        {
            _worldImg.texture = rt;
            _worldImg.rectTransform.sizeDelta = new Vector2(cssW, cssH);
        }

        /// <summary>서브픽셀 스크롤: 월드 이미지를 소수점 이동분만큼 밀어 부드럽게 보이게 한다.</summary>
        public void SetWorldOffset(Vector2 css)
        {
            _worldImg.rectTransform.anchoredPosition = css;
        }

        void BuildVignettes()
        {
            _slowVig = UiKit.Img("SlowVig", _root, UiKit.Vignette, new Color(60f / 255f, 110f / 255f, 200f / 255f, 0f));
            UiKit.Stretch(_slowVig.rectTransform);
            _redVig = UiKit.Img("RedVig", _root, UiKit.Vignette, new Color(1f, 30f / 255f, 40f / 255f, 0f));
            UiKit.Stretch(_redVig.rectTransform);
            _whiteFlash = UiKit.Img("WhiteFlash", _root, UiKit.White, new Color(1f, 1f, 1f, 0f));
            UiKit.Stretch(_whiteFlash.rectTransform);

            _joyRing = UiKit.Img("JoyRing", _root, UiKit.RingSprite(2.3f), Blade);
            UiKit.Anchor(_joyRing.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(112, 112));
            _joyKnob = UiKit.Img("JoyKnob", _root, UiKit.Disc, Blade);
            UiKit.Anchor(_joyKnob.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44, 44));
            _joyRing.gameObject.SetActive(false); _joyKnob.gameObject.SetActive(false);

            for (int i = 0; i < 3; i++)
            {
                float r = i == 2 ? 7f : 5.5f;
                _pipFill[i] = UiKit.Img("PipFill" + i, _root, UiKit.Disc, Blade);
                UiKit.Anchor(_pipFill[i].rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(r * 2, r * 2));
                _pipLine[i] = UiKit.Img("PipLine" + i, _root, UiKit.RingSprite(17f), new Color(190f / 255f, 205f / 255f, 1f, 0.35f));
                UiKit.Anchor(_pipLine[i].rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(r * 2, r * 2));
            }
        }

        Image Bar(string name, Transform parent, float h, Sprite fillSprite, Color fillColor, out RectTransform fillRt, float radius)
        {
            var bg = UiKit.Img(name, parent, UiKit.RoundRect, new Color(1f, 1f, 1f, 0.07f), true, 20f / radius);
            var ln = UiKit.Img("Line", bg.transform, UiKit.RoundRectLine, Line, true, 20f / radius);
            UiKit.Stretch(ln.rectTransform);
            var fill = UiKit.Img("Fill", bg.transform, fillSprite, fillColor);
            fillRt = fill.rectTransform;
            fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = Vector2.one; fillRt.pivot = new Vector2(0f, 0.5f);
            fillRt.offsetMin = new Vector2(1f, 1f); fillRt.offsetMax = new Vector2(-1f, -1f);
            return bg;
        }

        void BuildHud()
        {
            var hud = UiKit.Rect("HudGroup", _root);
            UiKit.Stretch(hud);
            _hudGroup = hud.gameObject;

            // 좌상단: 레벨 + HP + XP
            _leftBlock = UiKit.Rect("Left", hud);
            _lvT = UiKit.Txt("Lv", _leftBlock, "Lv.1", 15, Blade, TextAlignmentOptions.MidlineLeft);
            UiKit.Anchor(_lvT.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(44, 16));
            var hpBg = Bar("HpBar", _leftBlock, 16f, UiKit.VGradient(K.Hex(0xff6a78), K.Hex(0xb8283a)), Color.white, out _hpFill, 4f);
            _hpBar = hpBg.rectTransform;
            _hpT = UiKit.Txt("HpText", _hpBar, "100/100", 11, Color.white);
            UiKit.Stretch(_hpT.rectTransform);
            var xpBg = Bar("XpBar", _leftBlock, 5f, UiKit.White, UiKit.C(K.Xp), out _xpFill, 3f);
            _xpBar = xpBg.rectTransform;

            // 우상단: 웨이브 + 골드
            _rightBlock = UiKit.Rect("Right", hud);
            _waveT = UiKit.Txt("Wave", _rightBlock, "WAVE 1", 18, Paper, TextAlignmentOptions.MidlineRight);
            _waveT.characterSpacing = 4f;
            UiKit.Anchor(_waveT.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, new Vector2(160, 22));
            _goldT = UiKit.Txt("Gold", _rightBlock, "0", 16, GoldC, TextAlignmentOptions.MidlineRight);
            UiKit.Anchor(_goldT.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -24), new Vector2(120, 20));
            var dot = UiKit.Img("GoldDot", _rightBlock, UiKit.Disc, UiKit.C(K.Hex(0xb8861c)));
            _goldDot = dot.rectTransform;
            UiKit.Anchor(_goldDot, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-30, -34), new Vector2(12, 12));
            var dotIn = UiKit.Img("In", _goldDot, UiKit.Disc, GoldC);
            UiKit.Anchor(dotIn.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6, 6));

            // 보스 체력바
            _bossBlock = UiKit.Rect("Boss", hud);
            _bossLabel = UiKit.Txt("Label", _bossBlock, Strings.Boss, 14, UiKit.C(K.Hex(0xff8a98)), TextAlignmentOptions.MidlineLeft);
            UiKit.Anchor(_bossLabel.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(32, 18));
            var bossBg = Bar("BossBar", _bossBlock, 12f, UiKit.VGradient(K.Hex(0xff4d63), K.Hex(0x9c1230)), Color.white, out _bossFill, 4f);
            _bossBar = bossBg.rectTransform;
            _bossBlock.gameObject.SetActive(false);

            // 배너
            _bannerRt = UiKit.Rect("Banner", hud);
            _bannerCg = _bannerRt.gameObject.AddComponent<CanvasGroup>();
            _bannerCg.alpha = 0f;
            _bannerT = UiKit.Txt("Title", _bannerRt, "", 44, Paper);
            _bannerT.characterSpacing = 6f;
            UiKit.Anchor(_bannerT.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(600, 52));
            _bannerS = UiKit.Txt("Sub", _bannerRt, "", 16, Muted);
            UiKit.Anchor(_bannerS.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -56), new Vector2(600, 22));

            // 힌트
            _hintRt = UiKit.Rect("Hint", hud);
            _hintCg = _hintRt.gameObject.AddComponent<CanvasGroup>();
            _hintCg.alpha = 0f;
            _hintL = UiKit.Txt("L", _hintRt, Strings.HintLeft, 13, Blade, TextAlignmentOptions.TopLeft);
            _hintL.textWrappingMode = TextWrappingModes.Normal; _hintL.lineSpacing = 8f;
            _hintR = UiKit.Txt("R", _hintRt, Strings.HintRight, 13, Blade, TextAlignmentOptions.TopRight);
            _hintR.textWrappingMode = TextWrappingModes.Normal; _hintR.lineSpacing = 8f;

            // 업그레이드 바
            _upgBar = UiKit.Rect("Upg", hud);
            string[] names = { Strings.UpAtk, Strings.UpSpd, Strings.UpHp };
            string[] keys = { "atk", "spd", "hp" };
            for (int i = 0; i < 3; i++)
            {
                var b = new UpBtn { key = keys[i] };
                b.rt = UiKit.Rect("U" + keys[i], _upgBar);
                b.bg = UiKit.Img("Bg", b.rt, UiKit.RoundRect, Panel, true, 20f / 8f);
                UiKit.Stretch(b.bg.rectTransform);
                b.line = UiKit.Img("Line", b.rt, UiKit.RoundRectLine, Line, true, 20f / 8f);
                UiKit.Stretch(b.line.rectTransform);
                b.nm = UiKit.Txt("Nm", b.rt, names[i], 13, Paper);
                UiKit.Anchor(b.nm.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(0, 17));
                b.lvl = UiKit.Txt("Lvl", b.rt, "Lv.0", 11, Muted);
                UiKit.Anchor(b.lvl.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(0, 14));
                b.cs = UiKit.Txt("Cs", b.rt, "", 13, Muted);
                UiKit.Anchor(b.cs.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -41), new Vector2(0, 17));
                _up[i] = b;
            }
        }

        static RectTransform LayoutChild(string name, Transform parent, float prefW = -1f, float prefH = -1f, float flexW = -1f)
        {
            var rt = UiKit.Rect(name, parent);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            if (prefW >= 0) le.preferredWidth = prefW;
            if (prefH >= 0) le.preferredHeight = prefH;
            if (flexW >= 0) le.flexibleWidth = flexW;
            return rt;
        }

        static VerticalLayoutGroup VGroup(RectTransform rt, float spacing, TextAnchor align)
        {
            var g = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            g.spacing = spacing; g.childAlignment = align;
            g.childControlWidth = true; g.childControlHeight = true;
            g.childForceExpandWidth = false; g.childForceExpandHeight = false;
            return g;
        }

        static HorizontalLayoutGroup HGroup(RectTransform rt, float spacing, TextAnchor align)
        {
            var g = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            g.spacing = spacing; g.childAlignment = align;
            g.childControlWidth = true; g.childControlHeight = true;
            g.childForceExpandWidth = false; g.childForceExpandHeight = false;
            return g;
        }

        RectTransform BuildButton(string name, Transform parent, string label, float w, float h)
        {
            var rt = LayoutChild(name, parent, w, h);
            var bg = UiKit.Img("Bg", rt, UiKit.RoundRect, UiKit.C(K.Hex(0xc4202f)), true, 20f / 6f);
            UiKit.Stretch(bg.rectTransform);
            var t = UiKit.Txt("Label", rt, label, 22, Color.white);
            t.characterSpacing = 20f;
            UiKit.Stretch(t.rectTransform);
            return rt;
        }

        void BuildTitle()
        {
            var bg = UiKit.Img("Title", _root, UiKit.TitleBg, Color.white);
            UiKit.Stretch(bg.rectTransform);
            _titleGroup = bg.gameObject;

            var content = UiKit.Rect("Content", bg.transform);
            UiKit.Anchor(content, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(340, 0));
            VGroup(content, 0f, TextAnchor.UpperCenter);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var h1 = UiKit.Txt("H1", content, Strings.Title, 76, Paper);
            h1.characterSpacing = 8f;
            LayoutChild("Sp1", content, -1f, 10f);

            var stampRow = LayoutChild("StampRow", content, -1f, 26f);
            var stamp = UiKit.Img("Stamp", stampRow, UiKit.RoundRect, UiKit.C(K.Hex(0xc4202f)), true, 20f / 2f);
            UiKit.Anchor(stamp.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(62, 24));
            stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, 3f);   // 원본 rotate(-3deg) (CSS는 시계방향)
            var stampT = UiKit.Txt("T", stamp.transform, Strings.Stamp, 15, UiKit.C(K.Hex(0xfff2e8)));
            stampT.characterSpacing = 20f;
            UiKit.Stretch(stampT.rectTransform);

            LayoutChild("Sp2", content, -1f, 26f);
            var how = LayoutChild("How", content);
            VGroup(how, 12f, TextAnchor.UpperLeft);
            AddHow(how, Strings.HowMoveKey, Strings.HowMove);
            AddHow(how, Strings.HowAtkKey, Strings.HowAtk);
            AddHow(how, Strings.HowDashKey, Strings.HowDash);

            LayoutChild("Sp3", content, -1f, 22f);
            var row = LayoutChild("BtnRow", content, -1f, 54f);
            _startBtn = BuildButton("Start", row, Strings.Start, 170f, 54f);
            UiKit.Anchor(_startBtn, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170, 54));
            var le = _startBtn.GetComponent<LayoutElement>(); Object.Destroy(le);
        }

        void AddHow(RectTransform parent, string key, string val)
        {
            var row = LayoutChild("Row", parent);
            HGroup(row, 10f, TextAnchor.UpperLeft);
            var k = UiKit.Txt("Key", row, key, 14, Blade, TextAlignmentOptions.TopLeft);
            k.textWrappingMode = TextWrappingModes.Normal;
            var kle = k.gameObject.AddComponent<LayoutElement>(); kle.preferredWidth = 86f; kle.minWidth = 86f; kle.flexibleWidth = 0f;
            var v = UiKit.Txt("Val", row, val, 14, UiKit.C(K.Hex(0xcfd5ee)), TextAlignmentOptions.TopLeft);
            v.textWrappingMode = TextWrappingModes.Normal; v.lineSpacing = 6f;
            var vle = v.gameObject.AddComponent<LayoutElement>(); vle.flexibleWidth = 1f;
        }

        void BuildOver()
        {
            var bg = UiKit.Img("Over", _root, UiKit.TitleBg, Color.white);
            UiKit.Stretch(bg.rectTransform);
            _overGroup = bg.gameObject;

            var content = UiKit.Rect("Content", bg.transform);
            UiKit.Anchor(content, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(340, 0));
            VGroup(content, 0f, TextAnchor.UpperCenter);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var h1 = UiKit.Txt("H1", content, Strings.Fallen, 52, Paper);
            h1.characterSpacing = 8f;
            LayoutChild("Sp1", content, -1f, 18f);
            var stats = LayoutChild("Stats", content, -1f, 60f);
            HGroup(stats, 26f, TextAnchor.MiddleCenter);
            _sWave = AddStat(stats, Strings.StatWave);
            _sKill = AddStat(stats, Strings.StatKill);
            _sLv = AddStat(stats, Strings.StatLevel);
            LayoutChild("Sp2", content, -1f, 24f);
            var row = LayoutChild("BtnRow", content, -1f, 54f);
            _retryBtn = BuildButton("Retry", row, Strings.Retry, 210f, 54f);
            UiKit.Anchor(_retryBtn, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(210, 54));
            Object.Destroy(_retryBtn.GetComponent<LayoutElement>());
            _overGroup.SetActive(false);
        }

        TextMeshProUGUI AddStat(RectTransform parent, string label)
        {
            var col = LayoutChild("Stat", parent);
            VGroup(col, 0f, TextAnchor.UpperCenter);
            var num = UiKit.Txt("Num", col, "0", 26, Paper);
            var lab = UiKit.Txt("Lab", col, label, 12, Muted);
            return num;
        }

        // ───────── 레이아웃 ─────────
        void Layout()
        {
            _lastW = Display.W; _lastH = Display.H; _lastSt = Display.SafeTop; _lastSb = Display.SafeBottom;
            _scaler.scaleFactor = Display.Scale;
            float W = Display.W, st = Display.SafeTop, sb = Display.SafeBottom;

            // 좌상단: 폭 = min(230, 남는 폭)
            float leftW = Mathf.Min(230f, W - 24f - 110f - 12f);
            UiKit.Anchor(_leftBlock, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -(10 + st)), new Vector2(leftW, 26));
            // 레벨 라벨(44px) + 간격(8px) 만큼 띄운 HP 바
            UiKit.Anchor(_hpBar, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(26, 0), new Vector2(-52, 16));
            UiKit.Anchor(_xpBar, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -21), new Vector2(0, 5));

            UiKit.Anchor(_rightBlock, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -(10 + st)), new Vector2(160, 44));

            float bw = Mathf.Min(W * 0.78f, 420f);
            UiKit.Anchor(_bossBlock, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -(10 + st + 44 + 8)), new Vector2(bw, 18));
            UiKit.Anchor(_bossBar, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(20, 0), new Vector2(-40, 12));

            UiKit.Anchor(_bannerRt, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -Display.H * 0.24f), new Vector2(0, 80));

            // 업그레이드 바
            float btnH = 62f;
            UpgH = 8f + btnH + 10f + sb;
            UiKit.Anchor(_upgBar, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, UpgH));
            float bwid = (W - 20f - 16f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                var b = _up[i];
                b.baseX = 10f + i * (bwid + 8f);
                UiKit.Anchor(b.rt, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(b.baseX, 10f + sb), new Vector2(bwid, btnH));
            }

            // 힌트
            UiKit.Anchor(_hintRt, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 84f + sb), new Vector2(0, 40));
            UiKit.Anchor(_hintL.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, 0), new Vector2(W * 0.44f, 40));
            UiKit.Anchor(_hintR.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-18, 0), new Vector2(W * 0.44f, 40));
        }

        // ───────── 외부 API ─────────
        public void ShowBanner(string title, string sub, bool boss)
        {
            _bannerT.text = title; _bannerS.text = sub; _bannerBoss = boss;
            _bannerT.color = boss ? UiKit.C(K.Hex(0xff5468)) : Paper;
            _bannerAge = 0f;
        }

        public void ShowHint() { _hintAge = 0f; }

        public bool HitStart(Vector2 screen) { return RectTransformUtility.RectangleContainsScreenPoint(_startBtn, screen, null); }
        public bool HitRetry(Vector2 screen) { return RectTransformUtility.RectangleContainsScreenPoint(_retryBtn, screen, null); }

        /// <returns>0~2: 눌린 업그레이드 버튼, -1: 없음</returns>
        public int HitUpgrade(Vector2 screen)
        {
            for (int i = 0; i < 3; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(_up[i].rt, screen, null)) return i;
            return -1;
        }

        public void Nope(int idx) { _up[idx].nope = 0f; }

        // ───────── 매 프레임 동기화 ─────────
        public void Sync(GameSim s, GameInput joy, float dt)
        {
            if (Display.W != _lastW || Display.H != _lastH || Display.SafeTop != _lastSt || Display.SafeBottom != _lastSb) Layout();

            bool title = s.state == GState.Title;
            if (_titleGroup.activeSelf != title) _titleGroup.SetActive(title);
            if (_hudGroup.activeSelf == title) _hudGroup.SetActive(!title);
            bool showOver = s.state == GState.Dead && s.deadT > 1.3f;
            if (showOver != _overShown)
            {
                _overShown = showOver; _overGroup.SetActive(showOver);
                if (showOver)
                {
                    _sWave.text = s.G.wave.ToString(); _sKill.text = s.G.kills.ToString(); _sLv.text = s.G.lvl.ToString();
                }
            }

            // 비네트/플래시
            float slowF = Mathf.Clamp01((1f - s.timeScale) / 0.7f);
            SetA(_slowVig, slowF > 0.02f ? 0.4f * slowF : 0f);
            SetA(_redVig, s.flashRed > 0f ? Mathf.Clamp01(s.flashRed * 1.1f) : 0f);
            SetA(_whiteFlash, s.flashWhite > 0f ? s.flashWhite * 0.6f : 0f);

            if (title) { _joyRing.gameObject.SetActive(false); _joyKnob.gameObject.SetActive(false); HidePips(); return; }

            SyncJoystick(joy, s);
            SyncValues(s);
            SyncAnim(dt);
            SyncUpgrades(s, dt);
        }

        static void SetA(Image img, float a)
        {
            var c = img.color;
            if (Mathf.Abs(c.a - a) < 0.001f) return;
            c.a = a; img.color = c;
            img.enabled = a > 0.001f;
        }

        void HidePips()
        {
            for (int i = 0; i < 3; i++) { _pipFill[i].enabled = false; _pipLine[i].enabled = false; }
        }

        void SyncJoystick(GameInput joy, GameSim s)
        {
            bool on = joy.JoyOn && s.state == GState.Play;
            _joyRing.gameObject.SetActive(on); _joyKnob.gameObject.SetActive(on);
            if (on)
            {
                _joyRing.rectTransform.anchoredPosition = new Vector2(joy.JoyStart.x, -joy.JoyStart.y);
                _joyKnob.rectTransform.anchoredPosition = new Vector2(joy.JoyKnob.x, -joy.JoyKnob.y);
                var rc = Blade; rc.a = 0.45f; _joyRing.color = rc;
                var kc = Blade; kc.a = 0.75f; _joyKnob.color = kc;
            }

            // 콤보 표시: 우하단 3개
            if (s.state != GState.Play) { HidePips(); return; }
            int filled = s.P.swing != null ? s.P.swing.step + 1 : (s.P.window > 0f ? s.P.combo : 0);
            for (int i = 0; i < 3; i++)
            {
                float x = Display.W - 24f - (2 - i) * 20f, y = Display.H - UpgH - 14f;
                var pos = new Vector2(x, y);
                _pipFill[i].rectTransform.anchoredPosition = pos; _pipLine[i].rectTransform.anchoredPosition = pos;
                bool f = i < filled;
                _pipFill[i].enabled = f; _pipLine[i].enabled = !f;
                if (f) _pipFill[i].color = i == 2 ? UiKit.C(K.Hex(0xffd34d)) : Blade;
            }
        }

        void SyncValues(GameSim s)
        {
            var P = s.P; var G = s.G;
            _hpFill.localScale = new Vector3(Mathf.Clamp01(P.hp / P.maxHp), 1f, 1f);
            int hp = Mathf.CeilToInt(P.hp), mh = Mathf.RoundToInt(P.maxHp);
            if (hp != _cHp || mh != _cMaxHp) { _cHp = hp; _cMaxHp = mh; _hpT.text = hp + "/" + mh; }
            _xpFill.localScale = new Vector3(Mathf.Clamp01(G.xp / G.xpNext), 1f, 1f);
            if (G.lvl != _cLv) { _cLv = G.lvl; _lvT.text = "Lv." + G.lvl; }
            int wv = Mathf.Max(1, G.wave);
            if (wv != _cWave) { _cWave = wv; _waveT.text = "WAVE " + wv; }
            if (G.gold != _cGold)
            {
                _cGold = G.gold; _goldT.text = G.gold.ToString();
                _goldT.ForceMeshUpdate();
                float w = _goldT.preferredWidth;
                _goldDot.anchoredPosition = new Vector2(-(w + 6f + 6f), -34f);
            }

            Enemy boss = null;
            for (int i = 0; i < s.enemies.Count; i++) { var e = s.enemies[i]; if (e.boss && e.spawnT <= 0f) boss = e; }
            if (boss != null)
            {
                if (!_bossBlock.gameObject.activeSelf) _bossBlock.gameObject.SetActive(true);
                _bossFill.localScale = new Vector3(Mathf.Clamp01(boss.hp / boss.maxHp), 1f, 1f);
            }
            else if (_bossBlock.gameObject.activeSelf) _bossBlock.gameObject.SetActive(false);
        }

        void SyncAnim(float dt)
        {
            // 배너: 0%→12% 확대 페이드인, 75%까지 유지, 100%까지 페이드아웃 (2초)
            if (_bannerAge >= 0f)
            {
                _bannerAge += dt;
                float p = _bannerAge / 2f;
                if (p >= 1f) { _bannerAge = -1f; _bannerCg.alpha = 0f; }
                else
                {
                    float a, sc;
                    if (p < 0.12f) { float u = p / 0.12f; u = 1f - (1f - u) * (1f - u); a = u; sc = Mathf.Lerp(1.25f, 1f, u); }
                    else if (p < 0.75f) { a = 1f; sc = 1f; }
                    else { float u = (p - 0.75f) / 0.25f; a = 1f - u; sc = Mathf.Lerp(1f, 0.98f, u); }
                    _bannerCg.alpha = a; _bannerRt.localScale = new Vector3(sc, sc, 1f);
                }
            }
            // 힌트: 8초, 75% 이후 페이드아웃
            if (_hintAge >= 0f)
            {
                _hintAge += dt;
                float p = _hintAge / 8f;
                if (p >= 1f) { _hintAge = -1f; _hintCg.alpha = 0f; }
                else _hintCg.alpha = p < 0.75f ? 0.9f : 0.9f * (1f - (p - 0.75f) / 0.25f);
            }
        }

        void SyncUpgrades(GameSim s, float dt)
        {
            Upgrade[] ups = { Upgrade.Atk, Upgrade.Spd, Upgrade.Hp };
            for (int i = 0; i < 3; i++)
            {
                var b = _up[i]; var u = ups[i];
                bool max = s.IsMax(u);
                int c = s.Cost(u);
                bool ok = !max && s.G.gold >= c;
                string key = s.G.up[i] + (max ? "m" : c.ToString()) + ok;
                if (_cUp[i] != key)
                {
                    _cUp[i] = key;
                    b.lvl.text = "Lv." + s.G.up[i];
                    b.cs.text = max ? "MAX" : c + " G";
                    b.cs.color = ok ? GoldC : Muted;
                    var lc = ok ? GoldC : Line; b.line.color = lc;
                }
                // 구매 불가 시 좌우 흔들림 (0.22초)
                float ox = 0f;
                if (b.nope >= 0f)
                {
                    b.nope += dt;
                    if (b.nope >= 0.22f) b.nope = -1f;
                    else { float p = b.nope / 0.22f; ox = p < 0.25f ? -4f * (p / 0.25f) : p < 0.75f ? Mathf.Lerp(-4f, 4f, (p - 0.25f) / 0.5f) : Mathf.Lerp(4f, 0f, (p - 0.75f) / 0.25f); }
                }
                var pos = b.rt.anchoredPosition; pos.x = b.baseX + ox; b.rt.anchoredPosition = pos;
            }
        }
    }
}
