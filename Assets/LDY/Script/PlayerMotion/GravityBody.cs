using LDY.PlayerMotion.Core;
using UnityEngine;

namespace LDY.PlayerMotion {
    // 원하는 중력 가속도를 Rigidbody2D.gravityScale로 바꿔 적용하고 낙하 속도를 제한한다.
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
