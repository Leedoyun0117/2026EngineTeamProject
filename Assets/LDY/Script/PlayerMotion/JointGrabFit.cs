using System.Collections.Generic;
using UnityEngine;

namespace LDY.PlayerMotion {
    // 드래그 관절(FixedJoint2D)이 새 상자에 연결된 직후, 물리 스텝 전에 anchor를 "연결 순간의 상대 위치"로 맞춘다.
    // 태영 DragSkill_HTY는 connectedBody만 넣고 켜며, 관절은 autoConfigureConnectedAnchor(켜짐)에 맡긴다.
    // 자동 계산이 연결 순간의 위치를 못 잡으면 관절이 상자를 기준점(플레이어 원점)으로 끌어당기고,
    // 관절은 둘 사이 충돌을 끄므로(enableCollision 0) 상자가 플레이어에 파고든다. 여기서는 자동 계산을 끄고
    // anchor = 플레이어 기준 상자 중심, connectedAnchor = 상자 원점으로 직접 넣어 지금 거리를 그대로 붙든다.
    // 잡을 때 이미 콜라이더가 겹쳐 있으면 겹침만큼 상자를 밀어낸 자리(맞닿은 위치)를 목표로 삼는다.
    // 놓으면 자동 계산 설정을 원래대로 돌린다. 관절은 플레이어(태영) 컴포넌트라 실행 중 값만 바꾼다.
    public sealed class JointGrabFit {
        // 이보다 깊게 겹쳐 있을 때만 밀어낸다(접촉 여유 안의 미세한 겹침은 무시).
        public const float OverlapTolerance = 0.001f;

        private readonly List<Collider2D> _a = new List<Collider2D>();
        private readonly List<Collider2D> _b = new List<Collider2D>();

        private FixedJoint2D _joint;
        private Rigidbody2D _box;
        private bool _touched;
        private bool _savedAuto;

        // 연결 순간 상대 위치 유지(anchor 직접 지정).
        public bool KeepOffset = true;

        // 잡을 때 콜라이더가 겹쳐 있으면 맞닿은 위치로 밀어낸다(KeepOffset이 켜져 있을 때만).
        public bool ResolveOverlap = true;

        // 떨어진 채 잡아도 맞닿은 위치까지 당겨 붙인다. 상자가 순간이동하므로 기본은 끔.
        public bool SnapToContact;

        public Report Last { get; private set; }
        public Rigidbody2D Box => _box;

        // 물리 스텝 전에 매번 부른다. 새 연결을 처음 본 스텝에만 맞춘다.
        public void Track(FixedJoint2D joint) {
            var box = joint != null && joint.enabled ? joint.connectedBody : null;
            if (box == null || !KeepOffset) {
                Restore();
                _box = null;
                return;
            }

            if (joint == _joint && box == _box)
                return;

            Restore();
            _joint = joint;
            _box = box;
            Last = Fit(joint, box);
        }

        // 자동 계산 설정을 원래대로 돌린다(놓았을 때, 보정을 껐을 때).
        public void Restore() {
            if (_touched && _joint != null)
                _joint.autoConfigureConnectedAnchor = _savedAuto;
            _touched = false;
        }

        private Report Fit(FixedJoint2D joint, Rigidbody2D box) {
            var player = joint.attachedRigidbody;
            var r = new Report {
                Time = UnityEngine.Time.fixedTime,
                BoxName = box.name,
                AutoConfigure = joint.autoConfigureConnectedAnchor,
                AnchorBefore = joint.anchor,
                ConnectedAnchorBefore = joint.connectedAnchor,
                AutoError = AnchorError(joint, box)
            };
            if (player == null)
                return r;

            r.CenterOffset = box.position - player.position;
            var gap = Closest(player, box, out var distance);
            r.Gap = gap ? distance.distance : float.NaN;

            var shift = Vector2.zero;
            if (gap) {
                var overlapped = distance.isOverlapped && distance.distance < -OverlapTolerance;
                var apart = !distance.isOverlapped && distance.distance > OverlapTolerance;
                // B(상자)를 pointA - pointB만큼 옮기면 두 콜라이더가 맞닿는다(겹침이면 밀어내고, 떨어졌으면 당긴다).
                if ((overlapped && ResolveOverlap) || (apart && SnapToContact))
                    shift = distance.pointA - distance.pointB;
            }

            r.Shift = shift;
            var target = box.position + shift;

            _savedAuto = joint.autoConfigureConnectedAnchor;
            _touched = true;
            joint.autoConfigureConnectedAnchor = false;
            joint.anchor = BodyLocal(player, target);
            joint.connectedAnchor = Vector2.zero;
            r.AnchorAfter = joint.anchor;
            r.ConnectedAnchorAfter = joint.connectedAnchor;
            r.Applied = true;
            return r;
        }

        // 관절이 맞추려는 두 점(플레이어 쪽 anchor, 상자 쪽 connectedAnchor)의 월드 거리. 0이면 지금 위치를 그대로 붙든다.
        public static float AnchorError(FixedJoint2D joint, Rigidbody2D box) {
            var player = joint != null ? joint.attachedRigidbody : null;
            if (player == null || box == null)
                return 0f;
            var a = player.GetRelativePoint(Scaled(joint.anchor, player));
            var b = box.GetRelativePoint(Scaled(joint.connectedAnchor, box));
            return Vector2.Distance(a, b);
        }

        // 두 몸의 실제(트리거 아닌) 콜라이더 사이 가장 가까운 거리. 음수면 겹침. A = 플레이어, B = 상자.
        public bool Closest(Rigidbody2D player, Rigidbody2D box, out ColliderDistance2D best) {
            best = default;
            if (player == null || box == null)
                return false;

            _a.Clear();
            _b.Clear();
            player.GetAttachedColliders(_a);
            box.GetAttachedColliders(_b);
            var found = false;
            foreach (var a in _a) {
                if (a == null || a.isTrigger || !a.enabled)
                    continue;
                foreach (var b in _b) {
                    if (b == null || b.isTrigger || !b.enabled)
                        continue;
                    var d = Physics2D.Distance(a, b);
                    if (!d.isValid || (found && d.distance >= best.distance))
                        continue;
                    best = d;
                    found = true;
                }
            }

            return found;
        }

        // 관절 anchor는 몸 transform의 로컬 좌표(크기 포함). GetPoint는 위치·회전만 되돌리므로 크기로 나눈다.
        private static Vector2 BodyLocal(Rigidbody2D body, Vector2 world) {
            var local = body.GetPoint(world);
            var s = body.transform.lossyScale;
            return new Vector2(Mathf.Approximately(s.x, 0f) ? local.x : local.x / s.x,
                Mathf.Approximately(s.y, 0f) ? local.y : local.y / s.y);
        }

        private static Vector2 Scaled(Vector2 local, Rigidbody2D body) {
            var s = body.transform.lossyScale;
            return new Vector2(local.x * s.x, local.y * s.y);
        }

        public struct Report {
            public bool Applied;
            public float Time;
            public string BoxName;
            public bool AutoConfigure;
            public Vector2 AnchorBefore;
            public Vector2 ConnectedAnchorBefore;
            public float AutoError;        // 태영 설정(자동 계산) 그대로였다면 관절이 메우려 했을 거리
            public Vector2 CenterOffset;   // 잡기 직전 상자 중심 - 플레이어 원점
            public float Gap;              // 잡기 직전 콜라이더 사이 거리(음수 = 겹침)
            public Vector2 Shift;          // 겹침 풀기/붙이기로 옮긴 목표
            public Vector2 AnchorAfter;
            public Vector2 ConnectedAnchorAfter;
        }
    }
}
