using System.Collections.Generic;
using UnityEngine;

namespace LDY.Piston {
    // 머리 고정변(Down: 윗변, Up: 아랫변)을 대기 높이에서 PistonCycle이 정한 만큼 찍는 쪽으로 옮긴다.
    // 방향은 루트 PistonRig.Direction. 루트(마운트)가 고정점이다.
    //
    // 확대·축소(HTY ReScaleObject_HTY)는 머리 transform의 localScale을 바꾼다. 이 모터가 그 값을 읽어(PistonScale)
    //  - 대기 위치(기둥 길이)·머리 높이·찍는 거리를 마운트 기준으로 같은 비율로 다시 계산하고(작아지면 훑는 구간도 줄어 포탄이 지나갈 공간이 생긴다),
    //  - 커질 자리가 없으면(천장·벽·바닥과 겹침) 크기를 되돌리고 경고를 남긴다.
    // 머리는 Kinematic이고 위치는 이 모터만 정한다(매 스텝 절대 위치). 물리 접촉이나 HTY의 밀어내기로 위치가 어긋나도 다음 스텝에 바로잡힌다.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(PistonStopSensor))]
    public sealed class PistonMotor : MonoBehaviour {
        private const float SearchMargin = 0.25f;
        private const float SurfaceSearch = 200f;
        private const float ScaleEpsilon = 0.0005f;
        private const float RoomInset = 0.04f;
        private const float ContactLogInterval = 0.5f;

        [SerializeField] private PistonSettings settings;

        private readonly List<Collider2D> _overlaps = new List<Collider2D>(8);
        private readonly Dictionary<int, float> _contactLogged = new Dictionary<int, float>();
        private Rigidbody2D _body;
        private BoxCollider2D _box;
        private PistonStopSensor _sensor;
        private PistonCycle _cycle;
        private ContactFilter2D _filter;

        private Vector3 _baseScale = Vector3.one;
        private float _scale = 1f;
        private float _mountU;          // 마운트(루트) 높이(진행축)
        private float _restOffset1;     // 마운트 → 대기 머리 고정변 거리(기본 크기)
        private float _height1;         // 머리 높이(기본 크기)
        private float _stroke1;         // 찍는 거리(기본 크기, 바닥까지)
        private float _edgeFromOrigin1; // 머리 원점 → 고정변 y 차이(기본 크기)
        private float _x0;
        private float _surface;
        private float _anchorFaceY = float.NaN;   // 마운트가 붙은 천장(바닥) 면의 y. 없으면 NaN
        private PistonPhase _lastPhase = PistonPhase.Idle;
        private bool _started;
        private Vector2 _lastTarget;
        private bool _hasTarget;

        public PistonDirection Direction { get; private set; }
        public bool IsSlamming { get; private set; }
        public float Scale => _scale;

        // 이번 스텝에 찍는 면이 갈 높이(Down: 머리 아랫변, Up: 머리 윗변).
        public float TargetFace { get; private set; }

        private void Awake() {
            _body = GetComponent<Rigidbody2D>();
            _box = GetComponent<BoxCollider2D>();
            _sensor = GetComponent<PistonStopSensor>();
            _body.bodyType = RigidbodyType2D.Kinematic;
            _cycle = new PistonCycle(settings.Timing);
            Direction = DirectionOf(this);
            _baseScale = transform.localScale;
            _filter = new ContactFilter2D { useTriggers = false };
        }

