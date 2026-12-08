using LDY.CameraFollow.Core;
using LDY.PlayerLocate;
using Unity.Cinemachine;
using UnityEngine;

namespace LDY.CameraFollow {
    // 구역(거미 근처) 진입 시 줌아웃 + 목표 높이 위로, 나가면 원복
    // 직교 크기는 CinemachineCamera 렌즈 수정(Confiner2D가 렌즈 변화를 자동 감지 못해서 InvalidateLensCache 호출),
    // 높이 이동은 DeadZoneFollow.ZoneWeight로 전달. 팀원 코드 수정 없음
    // 씬 재로드(재시작·사망·스테이지 전환) 시 렌즈와 함께 초기화. 비활성/삭제 시에도 원래 크기로 복구
    [AddComponentMenu("LDY/Camera/Zone Camera Adjust")]
    public sealed class ZoneCameraAdjust : MonoBehaviour {
        private const float PlayerRefreshSeconds = 0.5f;

        [Tooltip("이 구역(월드 좌표) 안에 플레이어가 있으면 확대한다")]
        [SerializeField] private Vector2 zoneMin = new Vector2(55f, 0f);
        [SerializeField] private Vector2 zoneMax = new Vector2(70f, 20f);
        // 구역 크기·전환 시간은 ZoneCameraRules 상수 한 곳에서 관리
        // 구 직렬화 값(zoomSize, transitionSeconds)은 더 이상 안 읽음(씬에 남아 있어도 무시)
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
                // Confiner2D가 렌즈 크기 변화를 스스로 반영 안 함(CinemachineConfiner2D 주석 참고) → 캐시 비움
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
