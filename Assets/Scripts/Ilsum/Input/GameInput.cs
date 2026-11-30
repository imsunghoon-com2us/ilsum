using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ilsum
{
    /// <summary>
    /// 원본의 포인터/키보드 입력 처리를 Input System 폴링으로 옮긴 것.
    ///  - 화면 왼쪽 절반: 가상 조이스틱 이동
    ///  - 화면 오른쪽 절반: 탭 = 콤보 공격, 스와이프(26px) = 회피/패링
    /// 모든 좌표는 CSS px(좌상단 원점)으로 환산해 원본과 같은 임계값을 쓴다.
    /// </summary>
    public sealed class GameInput
    {
        const float JoyR = 56f;
        const float SwipeDist = 26f;
        const int MouseId = 100000;

        sealed class RPtr { public Vector2 start; public bool done; }

        readonly GameSim _sim;
        readonly HudView _hud;
        readonly Dictionary<int, RPtr> _rptr = new Dictionary<int, RPtr>();

        public bool JoyOn { get; private set; }
        public Vector2 JoyStart { get; private set; }
        public Vector2 JoyKnob { get; private set; }
        int _joyId = -1;

        static readonly Upgrade[] Ups = { Upgrade.Atk, Upgrade.Spd, Upgrade.Hp };

        public GameInput(GameSim sim, HudView hud)
        {
            _sim = sim; _hud = hud;
            sim.OnNewGame += ResetPointers;
            Application.focusChanged += OnFocus;
        }

        void OnFocus(bool focus) { if (!focus) ResetPointers(); }

        void ResetPointers()
        {
            _rptr.Clear();
            JoyOn = false; _joyId = -1;
            _sim.In.joyOn = false; _sim.In.joyVx = 0f; _sim.In.joyVy = 0f;
        }

        public void Update()
        {
            var ts = Touchscreen.current;
            if (ts != null)
            {
                var touches = ts.touches;
                for (int i = 0; i < touches.Count; i++)
                {
                    var t = touches[i];
                    int id = t.touchId.ReadValue();
                    bool pressed = t.press.isPressed;
                    if (t.press.wasPressedThisFrame) Down(id, t.position.ReadValue());
                    else if (pressed) Move(id, t.position.ReadValue());
                    if (t.press.wasReleasedThisFrame) Up(id, t.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled);
                }
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                var pos = mouse.position.ReadValue();
                if (mouse.leftButton.wasPressedThisFrame) Down(MouseId, pos);
                else if (mouse.leftButton.isPressed) Move(MouseId, pos);
                if (mouse.leftButton.wasReleasedThisFrame) Up(MouseId, false);
            }

            var kb = Keyboard.current;
            if (kb != null) UpdateKeyboard(kb);
        }

        void UpdateKeyboard(Keyboard kb)
        {
            bool right = kb.dKey.isPressed || kb.rightArrowKey.isPressed;
            bool left = kb.aKey.isPressed || kb.leftArrowKey.isPressed;
            bool down = kb.sKey.isPressed || kb.downArrowKey.isPressed;
            bool up = kb.wKey.isPressed || kb.upArrowKey.isPressed;
            float dx = (right ? 1f : 0f) - (left ? 1f : 0f);
            float dy = (down ? 1f : 0f) - (up ? 1f : 0f);
            _sim.In.kbX = dx; _sim.In.kbY = dy;

            if (_sim.state == GState.Play)
            {
                if (kb.jKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame) _sim.TryAttack();
                if (kb.spaceKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame)
                {
                    if (dx == 0f && dy == 0f) { dx = Mathf.Cos(_sim.P.face); dy = Mathf.Sin(_sim.P.face); }
                    _sim.StartDash(dx, dy);
                }
            }
            else if (kb.enterKey.wasPressedThisFrame)
            {
                // 데스크톱 편의: Enter 로 시작/재도전
                if (_sim.state == GState.Title || (_sim.state == GState.Dead && _sim.deadT > 1.3f)) _sim.NewGame();
            }
        }

        void Down(int id, Vector2 screen)
        {
            if (_sim.state != GState.Play)
            {
                if (_sim.state == GState.Title && _hud.HitStart(screen)) _sim.NewGame();
                else if (_sim.state == GState.Dead && _sim.deadT > 1.3f && _hud.HitRetry(screen)) _sim.NewGame();
                return;
            }

            int u = _hud.HitUpgrade(screen);
            if (u >= 0)
            {
                if (_sim.IsMax(Ups[u])) return;
                if (!_sim.Buy(Ups[u])) _hud.Nope(u);
                return;
            }

            var css = Display.ToCss(screen);
            if (css.x < Display.W * 0.5f)
            {
                if (!JoyOn)
                {
                    JoyOn = true; _joyId = id; JoyStart = css; JoyKnob = css;
                    SetJoy(0f, 0f);
                }
            }
            else _rptr[id] = new RPtr { start = css };
        }

        void SetJoy(float vx, float vy)
        {
            _sim.In.joyOn = JoyOn; _sim.In.joyVx = vx; _sim.In.joyVy = vy;
        }

        void Move(int id, Vector2 screen)
        {
            if (_sim.state != GState.Play) return;
            var css = Display.ToCss(screen);
            if (JoyOn && id == _joyId)
            {
                float dx = css.x - JoyStart.x, dy = css.y - JoyStart.y;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > JoyR) { dx = dx / d * JoyR; dy = dy / d * JoyR; }
                JoyKnob = new Vector2(JoyStart.x + dx, JoyStart.y + dy);
                float len = Mathf.Sqrt(dx * dx + dy * dy);
                float m = len / JoyR;
                if (m < 0.12f) SetJoy(0f, 0f);
                else { float t = Mathf.Min(1f, (m - 0.12f) / 0.6f); SetJoy(dx / len * t, dy / len * t); }
                return;
            }
            RPtr r;
            if (_rptr.TryGetValue(id, out r) && !r.done)
            {
                float dx = css.x - r.start.x, dy = css.y - r.start.y;
                if (Mathf.Sqrt(dx * dx + dy * dy) > SwipeDist) { r.done = true; _sim.StartDash(dx, dy); }
            }
        }

        void Up(int id, bool cancel)
        {
            if (JoyOn && id == _joyId) { JoyOn = false; _joyId = -1; SetJoy(0f, 0f); return; }
            RPtr r;
            if (_rptr.TryGetValue(id, out r))
            {
                _rptr.Remove(id);
                if (!cancel && !r.done) _sim.TryAttack();
            }
        }
    }
}
