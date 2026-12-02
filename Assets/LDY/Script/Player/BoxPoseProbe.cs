using JJB.Script.MovingBlock;
using JJB.Script.Player;
using UnityEngine;

namespace LDY.Script {
    // 플레이어가 상자를 미는지·드래그하는지 읽기만 한다. 드래그는 태영 DragSkill_HTY가 켜는 FixedJoint2D, 밀기는 옆면 접촉 + 입력.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    public class BoxPoseProbe : MonoBehaviour, IBoxPoseSource {
        [Tooltip("접촉 법선의 x 성분이 이보다 크면 옆면으로 본다")]
        [SerializeField] [Range(0.1f, 1f)] private float sideNormal = 0.7f;

        private readonly ContactPoint2D[] _contacts = new ContactPoint2D[16];
        private Rigidbody2D _rb;
        private FixedJoint2D _joint;
        private JJBPlayerInput _input;
        private IPlayerMotionSource _motion;
        private BoxPose _pose;
        private int _side;
        private int _frame = -1;

        public BoxPose BoxPose {
            get {
                Evaluate();
                return _pose;
            }
        }

        public int BoxSide {
            get {
                Evaluate();
                return _side;
            }
        }

        private void Awake() {
            _rb = GetComponent<Rigidbody2D>();
            _joint = GetComponent<FixedJoint2D>();
            _input = GetComponent<JJBPlayerInput>();
            _motion = GetComponent<IPlayerMotionSource>();
        }

        private void Evaluate() {
            if (_frame == Time.frameCount)
                return;

            _frame = Time.frameCount;
            var dragging = TryDragSide(out var dragSide);
            var contact = dragging ? 0 : ContactSide();
            var grounded = _motion != null && _motion.IsGrounded;
            var inputX = _input != null ? _input.MoveDir.x : 0f;
            _pose = BoxPoseRules.Resolve(dragging, grounded, contact, inputX);
            _side = dragging ? dragSide : contact;
        }

        private bool TryDragSide(out int side) {
            side = 0;
            if (_joint == null || !_joint.enabled || _joint.connectedBody == null)
                return false;

            var dx = _joint.connectedBody.position.x - _rb.position.x;
            side = dx > 0f ? 1 : dx < 0f ? -1 : 0;
            return true;
        }

        // 접촉 법선은 상대에서 플레이어 쪽을 향한다. 오른쪽 상자면 법선 x가 음수.
        private int ContactSide() {
            if (_rb == null)
                return 0;

            var count = _rb.GetContacts(_contacts);
            for (var i = 0; i < count; i++) {
                var contact = _contacts[i];
                if (!IsBox(contact.collider))
                    continue;
                if (contact.normal.x < -sideNormal)
                    return 1;
                if (contact.normal.x > sideNormal)
                    return -1;
            }

            return 0;
        }

        private static bool IsBox(Collider2D other) =>
            other != null && (other.GetComponentInParent<DragObj>() != null || other.GetComponentInParent<PushableBlock>() != null);
    }
}
