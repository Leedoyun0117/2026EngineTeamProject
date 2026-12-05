#if UNITY_EDITOR || DEVELOPMENT_BUILD
using LDY.Hud.Adapters;
using LDY.PlayerMotion;
using LDY.Spider;
using LDY.TrapSpawn;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LDY.Script {
    // [TrapDbg] 곰덫 드래그 진단(에디터·개발 빌드만). 태영 DragSkill_HTY는 읽기만 한다.
    // C를 누른 순간 근처에 곰덫이 있으면 DragSkill_HTY.UseSkill과 같은 조건(사거리 원, 가장 가까운 DragObj, BoxPosCheck)을 다시 계산해
    // 대상 판정 O/X(사유)와 관절 연결 O/X를 한 줄로 남기고, 곰덫을 잡고 있는 동안 0.5초마다 속도를 남긴다.
    // SkillManager_HTY.Update → UpdateState → UseSkill 뒤에 보도록 LateUpdate에서 본다.
    public sealed class TrapDragProbe : MonoBehaviour {
        private const float NearTrapRadius = 2.5f;
        private const float SpeedLogInterval = 0.5f;

        private static readonly PrivateField<bool> CanDragField = PrivateField<bool>.Find(typeof(DragSkill_HTY), "_canDrag");

        private Rigidbody2D _heldTrap;
        private float _nextSpeedLog;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install() {
            var go = new GameObject(nameof(TrapDragProbe)) { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            go.AddComponent<TrapDragProbe>();
        }

        private void LateUpdate() {
            var skill = DragAssist.Skill;
            var joint = DragAssist.Joint;
            var body = DragAssist.Body;
            if (skill == null || body == null)
                return;

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.cKey.wasPressedThisFrame && NearestTrap(body.position) != null)
                LogAttempt(skill, joint, body);

            TrackHold(joint, body);
        }

        private static MouseTrap NearestTrap(Vector2 from) {
            MouseTrap best = null;
            var bestDistance = NearTrapRadius;
            foreach (var trap in FindObjectsByType<MouseTrap>(FindObjectsSortMode.None)) {
                var d = Vector2.Distance(from, trap.transform.position);
                if (d > bestDistance)
                    continue;
                bestDistance = d;
                best = trap;
            }

            return best;
        }

        private static void LogAttempt(DragSkill_HTY skill, FixedJoint2D joint, Rigidbody2D body) {
            var verdict = Judge(skill, out var picked);
            var connected = joint != null && joint.enabled && joint.connectedBody != null;
            var connectedText = connected
                ? $"O('{joint.connectedBody.name}'{(joint.connectedBody.GetComponent<MouseTrap>() != null ? ", 곰덫" : "")})"
                : joint == null ? "X(관절 없음)" : "X";
            var canDrag = CanDragField != null ? CanDragField.Read(skill).ToString() : "?";
            var grounded = MotionReadouts.Current != null && MotionReadouts.Current.IsGrounded;
            var trapV = picked != null ? picked.linearVelocity : Vector2.zero;
            TrapDbg.Log($"드래그 시도 → 대상 판정 {verdict}, 관절 연결 {connectedText}, " +
                        $"속도 플레이어 ({body.linearVelocity.x:0.00},{body.linearVelocity.y:0.00})" +
                        (picked != null ? $" 곰덫 ({trapV.x:0.00},{trapV.y:0.00}) 질량 {picked.mass:0.##} {picked.bodyType} 고정 {picked.constraints}" : "") +
                        $" | 스킬 {(skill.isActiveAndEnabled ? "켜짐" : "꺼짐")} canDrag {canDrag} 땅 {(grounded ? "O" : "X")}");
        }

        // DragSkill_HTY.UseSkill과 같은 순서로 판정한다(판정만, 아무것도 바꾸지 않음).
        private static string Judge(DragSkill_HTY skill, out Rigidbody2D pickedTrap) {
            pickedTrap = null;
            var center = (Vector2)skill.transform.position;
            var range = skill._detectRange;
            var hits = Physics2D.OverlapCircleAll(center, range);

            Collider2D nearest = null;
            var nearRange = float.MaxValue;
            foreach (var hit in hits) {
                if (!hit.TryGetComponent<DragObj>(out _))
                    continue;
                var d = Vector2.Distance(center, hit.transform.position);
                if (d >= nearRange)
                    continue;
                nearRange = d;
                nearest = hit;
            }

            if (nearest == null) {
                var trap = NearestTrap(center);
                var gap = trap != null ? ClosestGap(center, trap) : float.NaN;
                return $"X(사거리 원 중심 ({center.x:0.00},{center.y:0.00}) r {range:0.00} 안에 DragObj 없음" +
                       (trap != null ? $", 가장 가까운 곰덫 콜라이더까지 {gap:0.000}" : "") + ")";
            }

            if (!nearest.TryGetComponent<MouseTrap>(out _))
                return $"X(가장 가까운 DragObj가 곰덫이 아님: '{nearest.name}')";

            pickedTrap = nearest.attachedRigidbody;
            var dx = Mathf.Abs(skill.transform.position.x - nearest.transform.position.x);
            var need = nearest.transform.localScale.x / 2f + skill.transform.localScale.x / 2f;
            var pass = dx + 0.1f > need;
            return pass
                ? $"O('{nearest.name}', 위치 판정 통과 x거리+0.1 {dx + 0.1f:0.000} > {need:0.000})"
                : $"X(위치 판정 BoxPosCheck 거절: x거리+0.1 {dx + 0.1f:0.000} <= {need:0.000}, 곰덫 solid 폭 {SolidWidth(nearest):0.###}" +
                  " — DragSkill_HTY는 대상 폭을 localScale.x로 가정)";
        }

        private static float ClosestGap(Vector2 point, MouseTrap trap) {
            var best = float.PositiveInfinity;
            foreach (var c in trap.GetComponents<Collider2D>()) {
                if (c.isTrigger)
                    continue;
                best = Mathf.Min(best, Vector2.Distance(point, c.ClosestPoint(point)));
            }

            return best;
        }

        private static float SolidWidth(Collider2D any) {
            foreach (var c in any.GetComponents<BoxCollider2D>())
                if (!c.isTrigger)
                    return c.size.x * Mathf.Abs(c.transform.lossyScale.x);
            return float.NaN;
        }

        private void TrackHold(FixedJoint2D joint, Rigidbody2D body) {
            var box = joint != null && joint.enabled ? joint.connectedBody : null;
            var trap = box != null && box.GetComponent<MouseTrap>() != null ? box : null;

            if (trap != _heldTrap) {
                if (_heldTrap != null)
                    TrapDbg.Log($"곰덫 놓음: '{_heldTrap.name}' 위치 ({_heldTrap.position.x:0.00},{_heldTrap.position.y:0.00})");
                if (trap != null)
                    TrapDbg.Log($"곰덫 관절 연결: '{trap.name}' 질량 {trap.mass:0.##} 중력 {trap.gravityScale:0.##}");
                _heldTrap = trap;
                _nextSpeedLog = Time.time;
            }

            if (_heldTrap == null || Time.time < _nextSpeedLog)
                return;
            _nextSpeedLog = Time.time + SpeedLogInterval;
            TrapDbg.Log($"잡는 중 속도: 플레이어 vx {body.linearVelocity.x:0.00} / 곰덫 vx {_heldTrap.linearVelocity.x:0.00} vy {_heldTrap.linearVelocity.y:0.00}" +
                        $" 위치 ({_heldTrap.position.x:0.00},{_heldTrap.position.y:0.00})");
        }
    }
}
#endif
