using LDY.Death;
using LDY.Hive.Core;
using LDY.PlayerLocate;
using UnityEngine;

namespace LDY.Hive {
    // 매달린 벌집 접촉 사망 - 플레이어가 바닥에 서 있을 때(걷거나 서서 지나갈 때)만
    // 로프·공중이면 안전. 플레이어 코드(Assembly-CSharp)는 참조 안 하고
    // 발밑 Ground 레이어를 Physics2D로 직접 판정. 매달린 동안만 HiveController가 켬
    public sealed class HiveContactKiller : MonoBehaviour {
        private const string PlayerTag = PrimaryPlayerLocator.Tag;
        // 발이 땅에 닿아 있어도 레이가 땅 안에서 시작하지 않게 살짝 위에서 쏨
        private const float ProbeSkin = 0.05f;

        [SerializeField] private HiveSettings settings;
        [SerializeField] private LayerMask groundMask;

        private readonly Collider2D[] _attached = new Collider2D[16];

        // 올라선 채로 들어와도 죽도록 Enter·Stay 둘 다 검사(이미 죽는 중이면 PlayerKill이 무시)
        private void OnTriggerEnter2D(Collider2D other) => Check(other);

        private void OnTriggerStay2D(Collider2D other) => Check(other);

        private void Check(Collider2D other) {
            if (!other.CompareTag(PlayerTag))
                return;

            if (ContactKillRule.ShouldKill(true, IsStandingOnGround(other)))
                PlayerKill.Request(other, DeathCause.Enemy);
        }

        private bool IsStandingOnGround(Collider2D other) {
            var bounds = FootBounds(other);
            var origin = new Vector2(bounds.center.x, bounds.min.y + ProbeSkin);
            var maxGap = settings.GroundProbeDistance;
            var hit = Physics2D.Raycast(origin, Vector2.down, ProbeSkin + maxGap, groundMask);
            var gap = hit.collider != null ? bounds.min.y - hit.point.y : 0f;
            return GroundedJudge.IsGrounded(hit.collider != null, gap, maxGap);
        }

        // 붙은 비트리거 콜라이더 전체의 최저점을 발 바닥으로 간주
        private Bounds FootBounds(Collider2D other) {
            var body = other.attachedRigidbody;
            if (body == null)
                return other.bounds;

            var count = body.GetAttachedColliders(_attached);
            var found = false;
            var bounds = other.bounds;
            for (var i = 0; i < count; i++) {
                var collider = _attached[i];
                if (collider.isTrigger)
                    continue;

                if (!found) {
                    bounds = collider.bounds;
                    found = true;
                }
                else {
                    bounds.Encapsulate(collider.bounds);
                }
            }

            return bounds;
        }
    }
}
