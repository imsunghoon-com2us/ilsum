using System;
using UnityEngine;

namespace Ilsum
{
    /// <summary>
    /// 원본의 Web Audio 합성(noise/tone/metal)을 오프라인으로 렌더링해 AudioClip 으로 만든다.
    /// 오디오 파일이 필요 없고 WebGL 에서도 동일하게 동작한다 (스레드/OnAudioFilterRead 미사용).
    /// </summary>
    public sealed class SfxSynth
    {
        public const int SampleRate = 32000;
        const float Master = 0.7f;

        enum Wave { Sine, Square, Saw, Triangle }
        enum Filt { Bandpass, Lowpass, Highpass }

        readonly float[] _buf;
        readonly System.Random _rng = new System.Random(20260401);

        SfxSynth(float seconds) { _buf = new float[Mathf.CeilToInt(seconds * SampleRate)]; }

        static Wave ParseWave(string s)
        {
            return s == "square" ? Wave.Square : s == "sawtooth" ? Wave.Saw : s == "triangle" ? Wave.Triangle : Wave.Sine;
        }

        static Filt ParseFilt(string s)
        {
            return s == "lowpass" ? Filt.Lowpass : s == "highpass" ? Filt.Highpass : Filt.Bandpass;
        }

        // ───────── 기본 블록 ─────────
        /// <summary>필터링된 노이즈. 필터 주파수는 f0→f1 로 지수 스윕, 게인은 25% 지점까지 상승 후 감쇠.</summary>
        void Noise(float dur, float f0, float f1, float q, float vol, string type = "bandpass", float delay = 0f)
        {
            var ft = ParseFilt(type);
            int start = Mathf.RoundToInt(delay * SampleRate);
            int n = Mathf.RoundToInt(dur * SampleRate);
            f1 = Mathf.Max(30f, f1);
            float qLin = ft == Filt.Bandpass ? q : Mathf.Pow(10f, q / 20f);   // WebAudio: LP/HP 의 Q 는 dB
            float x1 = 0, x2 = 0, y1 = 0, y2 = 0;
            float b0 = 0, b1 = 0, b2 = 0, a1 = 0, a2 = 0;
            const float floor = 0.0001f;
            for (int i = 0; i < n && start + i < _buf.Length; i++)
            {
                float t = (float)i / n;
                if ((i & 15) == 0)
                {
                    float f = Mathf.Min(f0 * Mathf.Pow(f1 / f0, t), SampleRate * 0.45f);
                    float w0 = K.TAU * f / SampleRate, cs = Mathf.Cos(w0), sn = Mathf.Sin(w0);
                    float alpha = sn / (2f * qLin);
                    float a0 = 1f + alpha;
                    if (ft == Filt.Bandpass) { b0 = alpha; b1 = 0f; b2 = -alpha; }
                    else if (ft == Filt.Lowpass) { b0 = (1f - cs) / 2f; b1 = 1f - cs; b2 = (1f - cs) / 2f; }
                    else { b0 = (1f + cs) / 2f; b1 = -(1f + cs); b2 = (1f + cs) / 2f; }
                    a1 = -2f * cs / a0; a2 = (1f - alpha) / a0;
                    b0 /= a0; b1 /= a0; b2 /= a0;
                }
                float x = (float)(_rng.NextDouble() * 2.0 - 1.0);
                float y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                float env = t < 0.25f
                    ? floor * Mathf.Pow(vol / floor, t / 0.25f)
                    : vol * Mathf.Pow(floor / vol, (t - 0.25f) / 0.75f);
                _buf[start + i] += y * env;
            }
        }

        /// <summary>오실레이터. to&gt;0 이면 f→to 로 지수 스윕, 게인은 vol→0.0001 지수 감쇠.</summary>
        void Tone(float f, float dur, string wave, float vol, float to = 0f, float delay = 0f)
        {
            var w = ParseWave(wave);
            int start = Mathf.RoundToInt(delay * SampleRate);
            int n = Mathf.RoundToInt(dur * SampleRate);
            float target = Mathf.Max(20f, to);
            float phase = 0f;
            const float floor = 0.0001f;
            for (int i = 0; i < n && start + i < _buf.Length; i++)
            {
                float t = (float)i / n;
                float freq = to > 0f ? f * Mathf.Pow(target / f, t) : f;
                float dt = freq / SampleRate;
                float s;
                switch (w)
                {
                    case Wave.Square: s = (phase < 0.5f ? 1f : -1f) + Blep(phase, dt) - Blep((phase + 0.5f) % 1f, dt); break;
                    case Wave.Saw: s = (2f * phase - 1f) - Blep(phase, dt); break;
                    case Wave.Triangle: s = 4f * Mathf.Abs(phase - 0.5f) - 1f; break;
                    default: s = Mathf.Sin(phase * K.TAU); break;
                }
                phase += dt; if (phase >= 1f) phase -= 1f;
                _buf[start + i] += s * vol * Mathf.Pow(floor / vol, t);
            }
        }

