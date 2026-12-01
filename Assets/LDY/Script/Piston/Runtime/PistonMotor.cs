using UnityEngine;

namespace LDY.Piston {
    // 머리 고정변(Down: 윗변, Up: 아랫변)을 대기 높이에서 PistonCycle이 정한 만큼 찍는 쪽으로 옮긴다.
    // 방향은 루트 PistonRig.Direction. 크기는 매 스텝 실제 콜라이더 bounds로 읽는다(HTY로 줄면 고정변은 그대로, 찍는 면만 움직임).
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(PistonStopSensor))]
    public sealed class PistonMotor : MonoBehaviour {
        private const float SearchMargin = 0.25f;
        private const float SurfaceSearch = 200f;

        [SerializeField] private PistonSettings settings;

        private Rigidbody2D _body;
        private BoxCollider2D _box;
        private PistonStopSensor _sensor;
        private PistonCycle _cycle;
        private float _restBase;
        private float _surface;
        private float _strokeLimitBase;

        public PistonDirection Direction { get; private set; }
        public bool IsSlamming { get; private set; }

        // 이번 스텝에 찍는 면이 갈 높이(Down: 머리 아랫변, Up: 머리 윗변).
        public float TargetFace { get; private set; }

        private void Awake() {
            _body = GetComponent<Rigidbody2D>();
            _box = GetComponent<BoxCollider2D>();
            _sensor = GetComponent<PistonStopSensor>();
            _body.bodyType = RigidbodyType2D.Kinematic;
            _cycle = new PistonCycle(settings.Timing);
            Direction = DirectionOf(this);
        }

        private void Start() {
            var bounds = _box.bounds;
            _restBase = Base(bounds);
            var surface = _sensor.Find(bounds, SurfaceSearch, true, Direction);
            _surface = surface.HasValue ? surface.Value.Top : Face(bounds) + PistonAxis.Sign(Direction) * settings.FallbackStroke;
            _strokeLimitBase = PistonTravel.StrokeLimitBase(_surface, bounds.size.y, Direction);
            TargetFace = Face(bounds);
        }

        private void FixedUpdate() {
            var bounds = _box.bounds;
            var height = bounds.size.y;
            var search = Mathf.Max(0f, (_surface - Face(bounds)) * PistonAxis.Sign(Direction)) + SearchMargin;
            var obstacle = _sensor.Find(bounds, search, false, Direction);
            var end = PistonTravel.End(_restBase, _strokeLimitBase, obstacle, height, Direction);

            var before = _cycle.Offset;
            var offset = _cycle.Tick(Time.fixedDeltaTime, PistonTravel.MaxOffset(_restBase, end, Direction), end.OnStopper);
            var baseY = PistonCycle.BaseAt(_restBase, offset, Direction);
            IsSlamming = offset > before;
            TargetFace = baseY + PistonAxis.Sign(Direction) * height;
            _body.MovePosition(_body.position + new Vector2(0f, baseY - Base(bounds)));
        }

        private float Base(Bounds b) => Direction == PistonDirection.Up ? b.min.y : b.max.y;
        private float Face(Bounds b) => Direction == PistonDirection.Up ? b.max.y : b.min.y;

        public static PistonDirection DirectionOf(Component part) {
            var rig = part.GetComponentInParent<PistonRig>();
            return rig != null ? rig.Direction : PistonDirection.Down;
        }
    }
}
