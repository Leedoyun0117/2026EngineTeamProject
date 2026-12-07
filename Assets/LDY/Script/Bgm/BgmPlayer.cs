using LDY.Flow;
using LDY.Flow.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.Bgm {
    // 월드별 배경음. 첫 씬 로드 전 자가 생성 + 씬 유지(씬 수정 없음)
    // 곡 선택은 현재 스테이지(SceneFlow.CurrentStageId)의 월드를 카탈로그에서 조회
    // 같은 곡이면 이어서 재생(같은 월드 내 이동·재시작), 다르면 크로스페이드
    // 스테이지 밖이면 화면 곡: 타이틀 씬 경로 → Title 곡, 선택 화면 경로 → Menu 곡
    // (경로 불일치 시 BgmLibrary 추가 씬 이름 목록). 그 외 씬에선 자기 곡만 줄여 끄고 다른 오디오는 손대지 않음
    public sealed class BgmPlayer : MonoBehaviour {
        private static BgmPlayer _instance;
        private static bool _warned;

        private readonly AudioSource[] _sources = new AudioSource[2];
        private BgmLibrary _library;
        private FlowSettings _flowSettings;
        private int _active;
        private AudioClip _target;
        private float _fade = 1f;
        private float _inFrom;
        private float _outFrom;
        private string _lastId;
        private int _world;
        private float _targetVolume;
        private bool _sceneKnown;
        private int _sceneHandle;
        private BgmScreen _sceneScreen;
        private BgmScreen _screen;

        // 스테이지 밖이면 0
        public static int World => _instance != null ? _instance._world : 0;

        // 스테이지 안이거나 판별 불가면 None
        public static BgmScreen ScreenKind =>_instance != null ? _instance._screen : BgmScreen.None;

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
            _instance.Init(library, Resources.Load<FlowSettings>(FlowSettings.ResourcePath));
        }

        private void Init(BgmLibrary library, FlowSettings flowSettings) {
            _library = library;
            _flowSettings = flowSettings;
            _targetVolume = library.volume;
            for (var i = 0; i < _sources.Length; i++) {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0f;
                source.priority = 0;
                source.volume = 0f;
                // 일시정지(timeScale 0)·AudioListener.pause 중에도 끊기지 않게
                source.ignoreListenerPause = true;
                source.outputAudioMixerGroup = library.mixerGroup;
                _sources[i] = source;
            }
        }

        private void OnDestroy() {
            if (_instance == this) _instance = null;
        }

        // 판별 순서: 스테이지(월드 곡) → 타이틀 → 메뉴 → 그 외(무음 페이드아웃)
        private void Update() {
            _world = CurrentWorld();
            AudioClip clip;
            if (_world > 0) {
                _screen = BgmScreen.None;
                clip = _library.ClipFor(_world);
                _targetVolume = _library.volume;
            } else {
                _screen = CurrentScreenKind();
                var track = _library.TrackFor(_screen);
                clip = track?.clip;
                _targetVolume = track != null ? track.volume : _library.volume;
            }

            if (clip != _target) SwitchTo(clip);
            StepFade();
        }

        // 카탈로그 우선, 항목 없으면 id("2-3") 앞 숫자. 스테이지 밖이면 0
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

        // 활성 씬이 바뀔 때만 재판정. FlowSettings 경로 → 라이브러리 추가 씬 이름 순
        private BgmScreen CurrentScreenKind() {
            var scene = SceneManager.GetActiveScene();
            if (_sceneKnown && scene.handle == _sceneHandle) return _sceneScreen;
            _sceneKnown = true;
            _sceneHandle = scene.handle;
            _sceneScreen = ScreenOf(scene);
            return _sceneScreen;
        }

        private BgmScreen ScreenOf(Scene scene) {
            if (_flowSettings != null) {
                if (SamePath(scene.path, _flowSettings.titleScenePath)) return BgmScreen.Title;
                if (SamePath(scene.path, _flowSettings.selectScenePath)) return BgmScreen.Menu;
            }

            return _library.ScreenByExtraName(scene.name);
        }

        private static bool SamePath(string a, string b) =>
            !string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b) &&
            string.Equals(a, b, System.StringComparison.OrdinalIgnoreCase);

        private void SwitchTo(AudioClip clip) {
            _target = clip;
            var current = _sources[_active];
            var other = _sources[1 - _active];

            // 페이드 도중 직전 곡으로 돌아오면 처음부터 다시 틀지 않고 그 소스를 다시 키움
            if (clip != null && other.clip == clip && other.isPlaying) {
                _active = 1 - _active;
                _inFrom = other.volume;
                _outFrom = current.volume;
                _fade = 0f;
                return;
            }

            // 큰 쪽은 페이드아웃, 작은 쪽을 비워서 새 곡에 사용(곡 없으면 비운 채 = 무음)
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
            var target = _targetVolume;
            var incoming = _sources[_active];
            var outgoing = _sources[1 - _active];
            var seconds = _library.crossfadeSeconds;
            var fading = _fade < 1f;
            _fade = seconds <= 0f ? 1f : Mathf.Min(1f, _fade + Time.unscaledDeltaTime / seconds);

            // 페이드 끝난 뒤 음량만 바뀐 경우(인스펙터 조정, 같은 곡 다른 항목)도 같은 속도로 따라감
            if (_target == null) incoming.volume = 0f;
            else if (fading || seconds <= 0f) incoming.volume = Mathf.Lerp(_inFrom, target, _fade);
            else incoming.volume = Mathf.MoveTowards(incoming.volume, target, Time.unscaledDeltaTime / seconds);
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