        // PolyBLEP: 사각/톱니파의 에일리어싱 완화
        static float Blep(float t, float dt)
        {
            if (t < dt) { t /= dt; return t + t - t * t - 1f; }
            if (t > 1f - dt) { t = (t - 1f) / dt; return t * t + t + t + 1f; }
            return 0f;
        }

        void Metal(float baseF, float dur, float vol, float[] ratios)
        {
            for (int i = 0; i < ratios.Length; i++)
                Tone(baseF * ratios[i], dur * (1f - i * 0.1f), "sine", vol / (1f + i * 0.6f));
        }

        AudioClip ToClip(string name)
        {
            for (int i = 0; i < _buf.Length; i++) _buf[i] = (float)Math.Tanh(_buf[i] * Master);   // 컴프레서 대용 소프트 리미터
            var clip = AudioClip.Create(name, _buf.Length, 1, SampleRate, false);
            clip.SetData(_buf, 0);
            return clip;
        }

        static readonly float[] RHit = { 1f, 2.76f, 5.4f, 8.9f };
        static readonly float[] RParry = { 1f, 2.32f, 4.1f, 6.7f };
        static readonly float[] RBoss = { 1f, 2.4f, 4f };

        // ───────── 효과음 레시피 (원본 sfx 객체) ─────────
        public static AudioClip Build(SfxId id)
        {
            var s = new SfxSynth(1.2f);
            switch (id)
            {
                case SfxId.Swing0: s.Noise(0.19f, 500, 2800, 1.2f, 0.5f); break;
                case SfxId.Swing1: s.Noise(0.17f, 900, 3600, 1.4f, 0.55f); break;
                case SfxId.Swing2: s.Noise(0.34f, 260, 2200, 1.1f, 0.8f); s.Noise(0.3f, 120, 600, 0.8f, 0.5f, "lowpass"); break;
                case SfxId.HitLight:
                    s.Noise(0.07f, 6000, 1800, 2f, 0.7f); s.Metal(680, 0.16f, 0.22f, RHit); s.Tone(150, 0.11f, "triangle", 0.45f, 45); break;
                case SfxId.HitHeavy:
                    s.Noise(0.07f, 6000, 1800, 2f, 0.7f); s.Metal(380, 0.28f, 0.3f, RHit); s.Tone(95, 0.2f, "triangle", 0.7f, 45); break;
                case SfxId.Parry:
                    s.Noise(0.04f, 9500, 4500, 1f, 0.8f, "highpass"); s.Metal(1650, 0.8f, 0.34f, RParry);
                    s.Tone(3300, 0.5f, "sine", 0.14f); s.Tone(4950, 0.35f, "sine", 0.07f, 0, 0.01f); break;
                case SfxId.Dash: s.Noise(0.24f, 3200, 400, 0.8f, 0.5f); break;
                case SfxId.Hurt: s.Tone(170, 0.28f, "sawtooth", 0.45f, 55); s.Noise(0.18f, 900, 180, 0.7f, 0.55f, "lowpass"); break;
                case SfxId.Kill: s.Tone(220, 0.22f, "sawtooth", 0.28f, 60); s.Noise(0.14f, 2400, 300, 0.9f, 0.4f); break;
                case SfxId.BossDie:
                    s.Tone(110, 1f, "sawtooth", 0.5f, 30); s.Noise(0.9f, 2000, 80, 0.7f, 0.6f, "lowpass"); s.Metal(300, 0.9f, 0.3f, RBoss); break;
                case SfxId.Warn: s.Tone(300, 0.13f, "square", 0.07f, 210); break;
                case SfxId.Tick: s.Tone(1700, 0.05f, "square", 0.09f); break;
                case SfxId.Boss: s.Tone(68, 0.9f, "sawtooth", 0.45f, 38); s.Noise(0.7f, 400, 60, 0.6f, 0.35f, "lowpass"); break;
                case SfxId.Coin: s.Tone(1320, 0.07f, "square", 0.07f); s.Tone(1980, 0.1f, "square", 0.07f, 0, 0.05f); break;
                case SfxId.Up:
                    {
                        float[] fs = { 523, 659, 784, 1047 };
                        for (int i = 0; i < fs.Length; i++) s.Tone(fs[i], 0.14f, "triangle", 0.2f, 0, i * 0.06f);
                        break;
                    }
                case SfxId.Deny: s.Tone(160, 0.12f, "square", 0.12f, 120); break;
                case SfxId.Slam: s.Tone(80, 0.3f, "sine", 0.7f, 40); s.Noise(0.2f, 900, 120, 0.6f, 0.5f, "lowpass"); break;
                case SfxId.Spawn: s.Tone(520, 0.14f, "sine", 0.05f, 900); break;
            }
            return s.ToClip(id.ToString());
        }
    }
}
