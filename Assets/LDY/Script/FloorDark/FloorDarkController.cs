using System;
using LDY.PlayerLocate;
using LDY.Script;
using UnityEngine;

namespace LDY.FloorDark {
    // 3-2 층별 어둠. 층마다 검정 판을 두고, 밝기 능력 든 플레이어가 선 층만 0.3초 페이드로 걷어 냄
    // 매 프레임 입력(위치, 능력, 드래그 관절)에서 전부 재계산하는 구조라
    // 능력 교체·사망·재시작·씬 전환·Alt·일시정지 후에도 따로 맞출 상태가 없음. unscaled라 timeScale 0에서도 진행
    // 팀원 코드·씬은 읽기만(SkillManager_HTY.CurrentSkill, DragAssist.Joint, "Player" 태그)
    [DisallowMultipleComponent]
    public sealed class FloorDarkController : MonoBehaviour {
        private const float PlayerFindInterval = 0.25f;
        private const float HiddenBelowAlpha = 0.002f;

        [Serializable]
        public sealed class FloorEntry {
            public string name = "층";

            // 컨트롤러 로컬 Rect. 플레이어 발 위치(transform.position)가 안에 있으면 이 층
            public Rect zone = new Rect(0f, 0f, 1f, 1f);

            // 위치·크기는 판 Transform으로(1x1 스프라이트를 늘려 씀)
            public SpriteRenderer plate;
        }

        [SerializeField] private FloorEntry[] floors = Array.Empty<FloorEntry>();
        [SerializeField] private FloorDarkSettings settings = new FloorDarkSettings();

        [Header("어둠 판 그리기")]
        [Tooltip("조명을 받지 않는 스프라이트 재질. 비워 두면 URP 2D Sprite-Unlit-Default를 찾는다.")]
        [SerializeField] private Material plateMaterial;

        [Tooltip("상자 4·버튼 4(BoxButton_LDY)보다 위, 커서 5·플레이어 6보다 아래. 같은 값(4)은 판의 z가 카메라에 더 가까워서 이긴다.")]
        [SerializeField] private int plateSortingOrder = 4;

        [Tooltip("판의 z를 컨트롤러 기준 이만큼 둔다. 음수 = 카메라에 가깝다(같은 정렬 값끼리는 가까운 쪽이 위).")]
        [SerializeField] private float plateZ = -1f;

        [Header("드래그 중인 상자")]
        [SerializeField] private bool liftHeldBox = true;

        [Tooltip("들고 있는 상자를 올릴 정렬 값. 판(4)보다 크고 플레이어(6)보다 작아야 한다.")]
        [SerializeField] private int heldBoxSortingOrder = 5;

        private readonly LightAbilityReader _ability = new LightAbilityReader();
        private readonly HeldBoxLift _lift = new HeldBoxLift();
        private FloorDarkModel _model;
        private GameObject _player;
        private float _nextFind;
        private bool _warnedMaterial;

        public int FloorCount => floors != null ? floors.Length : 0;
        public float AlphaOf(int floor) => _model != null ? _model.Alpha(floor) : 0f;
        public bool IsLit(int floor) => _model != null && _model.IsLit(floor);

        private void OnEnable() {
            _model = new FloorDarkModel(FloorCount, settings);
            _player = null;
            _nextFind = 0f;
            PreparePlates();
            // 첫 프레임 렌더 전에 맞춰 둬야 밝은 화면이 한 프레임 번쩍이지 않음
            Refresh(0f);
        }

        private void OnDisable() => _lift.Restore();

        private void OnDestroy() => _lift.Restore();

        private void LateUpdate() => Refresh(Time.unscaledDeltaTime);

        private void Refresh(float unscaledDelta) {
            var hasPlayer = TryGetPlayer(out var player);
            var floor = hasPlayer ? FloorAt(player.transform.position) : FloorDarkRules.NoFloor;
            var holdsLight = hasPlayer && _ability.HoldsLight();

            _model.Evaluate(floor, holdsLight);
            _model.Tick(unscaledDelta);
            ApplyPlates();
            _lift.Apply(hasPlayer ? HeldBody() : null, heldBoxSortingOrder);
        }

        // 사망 등으로 플레이어가 꺼져 있으면(태그 검색에서 빠짐) 능력·층 없음으로 보고 전부 어둡게
        private bool TryGetPlayer(out GameObject player) {
            if (_player == null || !_player.activeInHierarchy) {
                _player = null;
                if (Time.unscaledTime >= _nextFind) {
                    _nextFind = Time.unscaledTime + PlayerFindInterval;
                    _player = PrimaryPlayerLocator.Find(this);
                }
            }

            player = _player;
            return player != null;
        }

        private int FloorAt(Vector3 world) {
            if (floors == null)
                return FloorDarkRules.NoFloor;

            var local = transform.InverseTransformPoint(world);
            var point = new Vector2(local.x, local.y);
            for (var i = 0; i < floors.Length; i++) {
                if (floors[i] != null && floors[i].zone.Contains(point))
                    return i;
            }

            return FloorDarkRules.NoFloor;
        }

        // 태영 DragSkill_HTY가 켠 관절은 LDY DragAssist가 이미 찾아 둠. 읽기만
        private Rigidbody2D HeldBody() {
            if (!liftHeldBox)
                return null;

            var joint = DragAssist.Joint;
            return joint != null && joint.isActiveAndEnabled ? joint.connectedBody : null;
        }

        private void PreparePlates() {
            if (floors == null)
                return;

            var material = FloorDarkPlates.Resolve(plateMaterial);
            if (material == null && !_warnedMaterial) {
                _warnedMaterial = true;
                Debug.LogWarning("[FloorDark] 조명을 받지 않는 재질을 찾지 못했다. 어둠 판이 플레이어 조명에 밝게 보일 수 있다. plateMaterial을 지정한다.", this);
            }

            foreach (var entry in floors) {
                var plate = entry?.plate;
                if (plate == null)
                    continue;

                if (plate.sprite == null)
                    plate.sprite = FloorDarkPlates.White;
                if (material != null)
                    plate.sharedMaterial = material;

                plate.sortingOrder = plateSortingOrder;
                var position = plate.transform.position;
                position.z = transform.position.z + plateZ;
                plate.transform.position = position;
            }
        }

        private void ApplyPlates() {
            if (floors == null)
                return;

            for (var i = 0; i < floors.Length; i++) {
                var plate = floors[i]?.plate;
                if (plate == null)
                    continue;

                var alpha = _model.Alpha(i);
                plate.color = new Color(0f, 0f, 0f, alpha);
                plate.enabled = alpha > HiddenBelowAlpha;
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmos() {
            if (floors == null)
                return;

            var previous = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            for (var i = 0; i < floors.Length; i++) {
                if (floors[i] == null)
                    continue;

                var zone = floors[i].zone;
                Gizmos.color = Color.HSVToRGB(i * 0.27f % 1f, 0.7f, 1f);
                Gizmos.DrawWireCube(zone.center, zone.size);

                var plate = floors[i].plate;
                if (plate == null)
                    continue;

                // 1x1 스프라이트를 늘려 쓰는 Transform 크기
                Gizmos.matrix = plate.transform.localToWorldMatrix;
                Gizmos.color = new Color(0f, 0f, 0f, 0.6f);
                Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
                Gizmos.matrix = transform.localToWorldMatrix;
            }

            Gizmos.matrix = previous;
        }
#endif
    }
}
