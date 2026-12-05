using System.Collections.Generic;
using JJB.Script.MovingBlock;
using JJB.Script.Player;
using LDY.BoxMove.Core;
using UnityEngine;

namespace LDY.Script {
    // 플레이어와 상자의 관계를 읽기만 한다. 판정은 BoxMoveTracker(Core)가 한다.
    // 드래그: 태영 DragSkill_HTY가 잡을 때 켜는 FixedJoint2D(enabled, connectedBody)를 읽는다.
    //   DragSkill_HTY의 잡은 상자(_dragObj)와 관절(_joint)은 private이라, 같은 관절을 같은 방법(GetComponentInParent)으로 찾는다.
    // 몸으로 밀기: 몸 콜라이더 좌우에 얇은 상자를 겹쳐 보아 상자 옆면이 닿았는지 본다.
    //   (접촉점 방향 순서에 기대지 않고, 옆면 가드가 0.01 앞에서 멈춘 경우도 잡는다.)
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    public class BoxPoseProbe : MonoBehaviour, IBoxPoseSource {
        [Tooltip("몸 콜라이더 옆으로 이 거리(월드 단위) 안에 상자 옆면이 있으면 닿은 것으로 본다")]
        [SerializeField] [Range(0.005f, 0.3f)] private float touchSkin = 0.06f;

        [Tooltip("옆면 검사 높이 = 몸 높이 × 이 값(가운데 기준). 발밑 바닥과 머리 위 천장을 빼기 위함")]
        [SerializeField] [Range(0.1f, 1f)] private float touchBand = 0.6f;

        private readonly List<Collider2D> _hits = new List<Collider2D>(8);
        private readonly Collider2D[] _attached = new Collider2D[8];
        private ContactFilter2D _filter;
        private Rigidbody2D _rb;
        private Collider2D _body;
        private FixedJoint2D _joint;
        private JJBPlayerInput _input;
        private BoxMoveFacts _facts;
        private string _label = "";
        private int _frame = -1;

        public BoxMoveFacts BoxFacts {
            get {
                Evaluate();
                return _facts;
            }
        }

        public string BoxLabel {
            get {
                Evaluate();
                return _label;
            }
        }

        private void Awake() {
            _rb = GetComponent<Rigidbody2D>();
            _input = GetComponent<JJBPlayerInput>();
            _filter = new ContactFilter2D { useTriggers = false };
            _body = FindBodyCollider();
            _joint = FindDragJoint();
            AnimDbg.Log($"BoxPoseProbe 준비: 관절 {(_joint != null ? _joint.gameObject.name : "없음")}, "
                        + $"몸 콜라이더 {(_body != null ? _body.GetType().Name : "없음")}, 입력 {(_input != null ? "JJBPlayerInput" : "없음")}", this);
        }

        // DragSkill_HTY.Init과 같은 관절: 스킬 오브젝트에서 GetComponentInParent<FixedJoint2D>().
        private FixedJoint2D FindDragJoint() {
            var skill = GetComponentInChildren<DragSkill_HTY>(true);
            var joint = skill != null ? skill.GetComponentInParent<FixedJoint2D>() : null;
            return joint != null ? joint : GetComponent<FixedJoint2D>();
        }

        private Collider2D FindBodyCollider() {
            var count = _rb.GetAttachedColliders(_attached);
            for (var i = 0; i < count; i++)
                if (_attached[i].enabled && !_attached[i].isTrigger)
                    return _attached[i];
            return null;
        }

        private void Evaluate() {
            if (_frame == Time.frameCount)
                return;

            _frame = Time.frameCount;
            var inputX = _input != null ? _input.MoveDir.x : 0f;
            var box = _joint != null && _joint.enabled ? _joint.connectedBody : null;
            if (box != null) {
                _facts = new BoxMoveFacts(true, box.position.x - _rb.position.x, 0, inputX);
                _label = box.name;
                return;
            }

            var touch = TouchSide(inputX, out var touched);
            _facts = new BoxMoveFacts(false, 0f, touch, inputX);
            _label = touched != null ? touched.name : "";
        }

        // 양쪽 모두 닿으면 입력 쪽을 고른다.
        private int TouchSide(float inputX, out Collider2D touched) {
            touched = null;
            if (_body == null || !_body.enabled)
                return 0;

            var right = BoxBeside(1);
            var left = BoxBeside(-1);
            if (right != null && (left == null || inputX >= 0f)) {
                touched = right;
                return 1;
            }

            touched = left;
            return left != null ? -1 : 0;
        }

        private Collider2D BoxBeside(int dir) {
            var bounds = _body.bounds;
            var x = dir > 0 ? bounds.max.x + touchSkin * 0.5f : bounds.min.x - touchSkin * 0.5f;
            var size = new Vector2(touchSkin, bounds.size.y * touchBand);
            _hits.Clear();
            Physics2D.OverlapBox(new Vector2(x, bounds.center.y), size, 0f, _filter, _hits);
            foreach (var hit in _hits)
                if (hit != null && hit.attachedRigidbody != _rb && IsBox(hit))
                    return hit;
            return null;
        }

        // 밀 수 있는 상자: DragObj(HTY) 또는 PushableBlock(JJB)이 붙어 있거나 태그가 PushBlock/Box.
        private static bool IsBox(Collider2D other) =>
            other.GetComponentInParent<DragObj>() != null || other.GetComponentInParent<PushableBlock>() != null
            || other.CompareTag("PushBlock") || other.CompareTag("Box");
    }
}
