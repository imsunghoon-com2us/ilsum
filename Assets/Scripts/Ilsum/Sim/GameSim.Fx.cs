using UnityEngine;

namespace Ilsum
{
    // 이펙트/파티클/텍스트 생성 헬퍼 (원본 sparks, dots, text 및 fx.push)
    public sealed partial class GameSim
    {
        public void AddSparks(float x, float y, float ang, int n, float power, float spread)
        {
            for (int i = 0; i < n && parts.Count < 500; i++)
            {
                float a = ang + K.Rnd(-spread, spread), sp = K.Rnd(0.35f, 1f) * power;
                float life = K.Rnd(0.16f, 0.42f);
                var p = _partPool.Get();
                p.x = x; p.y = y; p.vx = Mathf.Cos(a) * sp; p.vy = Mathf.Sin(a) * sp;
                p.life = life; p.max = life; p.drag = 5f; p.kind = 0;
                p.col = K.SparkCols[Random.Range(0, 4)]; p.size = K.Rnd(1.2f, 2.4f);
                parts.Add(p);
            }
        }

        public void AddDots(float x, float y, int n, float power, Color32 col)
        {
            for (int i = 0; i < n && parts.Count < 500; i++)
            {
                float a = K.Rnd(0f, K.TAU), sp = K.Rnd(0.2f, 1f) * power, life = K.Rnd(0.3f, 0.7f);
                var p = _partPool.Get();
                p.x = x; p.y = y; p.vx = Mathf.Cos(a) * sp; p.vy = Mathf.Sin(a) * sp;
                p.life = life; p.max = life; p.drag = 4f; p.kind = 1;
                p.col = col; p.size = K.Rnd(1.5f, 3.5f);
                parts.Add(p);
            }
        }

        public void AddText(float x, float y, string txt, Color32 col, float size)
        {
            var t = _textPool.Get();
            t.x = x + K.Rnd(-8f, 8f); t.y = y; t.txt = txt; t.col = col; t.size = size;
            t.life = 0.8f; t.max = 0.8f; t.vy = -48f; t.slot = -1;
            texts.Add(t);
        }

        public void AddRing(float x, float y, float r0, float r1, float life, Color32 col, float w, Body owner = null)
        {
            var f = _fxPool.Get();
            f.k = FxKind.Ring; f.owner = owner; f.x = x; f.y = y; f.r0 = r0; f.r1 = r1;
            f.life = life; f.age = 0f; f.col = col; f.w = w; f.big = false;
            fx.Add(f);
        }

        void AddArc(Body owner, float ang, float span, float R, float sgn, float life, Color32 col, float w)
        {
            var f = _fxPool.Get();
            f.k = FxKind.Arc; f.owner = owner; f.ang = ang; f.span = span; f.R = R; f.sgn = sgn;
            f.age = 0f; f.life = life; f.col = col; f.w = w; f.big = false;
            fx.Add(f);
        }

        void AddLine(Body owner, float ang, float L, float life, Color32 col, float w)
        {
            var f = _fxPool.Get();
            f.k = FxKind.Line; f.owner = owner; f.ang = ang; f.L = L;
            f.age = 0f; f.life = life; f.col = col; f.w = w; f.big = false;
            fx.Add(f);
        }

        void AddBurst(float x, float y, float life, bool big)
        {
            var f = _fxPool.Get();
            f.k = FxKind.Burst; f.owner = null; f.x = x; f.y = y; f.age = 0f; f.life = life; f.big = big;
            fx.Add(f);
        }

        void AddAfter(float x, float y)
        {
            var a = _afterPool.Get();
            a.x = x; a.y = y; a.life = 0.3f; a.max = 0.3f;
            afters.Add(a);
        }
    }
}