        private void Start() {
            var bounds = _box.bounds;
            var rig = GetComponentInParent<PistonRig>();
            var sign = PistonAxis.Sign(Direction);

            var restBase = Base(bounds);
            _mountU = PistonAxis.ToAxis(rig != null ? rig.transform.position.y : restBase, Direction);
            _restOffset1 = _mountU - PistonAxis.ToAxis(restBase, Direction);
            _height1 = bounds.size.y;
            _edgeFromOrigin1 = restBase - transform.position.y;
            _x0 = transform.position.x;

            var surface = _sensor.Find(bounds, SurfaceSearch, true, Direction);
            _surface = surface.HasValue ? surface.Value.Top : Face(bounds) + sign * settings.FallbackStroke;
            _stroke1 = Mathf.Max(0f, (PistonAxis.ToAxis(Face(bounds), Direction) - PistonAxis.ToAxis(_surface, Direction)));
            TargetFace = Face(bounds);

            var anchor = _sensor.Find(bounds, SurfaceSearch, true, Direction == PistonDirection.Down ? PistonDirection.Up : PistonDirection.Down);
            if (anchor.HasValue) _anchorFaceY = anchor.Value.Top;
            _started = true;

            PistonDbg.Log($"{name} start dir={Direction} mount={(rig != null ? rig.transform.position.y : float.NaN):0.###} headRect=({bounds.min.x:0.##},{bounds.min.y:0.##})-({bounds.max.x:0.##},{bounds.max.y:0.##}) " +
                          $"surface={_surface:0.###} stroke={_stroke1:0.###} anchorFace={_anchorFaceY:0.###} body={_body.bodyType} simulated={_body.simulated} layer={gameObject.layer}" +
                          (_stroke1 < PistonStartFix.StuckStroke ? " ⚠ 움직일 거리가 거의 0(배치 위치 문제: Fix 2-2 Piston Start 메뉴)" : ""));
        }

        // 크기 변경은 HTY가 Update에서 하므로 LateUpdate에서 받아 자리를 확인한다(물리 스텝 전).
        private void LateUpdate() {
            if (!_started) return;
            var wanted = PistonScale.Factor(transform.localScale.y, _baseScale.y);
            if (Mathf.Abs(wanted - _scale) < ScaleEpsilon) return;

            if (wanted > _scale && !HasRoomFor(wanted, out var why)) {
                PistonDbg.Warn($"{name} 크기 {_scale:0.##}→{wanted:0.##} 거부: 커질 공간이 없음({why}). 크기를 유지한다.");
                transform.localScale = _baseScale * _scale;
                return;
            }

            PistonDbg.Log($"{name} 크기 {_scale:0.##}→{wanted:0.##} (마운트 기준) 대기 거리 {_restOffset1 * wanted:0.##}, 머리 높이 {_height1 * wanted:0.##}, 찍는 거리 {_stroke1 * wanted:0.##}");
            _scale = wanted;
        }

        private void FixedUpdate() {
            var s = _scale;
            var height = _height1 * s;
            var restBase = PistonAxis.FromAxis(PistonScale.RestBase(_mountU, _restOffset1, s), Direction);
            var strokeLimitBase = PistonAxis.FromAxis(PistonScale.EndBase(_mountU, _restOffset1, _stroke1, s), Direction);

            var current = PistonCycle.BaseAt(restBase, _cycle.Offset, Direction);
            var currentFace = Direction == PistonDirection.Up ? current + height : current - height;
            var search = Mathf.Max(0f, (_surface - currentFace) * PistonAxis.Sign(Direction)) + SearchMargin;
            var bounds = _box.bounds;
            var obstacle = _sensor.Find(bounds, search, false, Direction);
            var end = PistonTravel.End(restBase, strokeLimitBase, obstacle, height, Direction);

            var before = _cycle.Offset;
            var offset = _cycle.Tick(Time.fixedDeltaTime, PistonTravel.MaxOffset(restBase, end, Direction), end.OnStopper);
            var baseY = PistonCycle.BaseAt(restBase, offset, Direction);
            IsSlamming = offset > before;
            TargetFace = baseY + PistonAxis.Sign(Direction) * height;

            var originY = baseY - _edgeFromOrigin1 * s;
            var target = new Vector2(_x0, originY);
            if (_hasTarget && ((Vector2)_body.position - _lastTarget).sqrMagnitude > 0.0009f)
                PistonDbg.Warn($"{name} 위치가 직전에 정한 자리와 {(Vector2)_body.position - _lastTarget} 어긋나 있어 바로잡는다(외부에서 밀렸거나 HTY 복원 이동)");
            _body.MovePosition(target);
            _lastTarget = target;
            _hasTarget = true;

            LogPhase(offset, PistonTravel.MaxOffset(restBase, end, Direction));
        }

