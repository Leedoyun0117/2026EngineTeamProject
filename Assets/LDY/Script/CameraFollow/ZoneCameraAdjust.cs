using LDY.CameraFollow.Core;
using LDY.PlayerLocate;
using Unity.Cinemachine;
using UnityEngine;

namespace LDY.CameraFollow {
    // 플레이어가 구역(거미 근처)에 들어오면 카메라를 축소(더 넓게 보기)하고 목표 높이를 위로 옮긴다. 나가면 원래대로 돌아온다.
    // 직교 크기는 CinemachineCamera의 렌즈를 바꾸고(Confiner2D는 렌즈 변화를 스스로 알아채지 않으므로 InvalidateLensCache를 부른다),
    // 높이 이동은 DeadZoneFollow의 구역 가중치(ZoneWeight)로 넘긴다. 팀원 코드는 건드리지 않는다.
    // 씬이 다시 로드되면(재시작·사망·스테이지 전환) 이 오브젝트와 렌즈 값이 함께 초기화된다. 꺼지거나 지워질 때도 원래 크기로 되돌린다.
    [AddComponentMenu("LDY/Camera/Zone Camera Adjust")]
    public sealed class ZoneCameraAdjust : MonoBehaviour {
        private const float PlayerRefreshSeconds = 0.5f;

        [Tooltip("이 구역(월드 좌표) 안에 플레이어가 있으면 확대한다")]
        [SerializeField] private Vector2 zoneMin = new Vector2(55f, 0f);
        [SerializeField] private Vector2 zoneMax = new Vector2(70f, 20f);
        // 구역 안 직교 크기와 전환 시간은 코드 상수(ZoneCameraRules.ZoomOutFactor, TransitionSeconds) 한 곳에서 정한다.
        // 예전 직렬화 값(zoomSize, transitionSeconds)은 더 이상 읽지 않는다(씬에 남은 값은 무시된다).
        [Tooltip("구역 안 카메라 중심 y. 중심 6.5, 반높이 6이면 화면 y 0.5~12.5")]
        [SerializeField] private float centerY = 6.5f;
        [Tooltip("플레이어가 화면 아래·위 가장자리에서 이만큼(칸)은 안쪽에 있게 한다")]
        [SerializeField] [Min(0f)] private float playerMargin = 0.5f;

        private CinemachineCamera _camera;
        private CinemachineConfiner2D _confiner;
        private DeadZoneFollow _follow;
        private Transform _player;
        private float _playerRefresh;
        private float _weight;
        private float _baseSize;
        private float _appliedSize;
        private bool _wasInside;

        public float Weight => _weight;

        private void OnDisable() => Restore();

        private void OnDestroy() => Restore();

        private void LateUpdate() {
            if (!Resolve())
                return;

            var inside = FindInside();
            if (inside != _wasInside) {
                _wasInside = inside;
                Debug.Log($"[CameraZone] 구역 {(inside ? "진입" : "이탈")}: 크기 변경 {(inside ? "시작" : "해제")} " +
                          $"(원래 크기 {_baseSize:0.##} ↔ {ZoneCameraRules.ZoomedSize(_baseSize):0.##}, {ZoneCameraRules.TransitionSeconds:0.##}초)");
            }

            _weight = ZoneCameraRules.Weight(_weight, inside, Time.deltaTime, ZoneCameraRules.TransitionSeconds);
            var eased = ZoneCameraRules.Eased(_weight);
            Apply(ZoneCameraRules.OrthoSize(_baseSize, ZoneCameraRules.ZoomedSize(_baseSize), eased), eased);
        }

        private bool Resolve() {
            if (_follow == null)
                _follow = DeadZoneFollow.Active;

            if (_camera == null) {
                _camera = _follow != null ? _follow.VirtualCamera as CinemachineCamera : null;
                if (_camera == null)
                    _camera = FindFirstObjectByType<CinemachineCamera>();
                if (_camera == null)
                    return false;

                _confiner = _camera.GetComponent<CinemachineConfiner2D>();
                _baseSize = _camera.Lens.OrthographicSize;
                _appliedSize = _baseSize;
            }

            return _follow != null;
        }

        private void Apply(float size, float eased) {
            if (!Mathf.Approximately(size, _appliedSize)) {
                var lens = _camera.Lens;
                lens.OrthographicSize = size;
                _camera.Lens = lens;
                _appliedSize = size;
                // Confiner2D는 렌즈 크기가 바뀐 것을 스스로 반영하지 않는다(CinemachineConfiner2D 주석): 캐시를 비운다.
                if (_confiner != null)
                    _confiner.InvalidateLensCache();
            }

            _follow.ZoneWeight = eased;
            _follow.ZoneCenterY = centerY;
            _follow.ZoneMargin = playerMargin;
        }

        private bool FindInside() {
            _playerRefresh -= Time.deltaTime;
            if (_player == null && _playerRefresh <= 0f) {
                _playerRefresh = PlayerRefreshSeconds;
                var found = PrimaryPlayerLocator.Find(this);
                _player = found != null ? found.transform : null;
            }

            if (_player == null || !_player.gameObject.activeInHierarchy)
                return false;

            var p = _player.position;
            return ZoneCameraRules.Inside(p.x, p.y, zoneMin.x, zoneMin.y, zoneMax.x, zoneMax.y);
        }

        private void Restore() {
            if (_camera != null && !Mathf.Approximately(_appliedSize, _baseSize)) {
                var lens = _camera.Lens;
                lens.OrthographicSize = _baseSize;
                _camera.Lens = lens;
                _appliedSize = _baseSize;
                if (_confiner != null)
                    _confiner.InvalidateLensCache();
            }

            if (_follow != null)
                _follow.ZoneWeight = 0f;

            _weight = 0f;
            _wasInside = false;
        }

        private void OnDrawGizmos() {
            var center = new Vector3((zoneMin.x + zoneMax.x) * 0.5f, (zoneMin.y + zoneMax.y) * 0.5f, 0f);
            var size = new Vector3(zoneMax.x - zoneMin.x, zoneMax.y - zoneMin.y, 0.1f);
            Gizmos.color = new Color(0.2f, 1f, 0.6f, 1f);
            Gizmos.DrawWireCube(center, size);
        }
    }
}
