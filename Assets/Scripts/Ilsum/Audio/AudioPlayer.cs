using UnityEngine;

namespace Ilsum
{
    /// <summary>합성한 효과음 클립을 보관하고 재생한다.</summary>
    public sealed class AudioPlayer
    {
        readonly AudioSource _src;
        readonly AudioClip[] _clips;
        float _lastCoin = -1f;

        public AudioPlayer(GameObject host)
        {
            _src = host.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.spatialBlend = 0f;
            var ids = (SfxId[])System.Enum.GetValues(typeof(SfxId));
            _clips = new AudioClip[ids.Length];
            for (int i = 0; i < ids.Length; i++) _clips[i] = SfxSynth.Build(ids[i]);
        }

        public void Play(SfxId id)
        {
            if (id == SfxId.Coin)
            {
                // 코인 소리는 50ms 이내 중복 재생 금지 (원본 동일)
                float now = Time.unscaledTime;
                if (now - _lastCoin < 0.05f) return;
                _lastCoin = now;
            }
            _src.PlayOneShot(_clips[(int)id]);
        }
    }
}
