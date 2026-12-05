using JJB.Script.MovingBlock;
using LDY.StageFix.Core;
using UnityEngine;

namespace LDY.StageFix {
    // 움직이는 발판(MovingPlatformV/H)이 지형에 맞춰 왕복하게 한다.
    // MovingBlockMotor는 한 구간을 끝내도 방향을 바꾸지 않아 지형이 없으면 끝없이 간다. 팀원 코드는 고치지 않고,
    // 정해 둔 범위 끝에 닿으면 모터의 ReverseDirection()을 불러 방향을 바꾼다. 범위는 메뉴가 지형에서 계산해 넣는다.
    // 범위 밖이 아니어도 모터가 고체(다른 발판·상자 제외)에 막히면 닿기 직전에 방향을 바꾼다.
    // 일시정지로 멈췄다 풀릴 때는 모터가 같은 방향·같은 위치에서 이어가므로 여기서 건드리지 않는다.
    [RequireComponent(typeof(MovingBlockMotor))]
    public sealed class PlatformRangeLimiter : MonoBehaviour {
        [SerializeField] private bool vertical = true;
        [SerializeField] private bool hasRange;
        [SerializeField] private float min;
        [SerializeField] private float max;

        private MovingBlockMotor _motor;
        private Rigidbody2D _rb;
        private float _nextReverse;

        public bool HasRange => hasRange;
        public float Min => min;
        public float Max => max;

        public void Configure(bool isVertical, float rangeMin, float rangeMax) {
            vertical = isVertical;
            min = rangeMin;
            max = rangeMax;
            hasRange = rangeMax >= rangeMin;
        }

        private void Awake() {
            _motor = GetComponent<MovingBlockMotor>();
            _rb = GetComponent<Rigidbody2D>();
        }

        private void OnEnable() {
            if (_motor == null)
                _motor = GetComponent<MovingBlockMotor>();
            _motor.OnObstacleDetected += HandleObstacle;
        }

        private void OnDisable() {
            if (_motor != null)
                _motor.OnObstacleDetected -= HandleObstacle;
        }

        private void FixedUpdate() {
            if (!hasRange || _rb == null)
                return;

            var position = _rb.position;
            var along = vertical ? position.y : position.x;
            var direction = vertical ? _motor.Dir.y : _motor.Dir.x;
            if (!PlatformRangeCalc.ShouldReverse(along, direction, min, max))
                return;

            var clamped = Mathf.Clamp(along, min, max);
            _rb.position = vertical ? new Vector2(position.x, clamped) : new Vector2(clamped, position.y);
            Reverse("range end " + along.ToString("0.00") + " in [" + min.ToString("0.00") + "," + max.ToString("0.00") + "]");
        }

        private void HandleObstacle(Collider2D obstacle) {
            if (obstacle == null)
                return;

            // 다른 발판은 MovingBlock이, 상자는 밀어 보다가 MovingBlock이 처리한다.
            if (obstacle.GetComponentInParent<MovingBlock>() != null || obstacle.GetComponentInParent<PushableBlock>() != null)
                return;

            Reverse("blocked by " + obstacle.name);
        }

        private void Reverse(string reason) {
            if (Time.time < _nextReverse)
                return;

            _nextReverse = Time.time + 0.25f;
            _motor.ReverseDirection();
            FixDbg.Log("platform reverse " + name + " (" + reason + ")");
        }
    }
}