        private void LogPhase(float offset, float maxOffset) {
            if (_cycle.Phase == _lastPhase) return;
            PistonDbg.Log($"{name} {_lastPhase}→{_cycle.Phase} offset={offset:0.###}/{maxOffset:0.###} scale={_scale:0.##} headBase={(Direction == PistonDirection.Up ? _box.bounds.min.y : _box.bounds.max.y):0.###}");
            _lastPhase = _cycle.Phase;
        }

        // 새 크기(s)의 머리가 지금 자리에서 천장·벽·바닥과 겹치지 않는가. 마운트가 붙은 면(타일 안쪽 접힘 포함)은 겹침으로 보지 않는다.
        private bool HasRoomFor(float s, out string why) {
            why = null;
            var height = _height1 * s;
            var width = _box.size.x * Mathf.Abs(_baseScale.x) * s;
            var restBase = PistonAxis.FromAxis(PistonScale.RestBase(_mountU, _restOffset1, s), Direction);
            var baseNow = PistonCycle.BaseAt(restBase, Mathf.Min(_cycle.Offset, _stroke1 * s), Direction);
            var yMin = Direction == PistonDirection.Up ? baseNow : baseNow - height;
            var yMax = Direction == PistonDirection.Up ? baseNow + height : baseNow;

            if (!float.IsNaN(_anchorFaceY)) {
                if (Direction == PistonDirection.Down) yMax = Mathf.Min(yMax, _anchorFaceY);
                else yMin = Mathf.Max(yMin, _anchorFaceY);
            }

            if (yMax - yMin <= 2f * RoomInset) return true;
            var center = new Vector2(_x0, (yMin + yMax) * 0.5f);
            var size = new Vector2(Mathf.Max(0.01f, width - 2f * RoomInset), yMax - yMin - 2f * RoomInset);
            Physics2D.OverlapBox(center, size, 0f, _filter, _overlaps);
            foreach (var other in _overlaps) {
                if (other == null || other.attachedRigidbody == _body) continue;
                if (other.attachedRigidbody != null && other.attachedRigidbody.bodyType == RigidbodyType2D.Dynamic) continue;
                why = $"'{other.name}'(레이어 {LayerMask.LayerToName(other.gameObject.layer)})와 겹침, 필요한 폭 {width:0.##}x높이 {height:0.##}";
                return false;
            }

            return true;
        }

        private void OnCollisionEnter2D(Collision2D collision) => LogContact("충돌", collision.collider);
        private void OnTriggerEnter2D(Collider2D other) => LogContact("트리거 접촉", other);

        private void LogContact(string kind, Collider2D other) {
            if (other == null) return;
            var id = other.GetInstanceID();
            if (_contactLogged.TryGetValue(id, out var last) && Time.time - last < ContactLogInterval) return;
            _contactLogged[id] = Time.time;
            PistonDbg.Log($"{name} {kind}: '{other.name}' tag={other.tag} layer={LayerMask.LayerToName(other.gameObject.layer)} trigger={other.isTrigger} " +
                          $"phase={_cycle.Phase} scale={_scale:0.##} headRect=({_box.bounds.min.x:0.##},{_box.bounds.min.y:0.##})-({_box.bounds.max.x:0.##},{_box.bounds.max.y:0.##})");
        }

        private float Base(Bounds b) => Direction == PistonDirection.Up ? b.min.y : b.max.y;
        private float Face(Bounds b) => Direction == PistonDirection.Up ? b.max.y : b.min.y;

        public static PistonDirection DirectionOf(Component part) {
            var rig = part.GetComponentInParent<PistonRig>();
            return rig != null ? rig.Direction : PistonDirection.Down;
        }
    }
}
