using UnityEngine;

namespace LDY.Piston {
    // 머리 윗변을 대기 높이에서 PistonCycle이 정한 만큼 내린다. 크기는 매 스텝 실제 콜라이더 bounds로 읽는다.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(PistonStopSensor))]
    public sealed class PistonMotor : MonoBehaviour {
        private const float SearchMargin = 0.25f;
        private const float FloorSearch = 200f;

        [SerializeField] private PistonSettings settings;

        private Rigidbody2D _body;
        private BoxCollider2D _box;
        private PistonStopSensor _sensor;
        private PistonCycle _cycle;
        private float _restTop;
        private float _floorTop;
        private float _strokeLimitTop;

        public bool IsSlamming { get; private set; }
        public float TargetBottom { get; private set; }

        private void Awake() {
            _body = GetComponent<Rigidbody2D>();
            _box = GetComponent<BoxCollider2D>();
            _sensor = GetComponent<PistonStopSensor>();
            _body.bodyType = RigidbodyType2D.Kinematic;
            _cycle = new PistonCycle(settings.Timing);
        }

        private void Start() {
            var bounds = _box.bounds;
            _restTop = bounds.max.y;
            var floor = _sensor.Find(bounds, FloorSearch, true);
            _floorTop = floor.HasValue ? floor.Value.Top : bounds.min.y - settings.FallbackStroke;
            _strokeLimitTop = PistonTravel.StrokeLimitTop(_floorTop, bounds.size.y);
            TargetBottom = bounds.min.y;
        }

        private void FixedUpdate() {
            var bounds = _box.bounds;
            var height = bounds.size.y;
            var search = Mathf.Max(0f, bounds.min.y - _floorTop) + SearchMargin;
            var obstacle = _sensor.Find(bounds, search, false);
            var end = PistonTravel.End(_restTop, _strokeLimitTop, obstacle, height);

            var before = _cycle.Offset;
            var offset = _cycle.Tick(Time.fixedDeltaTime, PistonTravel.MaxOffset(_restTop, end), end.OnStopper);
            var top = _restTop - offset;
            IsSlamming = offset > before;
            TargetBottom = top - height;
            _body.MovePosition(_body.position + new Vector2(0f, top - bounds.max.y));
        }
    }
}
