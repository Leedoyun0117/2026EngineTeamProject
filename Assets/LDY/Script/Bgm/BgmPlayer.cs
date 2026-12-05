using LDY.Flow;
using LDY.Flow.Core;
using UnityEngine;

namespace LDY.Bgm {
    // 월드별 배경음. 첫 씬이 로드되기 전에 스스로 만들어지고 씬을 넘어 남는다(씬 수정 없음).
    // 지금 스테이지(SceneFlow.CurrentStageId)의 월드를 카탈로그에서 읽어 곡을 고른다.
    // 같은 곡이면 그대로 이어서 재생(같은 월드 안 이동·재시작), 다른 곡이면 크로스페이드.
    // 스테이지가 아닌 씬(타이틀·선택 화면)에서는 자기 곡만 줄여 끄고, 다른 오디오는 건드리지 않는다.
    public sealed class BgmPlayer : MonoBehaviour {
        private static BgmPlayer _instance;
        private static bool _warned;

        private readonly AudioSource[] _sources = new AudioSource[2];
        private BgmLibrary _library;
        private int _active;
        private AudioClip _target;
        private float _fade = 1f;
        private float _inFrom;
        private float _outFrom;
        private string _lastId;
        private int _world;

        // 지금 고른 월드(스테이지 밖이면 0)
        public static int World => _instance != null ? _instance._world : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() {
            _instance = null;
            _warned = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap() {
            if (_instance != null) return;
            var library = Resources.Load<BgmLibrary>(BgmLibrary.ResourcePath);
            if (library == null) {
                if (!_warned) {
                    _warned = true;
                    Debug.LogWarning("[BgmPlayer] Resources/" + BgmLibrary.ResourcePath +
                                     " 이 없다. 배경음이 나지 않는다. LDY/Audio/Setup BGM (Apply) 실행 필요");
                }

                return;
            }

            var go = new GameObject("[LDY BgmPlayer]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<BgmPlayer>();
            _instance.Init(library);
        }

        private void Init(BgmLibrary library) {
            _library = library;
            for (var i = 0; i < _sources.Length; i++) {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0f;
                source.priority = 0;
                source.volume = 0f;
                // 일시정지(timeScale 0)·AudioListener.pause 중에도 끊기지 않는다.
                source.ignoreListenerPause = true;
                source.outputAudioMixerGroup = library.mixerGroup;
                _sources[i] = source;
            }
        }

        private void OnDestroy() {
            if (_instance == this) _instance = null;
        }

        private void Update() {
            _world = CurrentWorld();
            var clip = _library.ClipFor(_world);
            if (clip != _target) SwitchTo(clip);
            StepFade();
        }

        // 카탈로그 기준. 항목이 없으면 id("2-3")의 앞 숫자. 스테이지 밖이면 0.
        private int CurrentWorld() {
            var flow = SceneFlow.Instance;
            var id = flow != null ? flow.CurrentStageId : null;
            if (id == _lastId) return _world;
            _lastId = id;
            if (string.IsNullOrEmpty(id)) return 0;
            var entry = flow.Catalog != null ? flow.Catalog.Find(id) : null;
            if (entry != null && entry.world > 0) return entry.world;
            return StageNaming.TryParse(id, out var world, out _) ? world : 0;
        }

        private void SwitchTo(AudioClip clip) {
            _target = clip;
            var current = _sources[_active];
            var other = _sources[1 - _active];

            // 페이드 도중 직전 곡으로 되돌아가면 처음부터 다시 틀지 않고 그 소스를 다시 키운다.
            if (clip != null && other.clip == clip && other.isPlaying) {
                _active = 1 - _active;
                _inFrom = other.volume;
                _outFrom = current.volume;
                _fade = 0f;
                return;
            }

            // 소리가 큰 쪽은 줄여 보내고, 작은 쪽을 비워 새 곡에 쓴다(곡이 없으면 비운 채 둔다 = 무음).
            var loud = current.volume >= other.volume ? _active : 1 - _active;
            var quiet = _sources[1 - loud];
            quiet.Stop();
            quiet.clip = clip;
            quiet.volume = 0f;
            if (clip != null) quiet.Play();
            _active = 1 - loud;
            _inFrom = 0f;
            _outFrom = _sources[loud].volume;
            _fade = 0f;
        }

        private void StepFade() {
            var target = _library.volume;
            var incoming = _sources[_active];
            var outgoing = _sources[1 - _active];
            var seconds = _library.crossfadeSeconds;
            _fade = seconds <= 0f ? 1f : Mathf.Min(1f, _fade + Time.unscaledDeltaTime / seconds);

            incoming.volume = _target != null ? Mathf.Lerp(_inFrom, target, _fade) : 0f;
            outgoing.volume = Mathf.Lerp(_outFrom, 0f, _fade);

            if (_fade < 1f) return;
            if (outgoing.isPlaying) {
                outgoing.Stop();
                outgoing.clip = null;
            }

            if (_target == null && incoming.isPlaying) {
                incoming.Stop();
                incoming.clip = null;
            }
        }
    }
}
