using System.Collections.Generic;
using JJB.Script.MovingBlock;
using JJB.Script.Player;
using LDY.BoxMove.Core;
using UnityEngine;

namespace LDY.Script {
    // 플레이어-상자 관계를 읽기만. 판정은 BoxMoveTracker(Core)
    // 드래그: 태영 DragSkill_HTY가 잡을 때 켜는 FixedJoint2D(enabled, connectedBody) 읽기(구버전 방식)
    //   새 DragSkill_HTY(02b35c5)는 관절을 끄고 상자를 직접 옮겨서 잡은 상태는 DragHoldReader로 읽음
    //   _dragObj·_joint가 private이라 같은 관절을 같은 방법(GetComponentInParent)으로 탐색
    // 몸으로 밀기: 플레이어 Rigidbody2D 실제 접촉 중 상자와의 수평 접촉(|n.x| > 0.7) 우선
    //   접촉 없을 때만 몸 좌우 얇은 overlap 보조 사용(옆면 가드가 0.01 앞에서 멈춘 경우 대비)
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
        private DragHoldReader _drag;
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
            _drag = new DragHoldReader(transform);
            AnimDbg.Log($"BoxPoseProbe 준비: 관절 {(_joint != null ? _joint.gameObject.name : "없음")}, "
                        + $"몸 콜라이더 {(_body != null ? _body.GetType().Name : "없음")}, 입력 {(_input != null ? "JJBPlayerInput" : "없음")}", this);
        }

        // DragSkill_HTY.Init과 같은 탐색: 스킬 오브젝트에서 GetComponentInParent<FixedJoint2D>()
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

            // 새 DragSkill_HTY(02b35c5) 대응: 잡은 상태를 관절과 같은 드래그 신호로 변환
            // 판정(상자 쪽 입력=Push, 반대=Pull, 입력 없음=마지막 클립 정지)은 BoxMoveTracker가 관절 경로와 동일하게 처리
            if (_drag != null && _drag.TryGetHeld(out var heldOffset)) {
                _facts = new BoxMoveFacts(true, heldOffset, 0, inputX);
                _label = "drag";
                return;
            }

            // 실제 접촉(법선 수평인 상자 접촉) 우선, 없을 때만 옆면 overlap 보조
            // 접촉이 있으면 상자가 벽에 막혀 안 움직여도 닿은 걸로 봄(입력이 상자 쪽이면 Push 유지)
            var touch = ContactSide(inputX, out var touched);
            if (touch == 0)
                touch = TouchSide(inputX, out touched);
            _facts = new BoxMoveFacts(false, 0f, touch, inputX);
            _label = touched != null ? touched.name : "";
        }

        private const float HorizontalNormal = 0.7f;
        private readonly ContactPoint2D[] _contacts = new ContactPoint2D[16];

        // 법선 수평(|n.x| > 0.7)인 상자 접촉만. 양쪽 다면 입력 쪽
        // 법선 부호 규약에 기대지 않고 접촉점이 몸 중심 어느 쪽인지로 판단
        private int ContactSide(float inputX, out Collider2D touched) {
            touched = null;
            if (_rb == null || _body == null || !_body.enabled)
                return 0;

            Collider2D right = null, left = null;
            var centerX = _body.bounds.center.x;
            var count = _rb.GetContacts(_contacts);
            for (var i = 0; i < count; i++) {
                var c = _contacts[i];
                if (Mathf.Abs(c.normal.x) <= HorizontalNormal)
                    continue;

                var other = c.collider != null && c.collider.attachedRigidbody != _rb ? c.collider : c.otherCollider;
                if (other == null || other.attachedRigidbody == _rb || !IsBox(other))
                    continue;

                if (c.point.x >= centerX)
                    right ??= other;
                else
                    left ??= other;
            }

            if (right != null && (left == null || inputX >= 0f)) {
                touched = right;
                return 1;
            }

            touched = left;
            return left != null ? -1 : 0;
        }

        // 보조용. 양쪽 다 닿으면 입력 쪽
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

        private Collider2D BoxBeside(int dir) => BoxBeside(dir, touchSkin);

        private Collider2D BoxBeside(int dir, float skin) {
            var bounds = _body.bounds;
            var x = dir > 0 ? bounds.max.x + skin * 0.5f : bounds.min.x - skin * 0.5f;
            var size = new Vector2(skin, bounds.size.y * touchBand);
            _hits.Clear();
            Physics2D.OverlapBox(new Vector2(x, bounds.center.y), size, 0f, _filter, _hits);
            foreach (var hit in _hits)
                if (hit != null && hit.attachedRigidbody != _rb && IsBox(hit))
                    return hit;
            return null;
        }

        // ---- [AnimDbg] 로그용 진단(판정에는 쓰지 않는다) ----
        private const float DiagReach = 0.5f;

        // 주기 로그 조건
        public bool NearBox {
            get {
                Evaluate();
                return _facts.Dragging || _facts.TouchSide != 0;
            }
        }

        // 관절, 실제 접촉, 보조 overlap, 몸 끝 ↔ 가까운 상자 간격
        public string Diagnose() {
            if (_body == null)
                return "몸 콜라이더 없음";

            var jointText = _joint == null ? "없음" : _joint.enabled ? "켜짐[" + (_joint.connectedBody != null ? _joint.connectedBody.name : "-") + "]" : "꺼짐";
            var inputX = _input != null ? _input.MoveDir.x : 0f;
            var contactSide = ContactSide(inputX, out var contact);
            return $"관절 {jointText} | 드래그 {(_drag != null ? _drag.Describe() : "-")} | 접촉 {contactSide}[{Name(contact)}] | overlap R[{Name(BoxBeside(1))}] L[{Name(BoxBeside(-1))}]"
                   + $" | 간격 R {Gap(1)} L {Gap(-1)}";
        }

        // 없으면 "-"
        private string Gap(int dir) {
            var box = BoxBeside(dir, DiagReach);
            if (box == null)
                return "-";
            var d = Physics2D.Distance(_body, box);
            return d.isValid ? d.distance.ToString("0.000") + "[" + box.name + "]" : "?";
        }

        private static string Name(Collider2D c) => c != null ? c.name : "-";

        // DragObj(HTY) 또는 PushableBlock(JJB) 부착, 혹은 태그 PushBlock/Box
        private static bool IsBox(Collider2D other) =>
            other.GetComponentInParent<DragObj>() != null || other.GetComponentInParent<PushableBlock>() != null
            || other.CompareTag("PushBlock") || other.CompareTag("Box");
    }
}
