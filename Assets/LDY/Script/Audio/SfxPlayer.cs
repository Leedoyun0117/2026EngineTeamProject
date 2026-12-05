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
            // 동시 수는 실제로 들리는 길이로 센다(재생 구간이 있으면 maxDuration + fadeOut).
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
                // PlayOneShot은 시작 위치를 못 바꾸고 따로 멈출 수도 없어 clip으로 재생한다.
                source.clip = clip;
                source.volume = volume;
                source.time = SfxTrim.ClampOffset(entry.startOffset, clip.length);
                source.Play();
                if (entry.maxDuration > 0f)
                    _trimmed.Add(new Trimmed(source, Time.unscaledTime, volume, entry.maxDuration, entry.fadeOut));
            }
            else {
                // 구간 재생에 썼던 소스일 수 있으니 볼륨을 되돌린다(PlayOneShot 볼륨은 source.volume에 곱해진다).
                source.volume = 1f;
                source.PlayOneShot(clip, volume);
            }

            DbgPlayed(key, clip, volume, source);
        }

        // 일시정지(timeScale 0)에도 소스는 울리므로 실제 시간으로 줄인다.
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
