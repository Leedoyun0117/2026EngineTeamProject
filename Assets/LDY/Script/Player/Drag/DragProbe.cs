#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using LDY.Hud.Adapters;
using LDY.PlayerMotion;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LDY.Script {
    // F2 "드래그" 탭이 열려 있을 때만 매 물리 스텝을 기록한다. DragAssist가 세 시점에 부른다:
    // BeforeCarry(이동 코드가 속도를 넣은 직후) → AfterCarry(보정 후) → AfterPhysics(물리 스텝 뒤).
    public static class DragProbe {
        public const int Capacity = 300;

        public const string CsvHeader =
            "t,C,skill,canDrag,dragObj,jointOn,connected,reactX,reactY,pVxSet,pVxAfter,pVyAfter,grounded," +
            "box,boxVxSet,boxVxAfter,boxVyAfter,mass,bodyType,gravity,constraints,rot," +
            "guardBlocked,guardIn,guardOut,guardReason,guardExempt,carry,riders,ceiling,boxContacts,rangeCenter,rangeR,inRange,pick," +
            "gap,offsetX,offsetY,drift,jitter,facing,spriteOverlapPx,anchorErr";

        private static readonly PrivateField<bool> CanDragField = PrivateField<bool>.Find(typeof(DragSkill_HTY), "_canDrag");
        private static readonly PrivateField<GameObject> DragObjField =
            PrivateField<GameObject>.Find(typeof(DragSkill_HTY), "_dragObj");

        private static readonly LinkedList<string> Rows = new LinkedList<string>();
        private static readonly List<ContactPoint2D> Contacts = new List<ContactPoint2D>();
        private static readonly List<Rigidbody2D> RiderBuffer = new List<Rigidbody2D>();
        private static readonly JointCarry RiderFinder = new JointCarry();
        private static readonly ContactFilter2D SolidOnly = new ContactFilter2D { useTriggers = false };
        private static readonly JointGrabFit Measure = new JointGrabFit();
        private static readonly List<Collider2D> BoxColliders = new List<Collider2D>();

        private static Sample _pending;
        private static Rigidbody2D _prevBox;
        private static Vector2 _prevOffset;
        private static int _lastOpenFrame = -100;

        public static bool Paused;
        public static Sample Latest { get; private set; }
        public static int Count => Rows.Count;
        public static readonly Hints Seen = new Hints();

        // 탭이 그려지는 동안만 기록한다.
        public static void MarkOpen() => _lastOpenFrame = Time.frameCount;
        private static bool Recording => !Paused && Time.frameCount - _lastOpenFrame < 10;

        public static void Clear() {
            Rows.Clear();
            Seen.Reset();
            Latest = null;
        }

        public static string Csv() {
            var sb = new StringBuilder(CsvHeader).Append('\n');
            foreach (var row in Rows)
                sb.Append(row).Append('\n');
            return sb.ToString();
        }

        public static void BeforeCarry(Rigidbody2D body, FixedJoint2D joint, DragSkill_HTY skill) {
            _pending = null;
            if (!Recording || body == null)
                return;

            var s = new Sample {
                Time = Time.fixedTime,
                CPressed = Keyboard.current != null && Keyboard.current.cKey.isPressed,
                Body = body,
                Joint = joint,
                SkillFound = skill != null,
                SkillActive = skill != null && skill.isActiveAndEnabled,
                PlayerVxSet = body.linearVelocity.x
            };
            if (skill != null) {
                s.CanDrag = CanDragField != null ? CanDragField.Read(skill).ToString() : "?";
                var held = DragObjField != null ? DragObjField.Read(skill) : null;
                s.DragObj = held != null ? held.name : "-";
                ReadRange(skill, s);
            }

            if (joint != null) {
                s.JointOn = joint.enabled;
                s.Box = joint.enabled ? joint.connectedBody : null;
            }

            var sensor = GroundSensor.For(body);
            if (sensor != null) {
                s.Grounded = sensor.Last.Grounded;
                var side = sensor.LastSide;
                if (Mathf.Approximately(side.Time, Time.fixedTime)) {
                    s.GuardRan = true;
                    s.GuardBlocked = side.Blocked;
                    s.GuardIn = side.Input;
                    s.GuardOut = side.Output;
                    s.GuardReason = side.Reason ?? "";
                    s.GuardExempt = side.Exempted ?? "";
                    var blockerBody = side.Blocker != null ? side.Blocker.attachedRigidbody : null;
                    s.GuardBlockerIsBox = blockerBody != null && blockerBody.bodyType == RigidbodyType2D.Dynamic &&
                                          blockerBody.TryGetComponent<DragObj>(out _);
                }
            }

            _pending = s;
        }

        public static void AfterCarry(bool carried) {
            if (_pending == null)
                return;
            _pending.Carry = carried;
            if (_pending.Box != null)
                _pending.BoxVxSet = _pending.Box.linearVelocity.x;
        }

        public static void AfterPhysics() {
            var s = _pending;
            _pending = null;
            if (s == null || s.Body == null)
                return;

            s.PlayerVxAfter = s.Body.linearVelocity.x;
            s.PlayerVyAfter = s.Body.linearVelocity.y;
            if (s.Joint != null && s.JointOn)
                s.Reaction = s.Joint.reactionForce;

            var box = s.Box;
            if (box != null) {
                s.BoxName = box.name;
                s.BoxVxAfter = box.linearVelocity.x;
                s.BoxVyAfter = box.linearVelocity.y;
                s.Mass = box.mass;
                s.BodyType = box.bodyType.ToString();
                s.Gravity = box.gravityScale;
                s.Constraints = box.constraints.ToString().Replace(", ", "|");
                s.Rotation = box.rotation;
                ReadBoxContacts(box, s);
                ReadHold(box, s);
            } else {
                _prevBox = null;
            }

            Latest = s;
            Seen.Add(s);
            Rows.AddLast(s.ToCsv());
            while (Rows.Count > Capacity)
                Rows.RemoveFirst();
        }

        // 태영 DragSkill_HTY.UseSkill과 같은 질의: OverlapCircleAll(transform.position, _detectRange)에서 처음 만나는 DragObj.
        private static void ReadRange(DragSkill_HTY skill, Sample s) {
            s.RangeCenter = skill.transform.position;
            s.RangeRadius = skill._detectRange;
            var names = new List<string>();
            foreach (var hit in Physics2D.OverlapCircleAll(s.RangeCenter, s.RangeRadius)) {
                if (!hit.TryGetComponent<DragObj>(out _))
                    continue;
                names.Add(hit.name);
                if (s.Pick == "")
                    s.Pick = hit.name;
            }

            s.InRange = string.Join("|", names);
        }

        // 잡은 동안: 콜라이더 사이 거리(겹침), 상대 위치가 잡은 순간에서 벗어난 양(drift)과 한 스텝 변화(떨림),
        // 플레이어가 보는 방향, 플레이어 그림(스프라이트 사각형, 투명 여백 포함)이 상자 콜라이더에 들어간 폭.
        private static void ReadHold(Rigidbody2D box, Sample s) {
            s.Gap = Measure.Closest(s.Body, box, out var d) ? d.distance : float.NaN;
            s.Offset = box.position - s.Body.position;
            s.AnchorError = JointGrabFit.AnchorError(s.Joint, box);

            var grab = DragAssist.Grab.Last;
            s.Drift = grab.Applied && grab.BoxName == box.name
                ? Vector2.Distance(s.Offset, grab.CenterOffset + grab.Shift)
                : float.NaN;
            s.Jitter = _prevBox == box ? Vector2.Distance(s.Offset, _prevOffset) : 0f;
            _prevBox = box;
            _prevOffset = s.Offset;

            var visual = PlayerVisuals.For(s.Body);
            var sprite = visual != null && visual.Visual != null ? visual.Visual.GetComponent<SpriteRenderer>() : null;
            var side = s.Offset.x >= 0f ? 1 : -1;
            if (sprite != null) {
                var facing = sprite.flipX ? -1 : 1;
                s.Facing = (facing > 0 ? "오른쪽" : "왼쪽") + (facing == side ? "(상자 쪽)" : "(반대쪽)");
                s.FacingAway = facing != side;
                s.SpriteOverlapPx = SpriteIntoBox(sprite, box, side);
            } else {
                s.Facing = "그림 없음";
            }
        }

        // 그림 사각형의 상자 쪽 끝이 상자 콜라이더 면을 넘어간 폭(px). 0 이하면 안 닿음.
        private static float SpriteIntoBox(SpriteRenderer sprite, Rigidbody2D box, int side) {
            var ppu = sprite.sprite != null ? sprite.sprite.pixelsPerUnit : 0f;
            if (ppu <= 0f)
                return 0f;

            var boxBounds = new Bounds();
            var any = false;
            BoxColliders.Clear();
            box.GetAttachedColliders(BoxColliders);
            foreach (var c in BoxColliders) {
                if (c == null || c.isTrigger)
                    continue;
                if (!any)
                    boxBounds = c.bounds;
                else
                    boxBounds.Encapsulate(c.bounds);
                any = true;
            }

            if (!any)
                return 0f;
            var art = sprite.bounds;
            var into = side > 0 ? art.max.x - boxBounds.min.x : boxBounds.max.x - art.min.x;
            return into * ppu;
        }

        private static void ReadBoxContacts(Rigidbody2D box, Sample s) {
            Contacts.Clear();
            box.GetContacts(SolidOnly, Contacts);
            var riders = new List<string>();
            var ceiling = new List<string>();
            var all = new List<string>();
            foreach (var c in Contacts) {
                var other = JointCarry.Other(c, box);
                var collider = JointCarry.OtherCollider(c, box);
                var name = collider != null ? collider.name : "?";
                var above = c.normal.y <= -JointCarry.AboveNormalY;
                if (above && other != null && other.bodyType == RigidbodyType2D.Dynamic)
                    riders.Add(name);
                else if (above)
                    ceiling.Add(name);
                all.Add($"{name}({c.normal.x:0.0};{c.normal.y:0.0})");
            }

            RiderFinder.CollectRiders(box, s.Body, RiderBuffer);
            var stack = new List<string>();
            foreach (var rb in RiderBuffer)
                stack.Add($"{rb.name}:{rb.mass:0}");
            s.Riders = stack.Count > 0 ? string.Join("|", stack) : string.Join("|", riders);
            s.Ceiling = string.Join("|", ceiling);
            s.BoxContacts = string.Join("|", all);
        }

        public sealed class Sample {
            public float Time;
            public bool CPressed;
            public Rigidbody2D Body;
            public FixedJoint2D Joint;
            public bool SkillFound;
            public bool SkillActive;
            public string CanDrag = "?";
            public string DragObj = "-";
            public bool JointOn;
            public Rigidbody2D Box;
            public Vector2 Reaction;
            public float PlayerVxSet;
            public float PlayerVxAfter;
            public float PlayerVyAfter;
            public bool Grounded;
            public string BoxName = "";
            public float BoxVxSet;
            public float BoxVxAfter;
            public float BoxVyAfter;
            public float Mass;
            public string BodyType = "";
            public float Gravity;
            public string Constraints = "";
            public float Rotation;
            public bool GuardRan;
            public bool GuardBlocked;
            public float GuardIn;
            public float GuardOut;
            public string GuardReason = "";
            public string GuardExempt = "";
            public bool GuardBlockerIsBox;
            public bool Carry;
            public string Riders = "";
            public string Ceiling = "";
            public string BoxContacts = "";
            public Vector2 RangeCenter;
            public float RangeRadius;
            public string InRange = "";
            public string Pick = "";
            public float Gap = float.NaN;
            public Vector2 Offset;
            public float Drift = float.NaN;
            public float Jitter;
            public string Facing = "";
            public bool FacingAway;
            public float SpriteOverlapPx;
            public float AnchorError;

            public string ToCsv() {
                var c = CultureInfo.InvariantCulture;
                string F(float v) => v.ToString("0.###", c);
                string Q(string v) => "\"" + (v ?? "").Replace("\"", "'") + "\"";
                return string.Join(",",
                    F(Time), B(CPressed), SkillFound ? (SkillActive ? "on" : "off") : "none", CanDrag, Q(DragObj), B(JointOn),
                    Q(Box != null ? Box.name : ""), F(Reaction.x), F(Reaction.y), F(PlayerVxSet), F(PlayerVxAfter),
                    F(PlayerVyAfter), B(Grounded), Q(BoxName), F(BoxVxSet), F(BoxVxAfter), F(BoxVyAfter), F(Mass), BodyType,
                    F(Gravity), Q(Constraints), F(Rotation), GuardRan ? B(GuardBlocked) : "", GuardRan ? F(GuardIn) : "",
                    GuardRan ? F(GuardOut) : "", Q(GuardReason), Q(GuardExempt), B(Carry), Q(Riders), Q(Ceiling),
                    Q(BoxContacts), Q($"{F(RangeCenter.x)};{F(RangeCenter.y)}"), F(RangeRadius), Q(InRange), Q(Pick),
                    Box != null ? F(Gap) : "", Box != null ? F(Offset.x) : "", Box != null ? F(Offset.y) : "",
                    Box != null ? F(Drift) : "", Box != null ? F(Jitter) : "", Q(Facing),
                    Box != null ? F(SpriteOverlapPx) : "", Box != null ? F(AnchorError) : "");
            }

            private static string B(bool v) => v ? "1" : "0";
        }

        // 의심 원인별로 기록 중 그런 스텝이 몇 번 있었는지 센다.
        public sealed class Hints {
            public int Steps;
            public int JointSteps;
            public int PulledBack;       // (a) 관절 중 플레이어가 넣은 속도의 절반도 못 가고 상자도 거의 안 움직임
            public int GuardBlockedBox;  // (b) 가드가 막았는데 원인이 상자(Dynamic)
            public int GuardBlockedAny;
            public string LastGuardReason = "";
            public int Stacked;          // (c) 잡은 상자 위에 다른 몸
            public int Ceiling;          // (c) 잡은 상자가 천장/고정물에 위로 닿음
            public int MissedPick;       // (d) C를 누르고 있는데 관절이 안 켜졌고 사거리에 DragObj가 없음
            public int PickWithoutJoint; // C를 누르고 사거리에 DragObj도 있는데 관절이 안 켜짐(태영 쪽 상태 문제 후보)
            public string LastPickMiss = "";
            // (e) 잡은 동안
            public int Overlapped;       // 콜라이더가 0.01 넘게 겹친 스텝
            public float MinGap = float.PositiveInfinity;
            public float MaxDrift;       // 잡은 순간 상대 위치에서 벗어난 최대 거리
            public float MaxJitter;      // 한 스텝 상대 위치 변화 최대(떨림)
            public int Jittery;          // 한 스텝에 상대 위치가 0.01 넘게 흔들린 스텝
            public int FacingAway;       // 상자 반대쪽을 보는 스텝
            public int SpriteInto;       // 그림이 상자 면을 1px 넘게 넘어간 스텝
            public float MaxSpriteInto;
            public float MaxRotation;    // 상자 회전 절댓값 최대

            public void Reset() {
                Steps = JointSteps = PulledBack = GuardBlockedBox = GuardBlockedAny = Stacked = Ceiling = MissedPick =
                    PickWithoutJoint = Overlapped = Jittery = FacingAway = SpriteInto = 0;
                MinGap = float.PositiveInfinity;
                MaxDrift = MaxJitter = MaxSpriteInto = MaxRotation = 0f;
                LastGuardReason = LastPickMiss = "";
            }

            public void Add(Sample s) {
                Steps++;
                if (s.JointOn && s.Box != null) {
                    if (!float.IsNaN(s.Gap)) {
                        MinGap = Mathf.Min(MinGap, s.Gap);
                        if (s.Gap < -0.01f)
                            Overlapped++;
                    }

                    if (!float.IsNaN(s.Drift))
                        MaxDrift = Mathf.Max(MaxDrift, s.Drift);
                    MaxJitter = Mathf.Max(MaxJitter, s.Jitter);
                    if (s.Jitter > 0.01f)
                        Jittery++;
                    if (s.FacingAway)
                        FacingAway++;
                    if (s.SpriteOverlapPx > 1f)
                        SpriteInto++;
                    MaxSpriteInto = Mathf.Max(MaxSpriteInto, s.SpriteOverlapPx);
                    MaxRotation = Mathf.Max(MaxRotation, Mathf.Abs(s.Rotation));
                }

                if (s.JointOn) {
                    JointSteps++;
                    var want = Mathf.Abs(s.PlayerVxSet);
                    if (want > 0.5f && Mathf.Abs(s.PlayerVxAfter) < want * 0.5f && Mathf.Abs(s.BoxVxAfter) < want * 0.5f)
                        PulledBack++;
                    if (s.Riders != "")
                        Stacked++;
                    if (s.Ceiling != "")
                        Ceiling++;
                }

                if (s.GuardBlocked) {
                    GuardBlockedAny++;
                    LastGuardReason = s.GuardReason;
                    if (s.GuardBlockerIsBox)
                        GuardBlockedBox++;
                }

                if (s.CPressed && !s.JointOn) {
                    if (s.Pick == "") {
                        MissedPick++;
                        LastPickMiss = $"중심 ({s.RangeCenter.x:0.00},{s.RangeCenter.y:0.00}) r {s.RangeRadius:0.00}";
                    } else {
                        PickWithoutJoint++;
                        LastPickMiss = $"사거리 안 {s.Pick}, canDrag {s.CanDrag}, 스킬 {(s.SkillActive ? "켜짐" : "꺼짐/없음")}";
                    }
                }
            }
        }
    }
}
#endif
