using LDY.PlayerMotion.Core;
using UnityEngine;

namespace LDY.PlayerMotion {
    // 목표 중력 가속도를 gravityScale로 환산 적용 + 낙하 속도 제한
    public sealed class GravityBody {
        private readonly Rigidbody2D _body;

        public GravityBody(Rigidbody2D body) {
            _body = body;
        }

        public void Apply(bool grounded, in MotionTuning t) {
            var world = Mathf.Abs(Physics2D.gravity.y);
            if (world <= 0f)
                return;

            _body.gravityScale = GravityRule.Acceleration(grounded, _body.linearVelocityY, t) / world;
            _body.linearVelocityY = GravityRule.ClampFall(_body.linearVelocityY, t.MaxFallSpeed);
        }
    }
}
