using UnityEngine;

namespace Ilsum
{
    /// <summary>
    /// 픽셀 퍼펙트 월드 뷰. 월드를 저해상도 RenderTexture 에 그리고 point 필터로 정수배 확대해 보여준다.
    ///  - 월드 1픽셀 = K.WorldPerPx 고정 → 스프라이트 크기가 충돌 크기와 항상 일치
    ///  - 화면 확대 배수 k(디바이스 px / RT px)는 정수 (원본의 S 스케일에 가장 가깝게 양자화)
    ///  - 카메라는 픽셀 격자에 스냅하고, 남는 소수점 이동분은 확대된 이미지를 디바이스 픽셀 단위로 밀어 보정한다
    ///    → 스프라이트는 또렷하게 유지하면서 배경 스크롤은 끊기지 않고 부드럽다(서브픽셀 스크롤).
    /// 필 레이트(가산 블렌드 오버드로우)가 크게 줄어 모바일 성능에도 유리하다.
    /// </summary>
    public sealed class PixelView
    {
        public RenderTexture RT { get; private set; }
        /// <summary>RT 한 픽셀이 차지하는 디바이스 픽셀 수 (정수)</summary>
        public int K_ { get; private set; } = 2;
        public int Width { get; private set; }
        public int Height { get; private set; }

        /// <summary>서브픽셀 스크롤 보정: 월드 이미지를 밀어야 하는 양 (CSS px, UI 좌표계 y 위가 +)</summary>
        public Vector2 ImageOffsetCss { get; private set; }

        int _lastScreenW = -1, _lastScreenH = -1, _lastK = -1;

        /// <summary>화면 크기/스케일이 바뀌었으면 RT 를 다시 만든다. 바뀌었으면 true.</summary>
        public bool Refresh(Camera cam)
        {
            int sw = Screen.width, sh = Screen.height;
            int k = Mathf.Max(1, Mathf.RoundToInt(Display.S * Display.Scale * Ilsum.K.WorldPerPx));
            if (sw == _lastScreenW && sh == _lastScreenH && k == _lastK && RT != null) return false;
            _lastScreenW = sw; _lastScreenH = sh; _lastK = k;
            K_ = k;

            // 화면을 덮도록 올림 + 서브픽셀 스크롤용 여분 1픽셀(양쪽), 중앙 정렬을 위해 짝수로 맞춘다.
            int w = Mathf.CeilToInt((float)sw / k) + 2, h = Mathf.CeilToInt((float)sh / k) + 2;
            w += w & 1; h += h & 1;
            Width = w; Height = h;

            if (RT != null) { cam.targetTexture = null; RT.Release(); Object.Destroy(RT); }
            // URP 렌더 그래프는 출력 RT 에 깊이 버퍼를 요구한다 (경고 방지, 16비트면 충분)
            RT = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, antiAliasing = 1, useMipMap = false, name = "IlsumPixelRT"
            };
            RT.Create();
            cam.targetTexture = RT;
            return true;
        }

        /// <summary>RT 한 픽셀이 차지하는 CSS 픽셀 수 (HUD 좌표 변환용).</summary>
        public float CssPerPx { get { return K_ / Display.Scale; } }

        float _contX, _contY;   // 화면에 실제로 보이는 연속 카메라 위치(월드, y 위가 +)

        /// <summary>월드 크기(세로 반)와 카메라 위치(픽셀 스냅 + 서브픽셀 보정, 흔들림은 정수 픽셀)를 적용한다.</summary>
        public void Apply(Camera cam, float simCamX, float simCamY, float shk)
        {
            float px = Ilsum.K.WorldPerPx;
            cam.orthographicSize = Height * 0.5f * px;

            // 흔들림은 RT 정수 픽셀 단위로만 (shk 는 CSS px)
            float shakePx = shk / CssPerPx;
            int ox = Mathf.RoundToInt((Random.value - 0.5f) * 2f * shakePx);
            int oy = Mathf.RoundToInt((Random.value - 0.5f) * 2f * shakePx);

            float cx = simCamX - ox * px, cy = -simCamY + oy * px;      // 원하는 연속 카메라 위치 (월드, y 위가 +)
            float sx = Mathf.Round(cx / px) * px, sy = Mathf.Round(cy / px) * px;   // 격자에 스냅한 위치
            cam.transform.position = new Vector3(sx, sy, -10f);

            // 스냅으로 잘려 나간 소수점 이동분(RT 픽셀 단위)만큼 확대 이미지를 반대로 민다
            float fx = (cx - sx) / px, fy = (cy - sy) / px;
            float css = CssPerPx;
            ImageOffsetCss = new Vector2(-fx * css, -fy * css);
            _contX = cx; _contY = cy;
        }

        /// <summary>시뮬레이션 좌표(y 아래) → HUD 캔버스 좌표(CSS px, 화면 중심 원점, y 아래).</summary>
        public Vector2 SimToCss(float simX, float simY)
        {
            float k = CssPerPx / Ilsum.K.WorldPerPx;
            return new Vector2((simX - _contX) * k, (simY - (-_contY)) * k);
        }
    }
}
