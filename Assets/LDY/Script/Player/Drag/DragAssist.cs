using System.Collections;
using LDY.PlayerMotion;
using UnityEngine;

namespace LDY.Script {
    // 태영 DragSkill_HTY가 켠 FixedJoint2D(잡은 상자)를 새 이동 코드와 맞물리게 하는 LDY 쪽 보정
    // 이동 코드(JJBPlayer.FixedUpdate → Drive)가 속도를 정한 뒤 돌아야 해서 실행 순서 뒤로
    // 태영 코드 수정 없음. 관절 상태(enabled, connectedBody)만 읽고, 잡는 순간에만 anchor 조정(JointGrabFit)
    [DefaultExecutionOrder(10000)]
    public sealed class DragAssist : MonoBehaviour {
        // F2 "드래그" 탭에서 토글
        public static bool CarryEnabled = true;
        public static bool GuardIgnorePushable = true;

        public static readonly JointCarry Carry = new JointCarry();
        public static readonly JointGrabFit Grab = new JointGrabFit();

        private static readonly WaitForFixedUpdate AfterStep = new WaitForFixedUpdate();

        private Rigidbody2D _body;
        private FixedJoint2D _joint;
        private DragSkill_HTY _skill;

        public static Rigidbody2D Body { get; private set; }
        public static FixedJoint2D Joint { get; private set; }
        public static DragSkill_HTY Skill { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install() {
            GroundSensor.SideExempt = IsPushable;
            var go = new GameObject(nameof(DragAssist)) { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            go.AddComponent<DragAssist>();
        }

        // DragObj 붙은 Dynamic 몸. 옆면 가드가 "높은 모서리"로 막지 않게
        public static bool IsPushable(Rigidbody2D self, Rigidbody2D other) =>
            GuardIgnorePushable && other != null && other.bodyType == RigidbodyType2D.Dynamic &&
            other.TryGetComponent<DragObj>(out _);

        private void OnEnable() => StartCoroutine(SampleAfterPhysics());

        private void OnDisable() {
            Carry.Release();
            Grab.Restore();
        }

        private void FixedUpdate() {
            Resolve();
            var box = _joint != null && _joint.enabled ? _joint.connectedBody : null;

            // 태영 UseSkill(Update)이 관절을 켠 뒤 첫 물리 스텝 전에 연결 순간 위치 고정
            Grab.Track(_joint);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            DragProbe.BeforeCarry(_body, _joint, _skill);
#endif
            if (CarryEnabled && box != null)
                Carry.Apply(_body, box);
            else if (Carry.Box != null)
                Carry.Release();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            DragProbe.AfterCarry(CarryEnabled && box != null);
#endif
        }

        private IEnumerator SampleAfterPhysics() {
            while (true) {
                yield return AfterStep;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                DragProbe.AfterPhysics();
#endif
            }
        }

        private void Resolve() {
            var body = MotionReadouts.Current?.Body;
            if (body == _body)
                return;

            Grab.Restore();
            _body = body;
            _skill = body != null ? body.GetComponentInChildren<DragSkill_HTY>(true) : null;
            _joint = _skill != null ? _skill.GetComponentInParent<FixedJoint2D>() : null;
            if (_joint == null && body != null)
                _joint = body.GetComponent<FixedJoint2D>();
            Body = _body;
            Joint = _joint;
            Skill = _skill;
        }
    }
}
