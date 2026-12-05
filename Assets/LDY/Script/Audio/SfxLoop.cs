using System.Collections.Generic;
using LDY.Audio.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.Audio {
    // 루프 효과음 하나. 자기 GameObject를 따로 가져서, 주인이 사라져도 페이드아웃을 마친 뒤 스스로 없어진다.
    // 클립·볼륨·믹서 그룹은 SoundBank 엔트리에서 읽는다(엔트리 volume × masterVolume × Gain).
    // timeScale 0(일시정지·Alt 정지) 동안은 무음으로 내려가고, 페이드는 실제 시간으로 잰다.
    public sealed class SfxLoop : MonoBehaviour {
        private static readonly HashSet<SfxKey> Warned = new HashSet<SfxKey>();

        private AudioSource _source;
        private SfxEntry _entry;
        private SoundBank _bank;
        private float _current;
        private bool _released;
        private bool _started;

        public bool Active { get; set; }
        // 0~1. 거리 감쇠 등 주인이 정하는 배율.
        public float Gain { get; set; } = 1f;
        public float FadeIn { get; set; } = 0.05f;
        public float FadeOut { get; set; } = 0.1f;

        // 재생 구간(초). 처음 재생은 StartTime에서 시작하고, LoopEnd(>StartTime)에 닿으면 StartTime으로 돌아간다.
        // 앞 무음·뒤쪽 빈 구간을 건너뛸 때 쓴다. 멈췄다 다시 켜면 처음으로 되감지 않고 이어서 재생한다.
        public float StartTime { get; set; }
        public float LoopEnd { get; set; }

        // 원본이 너무 작은 클립용 신호 증폭(배율, 1이면 없음). AudioSource.volume은 1이 상한이라 그 위는 필터로 올린다.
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

        // 진단용 현재 상태 한 줄.
        public string DebugState =>
            _source == null
                ? "source=없음"
                : $"목표={(Active ? Mathf.Clamp01(Gain) : 0f):0.00} 현재vol={_source.volume:0.00} isPlaying={_source.isPlaying} " +
                  $"time={_source.time:0.00} spatial={_source.spatialBlend:0} mute={_source.mute} boost={Boost:0.0} timeScale={Time.timeScale:0.##}";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Warned.Clear();

        // 뱅크나 클립이 없으면 null(키마다 한 번만 경고). owner의 씬에 만들어 씬과 함께 정리된다.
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

        // 페이드아웃 후 스스로 파괴. 이후 Active는 무시된다.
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
                    // Play() 뒤에 time을 정해야 그 위치에서 시작한다.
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

        // 구간 끝을 넘었거나 클립 끝에서 자연스럽게 0으로 돌았으면 StartTime으로.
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
