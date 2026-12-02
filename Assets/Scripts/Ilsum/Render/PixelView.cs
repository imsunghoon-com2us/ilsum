using UnityEngine;

namespace Ilsum
{
    /// <summary>
    /// 픽셀 퍼펙트 월드 뷰. 월드를 "디바이스 해상도" RenderTexture 에 그리고 1:1 로 보여준다.
    ///  - 도트 1칸(월드 K.WorldPerPx) = 정수 k 디바이스 픽셀 → 스프라이트는 point 샘플링으로 또렷한 정사각 도트
    ///  - 도트가 아닌 요소(무기·이펙트·빛무리·그림자·파티클)는 도트 격자에 갇히지 않고 디바이스 해상도로 매끈하게 그려진다
    ///  - 카메라는 디바이스 픽셀 격자에 스냅 → 별도 이미지 보정 없이 스크롤이 부드럽다
    /// (이전에는 도트 1칸 = RT 1픽셀의 저해상도 RT 를 k 배 확대해 모든 요소가 굵은 도트로 뭉개졌다.)
    /// </summary>
    public sealed class PixelView
    {
        public RenderTexture RT { get; private set; }
        /// <summary>도트 한 칸이 차지하는 디바이스 픽셀 수 (정수). RT 는 도트 한 칸당 K_ x K_ 텍셀을 가진다.</summary>
        public int K_ { get; private set; } = 2;
        /// <summary>화면을 덮는 도트 격자의 크기 (도트 단위). RT 텍셀 크기는 Width*K_ x Height*K_</summary>
        public int Width { get; private set; }
        public int Height { get; private set; }

        /// <summary>(호환용) 월드 이미지 보정량. RT 가 디바이스 해상도라 항상 0.</summary>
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

            // 화면을 덮도록 올림 + 여분 1도트(양쪽), 중앙 정렬을 위해 짝수로 맞춘다.
            int w = Mathf.CeilToInt((float)sw / k) + 2, h = Mathf.CeilToInt((float)sh / k) + 2;
            w += w & 1; h += h & 1;
            Width = w; Height = h;

            if (RT != null) { cam.targetTexture = null; RT.Release(); Object.Destroy(RT); }
            // URP 렌더 그래프는 출력 RT 에 깊이 버퍼를 요구한다 (경고 방지, 16비트면 충분)
            RT = new RenderTexture(w * k, h * k, 16, RenderTextureFormat.ARGB32)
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

        /// <summary>월드 크기(세로 반)와 카메라 위치(디바이스 픽셀 스냅, 흔들림은 도트 단위 정수)를 적용한다.</summary>
        public void Apply(Camera cam, float simCamX, float simCamY, float shk)
        {
            float px = Ilsum.K.WorldPerPx;
            cam.orthographicSize = Height * 0.5f * px;

            // 흔들림은 도트 정수 단위로만 (shk 는 CSS px) — 칙칙 끊기는 레트로 느낌 유지
            float shakePx = shk / CssPerPx;
            int ox = Mathf.RoundToInt((Random.value - 0.5f) * 2f * shakePx);
            int oy = Mathf.RoundToInt((Random.value - 0.5f) * 2f * shakePx);

            float cx = simCamX - ox * px, cy = -simCamY + oy * px;      // 원하는 연속 카메라 위치 (월드, y 위가 +)
            float unit = px / K_;                                       // 디바이스 픽셀 1칸의 월드 크기
            cam.transform.position = new Vector3(Mathf.Round(cx / unit) * unit, Mathf.Round(cy / unit) * unit, -10f);
            ImageOffsetCss = Vector2.zero;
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
