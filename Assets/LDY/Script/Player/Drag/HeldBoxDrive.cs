using System.Collections.Generic;
using LDY.PlayerMotion;
using UnityEngine;

namespace LDY.Script {
    // 잡은 상자를 Dynamic 그대로 두고 매 물리 스텝 속도로 이동
    // 이동 코드(JJBPlayer.FixedUpdate → Drive)가 속도를 정한 뒤, 물리 스텝 전에 Step 호출해야 함
    // 잡는 동안: 플레이어-상자 충돌 무시, 상자 회전 고정, 바닥 마찰 0, 위에 얹힌 상자도 같이 이동(JointCarry)
    // End에서 전부 복구
    public sealed class HeldBoxDrive {
        public enum Outcome { Hold, Release }

        private readonly JointCarry _carry = new JointCarry();
        private readonly List<Collider2D> _playerColliders = new List<Collider2D>();
        private readonly List<Collider2D> _boxColliders = new List<Collider2D>();

        private Rigidbody2D _player;
        private Rigidbody2D _box;
        private float _offsetX;
        private float _stepTolerance;
        private float _startRelY;
        private float _prevBoxX;
        private float _airTime;
        private RigidbodyConstraints2D _savedConstraints;

        public bool Active { get; private set; }
        public Rigidbody2D Box => _box;
        public float OffsetX => _offsetX;

        // 부호 = 상자 쪽 방향
        public void Begin(Rigidbody2D player, Rigidbody2D box, float offsetX, float stepTolerance) {
            if (Active)
                End();
            if (player == null || box == null)
                return;

            _player = player;
            _box = box;
            _offsetX = offsetX;
            _stepTolerance = Mathf.Max(0f, stepTolerance);
            _startRelY = box.position.y - player.position.y;
            _prevBoxX = box.position.x;
            _airTime = 0f;

            _savedConstraints = box.constraints;
            box.constraints = _savedConstraints | RigidbodyConstraints2D.FreezeRotation;
            box.angularVelocity = 0f;
            box.linearVelocityX = 0f;

            SetIgnore(true);
            Active = true;
        }

        public Outcome Step(float dt, bool grounded) {
            if (!Active)
                return Outcome.Hold;
            if (_player == null || _box == null || !_box.simulated || !_box.gameObject.activeInHierarchy ||
                _box.bodyType != RigidbodyType2D.Dynamic || dt <= 0f)
                return Outcome.Release;

            _airTime = grounded ? 0f : _airTime + dt;
            if (_airTime > DragTuning.AirGrace)
                return Outcome.Release;

            var boxPos = _box.position;
            var playerPos = _player.position;

            // 상자만 턱 아래로 떨어짐(플레이어는 땅 위)
            if (boxPos.y - playerPos.y < _startRelY - (_stepTolerance + DragTuning.FallMargin))
                return Outcome.Release;

            var dir = Mathf.Sign(_offsetX);
            var err = boxPos.x - playerPos.x - _offsetX;
            var along = err * dir; // +: 상자가 멀어짐, -: 상자가 플레이어 쪽으로 밀려옴
            if (Mathf.Abs(along) > DragTuning.SlipRelease)
                return Outcome.Release;

            // 충돌을 꺼 둬서 상자가 막히면 플레이어가 파고들 수 있음 → 다가가는 속도 제한
            if (-along > DragTuning.HoldBack) {
                var boxSpeedToward = Mathf.Max(0f, (boxPos.x - _prevBoxX) / dt * dir);
                var playerToward = _player.linearVelocity.x * dir;
                if (playerToward > boxSpeedToward)
                    _player.linearVelocityX = boxSpeedToward * dir;
            }

            // 상자(+위에 얹힌 것)에 플레이어 수평 속도 + 상자엔 간격 오차 보정
            _carry.Apply(_player, _box);
            var correction = Mathf.Clamp(-err / dt, -DragTuning.MaxCorrectionSpeed, DragTuning.MaxCorrectionSpeed);
            _box.linearVelocityX = _player.linearVelocity.x + correction;

            _prevBoxX = boxPos.x;
            return Outcome.Hold;
        }

        public void End() {
            if (!Active)
                return;
            Active = false;

            _carry.Release();
            SetIgnore(false);

            if (_box != null) {
                _box.constraints = _savedConstraints;
                if (_box.bodyType == RigidbodyType2D.Dynamic)
                    _box.linearVelocityX = 0f;
                _box.WakeUp();
            }

            _playerColliders.Clear();
            _boxColliders.Clear();
            _player = null;
            _box = null;
        }

        private void SetIgnore(bool ignore) {
            if (ignore) {
                Collect(_player, _playerColliders);
                Collect(_box, _boxColliders);
            }

            foreach (var p in _playerColliders) {
                if (p == null)
                    continue;
                foreach (var b in _boxColliders)
                    if (b != null)
                        Physics2D.IgnoreCollision(p, b, ignore);
            }
        }

        private static void Collect(Rigidbody2D body, List<Collider2D> results) {
            results.Clear();
            if (body == null)
                return;
            body.GetAttachedColliders(results);
            results.RemoveAll(c => c == null || c.isTrigger);
        }
    }
}
