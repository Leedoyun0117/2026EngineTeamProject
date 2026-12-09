using System.Collections.Generic;
using LDY.Audio.Core;
using UnityEngine;

namespace LDY.Audio {
    // 첫 씬 로드 전 자가 생성 + DontDestroyOnLoad(씬 수정 없음)
    // 팀원은 SfxPlayer.Play(SfxKey.ButtonPress); 한 줄이면 됨. 뱅크·클립 없으면 조용히 무시
    public sealed partial class SfxPlayer : MonoBehaviour {
        private const int PoolSize = 16;

        private static SfxPlayer _instance;
        private static bool _warned;

        private readonly PlaybackGate _gate = new PlaybackGate();
        private readonly Dictionary<SfxKey, int> _last = new Dictionary<SfxKey, int>();
        private readonly List<AudioSource> _pool = new List<AudioSource>(PoolSize);
        private readonly List<Trimmed> _trimmed = new List<Trimmed>(PoolSize);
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

        // 잦은 소리 등 추가로 줄이고 싶을 때(0~1)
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
                // timeScale 0(일시정지·Alt)·AudioListener.pause 중에도 메뉴 소리는 나야 함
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

            // 간격은 timeScale 무관하게 실시간으로 측정
            // 동시 수는 실제 들리는 길이 기준(구간 있으면 maxDuration + fadeOut)
            var trimmed = SfxTrim.IsTrimmed(entry.startOffset, entry.maxDuration);
            var voiceSeconds = SfxTuning.VoiceSeconds(key, SfxTrim.VoiceSeconds(clip.length, entry.startOffset, entry.maxDuration, entry.fadeOut));
            if (!_gate.TryPlay((int)key, Time.unscaledTime, voiceSeconds, SfxTuning.MinInterval(key, entry.minInterval), entry.maxVoices)) {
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
            Untrack(source);
            if (trimmed) {
                // PlayOneShot은 시작 위치 지정·개별 정지가 안 돼서 clip으로 재생
                source.clip = clip;
                source.volume = volume;
                source.time = SfxTrim.ClampOffset(entry.startOffset, clip.length);
                source.Play();
                if (entry.maxDuration > 0f)
                    _trimmed.Add(new Trimmed(source, Time.unscaledTime, volume, entry.maxDuration, entry.fadeOut));
            }
            else {
                // 구간 재생에 쓰던 소스일 수 있어 볼륨 원복(PlayOneShot 볼륨은 source.volume에 곱해짐)
                source.volume = 1f;
                source.PlayOneShot(clip, volume);
            }

            DbgPlayed(key, clip, volume, source);
        }

        // 일시정지(timeScale 0)에도 소스는 울리니 실시간으로 감쇠
        private void Update() {
            if (_trimmed.Count == 0)
                return;

            var now = Time.unscaledTime;
            for (var i = _trimmed.Count - 1; i >= 0; i--) {
                var t = _trimmed[i];
                if (t.Source == null || !t.Source.isPlaying) {
                    _trimmed.RemoveAt(i);
                    continue;
                }

                var gain = SfxTrim.Gain(now - t.StartedAt, t.MaxDuration, t.FadeOut, out var done);
                if (done) {
                    t.Source.Stop();
                    t.Source.volume = 1f;
                    _trimmed.RemoveAt(i);
                }
                else {
                    t.Source.volume = t.Volume * gain;
                }
            }
        }

        private void Untrack(AudioSource source) {
            for (var i = _trimmed.Count - 1; i >= 0; i--)
                if (_trimmed[i].Source == source)
                    _trimmed.RemoveAt(i);
        }

        private readonly struct Trimmed {
            public Trimmed(AudioSource source, float startedAt, float volume, float maxDuration, float fadeOut) {
                Source = source;
                StartedAt = startedAt;
                Volume = volume;
                MaxDuration = maxDuration;
                FadeOut = fadeOut;
            }

            public AudioSource Source { get; }
            public float StartedAt { get; }
            public float Volume { get; }
            public float MaxDuration { get; }
            public float FadeOut { get; }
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
