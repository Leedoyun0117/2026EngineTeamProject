using JJB.Script.MovingBlock;
using LDY.StageFix.Core;
using UnityEngine;

namespace LDY.StageFix {
    // 움직이는 발판(MovingPlatformV/H)을 지형에 맞춰 왕복시킴
    // MovingBlockMotor는 구간이 끝나도 방향을 안 바꿔서 지형 없으면 끝없이 감. 팀원 코드는 수정 안 하고,
    // 범위 끝에 닿으면 모터 ReverseDirection() 호출. 범위는 메뉴가 지형에서 계산해 넣음
    // 범위 안이어도 고체(다른 발판·상자 제외)에 막히면 닿기 직전에 반전
    // 일시정지 해제 시엔 모터가 같은 방향·위치에서 이어가서 여기선 손대지 않음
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

            // 다른 발판은 MovingBlock이, 상자는 밀어 본 뒤 MovingBlock이 처리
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
