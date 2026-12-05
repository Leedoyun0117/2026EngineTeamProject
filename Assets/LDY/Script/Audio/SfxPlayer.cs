using System.Collections.Generic;
using LDY.Audio.Core;
using UnityEngine;

namespace LDY.Audio {
    // 효과음 재생 서비스. 첫 씬이 로드되기 전에 스스로 만들어지고 씬을 넘어 남는다(씬 수정 없음).
    // 팀원은 SfxPlayer.Play(SfxKey.ButtonPress); 한 줄이면 된다. 뱅크가 없거나 키에 클립이 없으면 조용히 무시한다.
    public sealed partial class SfxPlayer : MonoBehaviour {
        private const int PoolSize = 16;

        private static SfxPlayer _instance;
        private static bool _warned;

        private readonly PlaybackGate _gate = new PlaybackGate();
        private readonly Dictionary<SfxKey, int> _last = new Dictionary<SfxKey, int>();
        private readonly List<AudioSource> _pool = new List<AudioSource>(PoolSize);
        private SoundBank _bank;
        private int _next;

        public static bool Ready => _instance != null && _instance._bank != null;

        public static void Play(SfxKey key) {
            if (key == SfxKey.None)
                return;

            var player = Instance();
            if (player != null)
                player.PlayInternal(key, 1f);
            else
                DbgNoPlayer(key);
        }

        // 볼륨 배율(0~1)을 더 줄이고 싶을 때(예: 잦은 소리를 작게).
        public static void Play(SfxKey key, float volumeScale) {
            if (key == SfxKey.None)
                return;

            var player = Instance();
            if (player != null)
                player.PlayInternal(key, Mathf.Clamp01(volumeScale));
            else
                DbgNoPlayer(key);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() {
            _instance = null;
            _warned = false;
            _noPlayerLoggedAt = -100f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap() => Instance();

        private static SfxPlayer Instance() {
            if (_instance != null)
                return _instance;

            var bank = Resources.Load<SoundBank>(SoundBank.ResourcePath);
            if (bank == null) {
                if (!_warned) {
                    _warned = true;
                    Debug.LogWarning("[SfxPlayer] Resources/" + SoundBank.ResourcePath + " 뱅크가 없다. 효과음이 나지 않는다. LDY/Audio/Build Sound Bank 실행 필요");
                }

                return null;
            }

            var go = new GameObject("[LDY SfxPlayer]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<SfxPlayer>();
            _instance.Init(bank);
            return _instance;
        }

        private void Init(SoundBank bank) {
            _bank = bank;
            for (var i = 0; i < PoolSize; i++) {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
                // timeScale 0(일시정지·Alt 정지)이나 AudioListener.pause 중에도 메뉴 소리가 난다.
                source.ignoreListenerPause = true;
                source.outputAudioMixerGroup = bank.mixerGroup;
                _pool.Add(source);
            }
        }

        private void PlayInternal(SfxKey key, float volumeScale) {
            DbgEnvironment();
            if (!OnScreenSources.AllowPlay(key)) {
                DbgBlocked(key, "화면 밖 대포");
                return;
            }

            if (!_bank.TryGet(key, out var entry)) {
                DbgBlocked(key, "뱅크에 키 없음");
                return;
            }

            if (entry.clips == null || entry.clips.Length == 0) {
                DbgBlocked(key, "클립 비어 있음");
                return;
            }

            _last.TryGetValue(key, out var last);
            if (!_last.ContainsKey(key))
                last = -1;
            var index = ClipPicker.Pick(entry.clips.Length, last, Random.value);
            var clip = index >= 0 ? entry.clips[index] : null;
            if (clip == null) {
                DbgBlocked(key, "클립 참조 깨짐(null)");
                return;
            }

            // timeScale과 무관하게 실제 시간으로 간격을 잰다.
            if (!_gate.TryPlay((int)key, Time.unscaledTime, SfxTuning.VoiceSeconds(key, clip.length),SfxTuning.MinInterval(key, entry.minInterval), entry.maxVoices)) {
                DbgBlocked(key, entry.maxVoices > 0 && _gate.Active((int)key, Time.unscaledTime) >= entry.maxVoices ? "동시 수 제한" : "최소 간격");
                return;
            }

            var source = Free();
            if (source == null) {
                DbgBlocked(key, "빈 AudioSource 없음");
                return;
            }

            _last[key] = index;
            source.pitch = 1f + Random.Range(-entry.pitchVariance, entry.pitchVariance);
            var volume = Mathf.Clamp01(entry.volume * _bank.masterVolume * volumeScale * SfxTuning.VolumeScale(key));
            source.PlayOneShot(clip, volume);
            DbgPlayed(key, clip, volume, source);
        }

        private AudioSource Free() {
            for (var i = 0; i < _pool.Count; i++) {
                var source = _pool[(_next + i) % _pool.Count];
                if (source.isPlaying)
                    continue;

                _next = (_next + i + 1) % _pool.Count;
                return source;
            }

            return null;
        }
    }
}
