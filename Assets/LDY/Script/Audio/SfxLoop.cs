using System.Collections.Generic;
using LDY.Audio.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.Audio {
    // 루프 SFX 하나. 전용 GameObject를 따로 둬서 주인이 사라져도 페이드아웃 끝낸 뒤 스스로 파괴
    // 클립·볼륨·믹서 그룹은 SoundBank 엔트리 기준(엔트리 volume × masterVolume × Gain)
    // timeScale 0(일시정지·Alt) 동안은 무음, 페이드는 실시간 기준
    public sealed class SfxLoop : MonoBehaviour {
        private static readonly HashSet<SfxKey> Warned = new HashSet<SfxKey>();

        private AudioSource _source;
        private SfxEntry _entry;
        private SoundBank _bank;
        private float _current;
        private bool _released;
        private bool _started;

        public bool Active { get; set; }
        // 거리 감쇠 등 주인이 정하는 0~1 배율
        public float Gain { get; set; } = 1f;
        public float FadeIn { get; set; } = 0.05f;
        public float FadeOut { get; set; } = 0.1f;

        // 첫 재생은 StartTime부터, LoopEnd(>StartTime)에 닿으면 StartTime으로 복귀
        // 앞 무음·뒤 빈 구간 건너뛰기용. 멈췄다 다시 켜면 되감지 않고 이어서 재생
        public float StartTime { get; set; }
        public float LoopEnd { get; set; }

        // 원본이 너무 작은 클립용 증폭 배율(1 = 없음). AudioSource.volume 상한이 1이라 그 위는 필터로 처리
        public float Boost {
            get => _boost != null ? _boost.Gain : 1f;
            set {
                if (value <= 1f && _boost == null)
                    return;
                if (_boost == null)
                    _boost = gameObject.AddComponent<SfxLoopBoost>();
                _boost.Gain = Mathf.Max(0f, value);
            }
        }

        private SfxLoopBoost _boost;

        // 진단용 상태 한 줄
        public string DebugState =>
            _source == null
                ? "source=없음"
                : $"목표={(Active ? Mathf.Clamp01(Gain) : 0f):0.00} 현재vol={_source.volume:0.00} isPlaying={_source.isPlaying} " +
                  $"time={_source.time:0.00} spatial={_source.spatialBlend:0} mute={_source.mute} boost={Boost:0.0} timeScale={Time.timeScale:0.##}";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Warned.Clear();

        // 뱅크·클립 없으면 null(키당 경고 1회). owner 씬에 생성돼 씬과 함께 정리됨
        public static SfxLoop Create(SfxKey key, Component owner) {
            var bank = Resources.Load<SoundBank>(SoundBank.ResourcePath);
            if (bank == null || !bank.TryGet(key, out var entry) || entry.clips == null || entry.clips.Length == 0 || entry.clips[0] == null) {
                if (Warned.Add(key))
                    Debug.LogWarning($"[SfxLoop] {key}: SoundBank에 클립이 없다. LDY/Audio/Add SFX2 Loops (Apply) 필요");
                return null;
            }

            var go = new GameObject($"[SfxLoop {key}]");
            if (owner != null && owner.gameObject.scene.IsValid())
                SceneManager.MoveGameObjectToScene(go, owner.gameObject.scene);
            if (owner != null)
                go.transform.position = owner.transform.position;

            var loop = go.AddComponent<SfxLoop>();
            loop.Init(bank, entry);
            DbgCreated(key, entry, bank);
            return loop;
        }

        private void Init(SoundBank bank, SfxEntry entry) {
            _bank = bank;
            _entry = entry;
            _source = gameObject.AddComponent<AudioSource>();
            _source.clip = entry.clips[0];
            _source.loop = true;
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = 0f;
            _source.outputAudioMixerGroup = bank.mixerGroup;
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private static void DbgCreated(SfxKey key, SfxEntry entry, SoundBank bank) {
            Debug.Log($"[SfxDbg] {key} → 루프 생성 clip={entry.clips[0].name} vol={entry.volume * bank.masterVolume:0.00} " +
                      $"group={(bank.mixerGroup != null ? bank.mixerGroup.name : "없음")}");
        }

        // 페이드아웃 후 자가 파괴. 이후 Active는 무시
        public void Release() {
            _released = true;
            Active = false;
        }

        private void Update() {
            if (_source == null)
                return;

            var target = Active && !_released && Time.timeScale > 0f ? Mathf.Clamp01(Gain) : 0f;
            _current = LoopGain.Step(_current, target, Time.unscaledDeltaTime, FadeIn, FadeOut);
            _source.volume = Mathf.Clamp01(_current * _entry.volume * _bank.masterVolume);

            if (_current > 0f) {
                if (!_started) {
                    _source.Play();
                    // Play() 다음에 time을 줘야 그 위치에서 시작함
                    if (StartTime > 0f && StartTime < _source.clip.length)
                        _source.time = StartTime;
                    _started = true;
                }
                else if (!_source.isPlaying) {
                    _source.UnPause();
                }

                KeepInRange();
            }
            else {
                if (_released) {
                    Destroy(gameObject);
                    return;
                }

                if (_source.isPlaying)
                    _source.Pause();
            }
        }

        // 구간 끝을 넘었거나 클립 끝에서 자연스럽게 0으로 돌았으면 StartTime으로
        private void KeepInRange() {
            if (!_source.isPlaying || StartTime <= 0f && LoopEnd <= 0f)
                return;

            var t = _source.time;
            var end = LoopEnd > StartTime ? Mathf.Min(LoopEnd, _source.clip.length) : _source.clip.length;
            if (t >= end || t < StartTime)
                _source.time = StartTime;
        }
    }
}
