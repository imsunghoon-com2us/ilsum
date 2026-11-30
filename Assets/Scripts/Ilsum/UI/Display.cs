using System.Runtime.InteropServices;
using UnityEngine;

namespace Ilsum
{
    /// <summary>
    /// 화면 크기/스케일. 원본은 CSS px 기준으로 레이아웃되므로, 모든 UI/입력/카메라를 "CSS px" 단위로 환산한다.
    /// WebGL 빌드에서는 브라우저 CSS 폭으로 정확한 스케일(devicePixelRatio)을 구하고, 그 외에는 1로 둔다.
    /// </summary>
    public static class Display
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern float Ilsum_CssWidth();
#endif

        /// <summary>디바이스 픽셀 / CSS 픽셀</summary>
        public static float Scale = 1f;
        /// <summary>화면 크기 (CSS px)</summary>
        public static float W = 440f, H = 800f;
        /// <summary>월드 확대율 (원본 S). 화면 짧은 변 기준 0.7~1.7</summary>
        public static float S = 1f;
        /// <summary>safe-area 여백 (CSS px)</summary>
        public static float SafeTop, SafeBottom;

        public static void Refresh()
        {
            float scale = 1f;
#if UNITY_WEBGL && !UNITY_EDITOR
            float cssW = Ilsum_CssWidth();
            if (cssW > 1f) scale = Mathf.Clamp(Screen.width / cssW, 0.5f, 4f);
#endif
            Scale = scale;
            W = Screen.width / scale;
            H = Screen.height / scale;
            S = Mathf.Clamp(Mathf.Min(W, H) / 440f, 0.7f, 1.7f);
            var sa = Screen.safeArea;
            SafeBottom = sa.yMin / scale;
            SafeTop = (Screen.height - sa.yMax) / scale;
        }

        /// <summary>Unity 화면 좌표(좌하단 원점, 디바이스 px) → CSS 좌표(좌상단 원점).</summary>
        public static Vector2 ToCss(Vector2 screenPos)
        {
            return new Vector2(screenPos.x / Scale, (Screen.height - screenPos.y) / Scale);
        }
    }
}
