using System.Collections;
using System.Collections.Generic;
using System.Text;
using LDY.PlayerMotion;
using LDY.PlayerMotion.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LDY.Tests.Drag {
    // 플레이 모드에서 실제 2D 물리를 고정 스텝으로 돌려 드래그·밀기를 재현한다.
    // 플레이어 한 스텝 = JJBPlayer.FixedUpdate와 같은 순서: 땅 판정 → 중력 → HorizontalMotor → 옆면 가드 → velocity 대입.
    // 잡기/놓기 = DragSkill_HTY와 같게: FixedJoint2D.connectedBody 연결, 상자 질량을 25로 바꿨다가 놓을 때 되돌리고 속도 0.
    // 상자는 2-3 상자(BoxStage2_LDY: 1×1, 질량 1000, 중력 1, 회전 고정 없음, 재질 없음)와 같은 값으로 만든다.
    // "_Record" 테스트는 보정 없이 어떻게 되는지 기록만 하고(TestContext 출력), 나머지는 보정(JointCarry)을 켜고 확인한다.
    public sealed class DragCarryPlayTests {
        private const float Dt = 0.02f;
        private const float BoxMass = 1000f;
        private const float GrabMass = 25f;
        private const int MaxSteps = 250;
        private const float Gap = 0.01f;

        private static readonly Vector2 CapsuleSize = new Vector2(0.87222874f, 1.0718682f);
        private static float HalfWidth => CapsuleSize.x * 0.5f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private SimulationMode2D _mode;
        private bool _ignoreJoined;
        private PlayerMoveSettings _settings;
        private PhysicsMaterial2D _playerMaterial;
        private JointCarry _carry;
        private JointGrabFit _grab;

        [UnitySetUp]
        public IEnumerator SetUp() {
            yield return null;
            _mode = Physics2D.simulationMode;
            Physics2D.simulationMode = SimulationMode2D.Script;
            _ignoreJoined = GroundSensor.IgnoreJoinedBodies;
            GroundSensor.IgnoreJoinedBodies = true;
            _settings = ScriptableObject.CreateInstance<PlayerMoveSettings>();
            _carry = new JointCarry();
            _grab = new JointGrabFit();
            MakeBlock("Floor", new Vector2(0f, -0.5f), new Vector2(60f, 1f));
        }

        [UnityTearDown]
        public IEnumerator TearDown() {
            _carry.Release();
            _grab.Restore();
            foreach (var go in _made)
                if (go != null)
                    Object.Destroy(go);
            _made.Clear();
            Object.Destroy(_settings);
            if (_playerMaterial != null)
                Object.Destroy(_playerMaterial);
            GroundSensor.IgnoreJoinedBodies = _ignoreJoined;
            Physics2D.simulationMode = _mode;
            yield return null;
        }

        // ── 평지에서 드래그로 2칸 끌기 ──

        [UnityTest]
        public IEnumerator Drag_Pull2Cells_WithoutCarry_Record() {
            var rig = FlatRig();
            var r = Run(rig, -1f, rig.Box, 2f, carry: false);
            TestContext.WriteLine("[보정 없음] 평지 2칸 끌기\n" + r);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Drag_Pull2Cells_WithCarry_Moves2Cells() {
            var rig = FlatRig();
            var r = Run(rig, -1f, rig.Box, 2f, carry: true);
            TestContext.WriteLine("[보정] 평지 2칸 끌기\n" + r);
            Assert.That(r.Reached, Is.True, "상자가 2칸 따라오지 않음\n" + r);
            Assert.That(Mathf.Abs(rig.Box.position.x - rig.Player.position.x - (rig.BoxStartX - rig.PlayerStartX)),
                Is.LessThan(0.1f), "관절 간격이 벌어짐");
            yield return null;
        }

        // ── 밀기로 1칸 밀기 ──

        [UnityTest]
        public IEnumerator Push1Cell_NoDrag_Record() {
            var rig = FlatRig();
            var r = Run(rig, 1f, rig.Box, 1f, carry: false, grab: false);
            TestContext.WriteLine($"[드래그 없이 몸으로 밀기, 상자 질량 {BoxMass}]\n" + r);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Push1Cell_WhileDragging_WithoutCarry_Record() {
            var rig = FlatRig();
            var r = Run(rig, 1f, rig.Box, 1f, carry: false);
            TestContext.WriteLine("[보정 없음] 잡은 채 1칸 밀기\n" + r);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Push1Cell_WhileDragging_WithCarry_Moves1Cell() {
            var rig = FlatRig();
            var r = Run(rig, 1f, rig.Box, 1f, carry: true);
            TestContext.WriteLine("[보정] 잡은 채 1칸 밀기\n" + r);
            Assert.That(r.Reached, Is.True, "상자가 1칸 밀리지 않음\n" + r);
            yield return null;
        }

        // ── 2×2로 쌓인 상자의 아래 칸 끌기 ──

        [UnityTest]
        public IEnumerator Stacked_PullBottom_WithoutCarry_Record() {
            var rig = StackRig();
            var r = Run(rig, -1f, rig.Box, 2f, carry: false);
            TestContext.WriteLine("[보정 없음] 쌓인 상자 아래 칸 2칸 끌기\n" + r + Describe(rig));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Stacked_PullBottom_WithCarry_ColumnFollows() {
            var rig = StackRig();
            var r = Run(rig, -1f, rig.Box, 2f, carry: true);
            TestContext.WriteLine("[보정] 쌓인 상자 아래 칸 2칸 끌기\n" + r + Describe(rig));
            Assert.That(r.Reached, Is.True, "아래 상자가 2칸 따라오지 않음\n" + r);
            var top = rig.Stack[0];
            Assert.That(Mathf.Abs(top.position.x - rig.Box.position.x), Is.LessThan(0.15f), "위 상자가 같이 오지 않음");
            Assert.That(top.position.y - rig.Box.position.y, Is.GreaterThan(0.9f), "위 상자가 떨어짐");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Stacked_PullBottom_CarryWithoutRiders_Record() {
            var rig = StackRig();
            _carry.CarryRiders = false;
            var r = Run(rig, -1f, rig.Box, 2f, carry: true);
            TestContext.WriteLine("[보정, 위 상자는 안 옮김] 쌓인 상자 아래 칸 2칸 끌기\n" + r + Describe(rig));
            yield return null;
        }

        // ── 잡는 순간: 상자가 플레이어 쪽으로 붙지 않는가 ──
        // 잡기 = DragSkill_HTY.UseSkill과 같은 순서(connectedBody → enabled → 질량 25). 관절은 Player 프리팹과 같은
        // 기본값(autoConfigureConnectedAnchor 켜짐, anchor 0, enableCollision 꺼짐). 보정 = DragAssist가 첫 물리 스텝 전에 부르는 JointGrabFit.

        private const float HoldTolerance = 0.02f;
        private const int HoldSteps = 30;

        [UnityTest]
        public IEnumerator Grab_Touching_HtyOnly_Record() {
            var rig = FlatRig();
            var h = Hold(rig, rig.Box, fit: false);
            TestContext.WriteLine("[태영 설정 그대로] 맞닿은 상자 잡기\n" + h);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Grab_Touching_KeepsDistance_NoOverlap() {
            var rig = FlatRig();
            var h = Hold(rig, rig.Box, fit: true);
            TestContext.WriteLine("[보정] 맞닿은 상자 잡기\n" + h);
            h.AssertKept();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Grab_WithGap_KeepsGap_NoOverlap() {
            var rig = new Rig();
            rig.Player = MakePlayer(new Vector2(0f, 0f));
            rig.Box = MakeBox("Box", new Vector2(HalfWidth + 0.5f + 0.2f, 0.5f));
            Settle(rig);
            var h = Hold(rig, rig.Box, fit: true);
            TestContext.WriteLine("[보정] 0.2 떨어진 상자 잡기(당겨 붙이지 않음)\n" + h);
            h.AssertKept();
            Assert.That(h.GapAfter, Is.GreaterThan(0.15f), "떨어진 상자를 당겨 붙임");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Grab_WhileWalkingInto_KeepsDistance_NoOverlap() {
            var rig = FlatRig();
            // 상자 쪽으로 걷던 중(밀던 중)에 잡는다.
            for (var i = 0; i < 15; i++)
                Step(rig, 1f, false);
            var h = Hold(rig, rig.Box, fit: true);
            TestContext.WriteLine("[보정] 밀던 중 잡기\n" + h);
            h.AssertKept();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Grab_Overlapping_PushesOutToContact() {
            var rig = FlatRig();
            // 잡기 직전 0.05 겹친 상태를 만든다(관절이 충돌을 끄므로 그대로 두면 겹친 채 붙든다).
            rig.Box.position += new Vector2(-(Gap + 0.05f), 0f);
            var h = Hold(rig, rig.Box, fit: true);
            TestContext.WriteLine("[보정] 0.05 겹친 채 잡기\n" + h);
            Assert.That(h.GapBefore, Is.LessThan(-0.03f), "겹친 상태를 못 만듦");
            Assert.That(h.GapAfter, Is.GreaterThanOrEqualTo(-JointGrabFit.OverlapTolerance), "잡은 뒤에도 겹침\n" + h);
            Assert.That(h.Jitter, Is.LessThan(HoldTolerance), "밀어낸 뒤 상자가 흔들림\n" + h);
            yield return null;
        }

        private sealed class HoldResult {
            public Vector2 OffsetBefore;
            public Vector2 OffsetFirst;
            public Vector2 OffsetAfter;
            public float GapBefore;
            public float GapFirst;
            public float GapAfter;
            public float MinGap = float.PositiveInfinity;
            public float MaxDrift;
            public float Jitter;
            public float AutoError;
            public JointGrabFit.Report Report;

            public void AssertKept() {
                Assert.That(Vector2.Distance(OffsetFirst, OffsetBefore), Is.LessThan(HoldTolerance), "잡는 순간 상자가 움직임\n" + this);
                Assert.That(MaxDrift, Is.LessThan(HoldTolerance), "잡은 동안 상대 위치가 벗어남\n" + this);
                Assert.That(MinGap, Is.GreaterThanOrEqualTo(-JointGrabFit.OverlapTolerance), "상자와 플레이어가 겹침\n" + this);
            }

            public override string ToString() =>
                $"  잡기 전 상대 위치 {OffsetBefore:F3} 거리 {GapBefore:0.000}\n" +
                $"  첫 스텝 뒤 {OffsetFirst:F3} 거리 {GapFirst:0.000}\n" +
                $"  {HoldSteps}스텝 뒤 {OffsetAfter:F3} 거리 {GapAfter:0.000}  최소 거리 {MinGap:0.000}  최대 벗어남 {MaxDrift:0.000}  최대 떨림 {Jitter:0.000}\n" +
                $"  자동 계산 관절 두 점 거리(잡는 순간) {AutoError:0.000}  보정 {(Report.Applied ? $"anchor {Report.AnchorAfter:F3} 옮김 {Report.Shift:F3}" : "안 함")}\n";
        }

        // 잡고 서 있기(입력 0, 보정 켜짐). 잡기 전과 같은 자리를 붙드는지 본다.
        private HoldResult Hold(Rig rig, Rigidbody2D target, bool fit) {
            var h = new HoldResult {
                OffsetBefore = target.position - rig.Player.position,
                GapBefore = GapOf(rig.Player, target)
            };

            rig.Joint.connectedBody = target;
            rig.Joint.enabled = true;
            target.mass = GrabMass;
            h.AutoError = JointGrabFit.AnchorError(rig.Joint, target);
            if (fit) {
                _grab.Track(rig.Joint);
                h.Report = _grab.Last;
            }

            var keep = h.OffsetBefore + (fit ? h.Report.Shift : Vector2.zero);
            var prev = h.OffsetBefore;
            for (var i = 0; i < HoldSteps; i++) {
                Step(rig, 0f, true);
                var offset = target.position - rig.Player.position;
                var gap = GapOf(rig.Player, target);
                if (i == 0) {
                    h.OffsetFirst = offset;
                    h.GapFirst = gap;
                } else {
                    h.Jitter = Mathf.Max(h.Jitter, Vector2.Distance(offset, prev));
                }

                h.MinGap = Mathf.Min(h.MinGap, gap);
                h.MaxDrift = Mathf.Max(h.MaxDrift, Vector2.Distance(offset, keep));
                prev = offset;
            }

            h.OffsetAfter = target.position - rig.Player.position;
            h.GapAfter = GapOf(rig.Player, target);
            return h;
        }

        private float GapOf(Rigidbody2D player, Rigidbody2D box) =>
            _grab.Closest(player, box, out var d) ? d.distance : float.NaN;

        // ── 장치 ──

        private sealed class Rig {
            public Rigidbody2D Player;
            public GroundSensor Sensor;
            public GravityBody Gravity;
            public FixedJoint2D Joint;
            public Rigidbody2D Box;
            public float PlayerStartX;
            public float BoxStartX;
            public readonly List<Rigidbody2D> Stack = new List<Rigidbody2D>();
        }

        private sealed class Result {
            public bool Reached;
            public int Steps;
            public float BoxMoved;
            public float PlayerMoved;
            public int GuardBlocks;
            public string LastGuard = "";
            public readonly StringBuilder Trace = new StringBuilder();

            public override string ToString() =>
                $"  도달 {(Reached ? "O" : "X")}  {Steps}스텝  상자 이동 {BoxMoved:+0.000;-0.000}  플레이어 이동 {PlayerMoved:+0.000;-0.000}" +
                $"  가드 막음 {GuardBlocks}회{(LastGuard != "" ? " (" + LastGuard + ")" : "")}\n{Trace}";
        }

        // 플레이어 오른쪽에 상자 하나.
        private Rig FlatRig() {
            var rig = new Rig();
            rig.Player = MakePlayer(new Vector2(0f, 0f));
            rig.Box = MakeBox("Box", new Vector2(HalfWidth + 0.5f + Gap, 0.5f));
            return Settle(rig);
        }

        // 플레이어 오른쪽에 2×2 상자. Box = 왼쪽 아래, Stack[0] = 왼쪽 위.
        private Rig StackRig() {
            var rig = new Rig();
            rig.Player = MakePlayer(new Vector2(0f, 0f));
            var x0 = HalfWidth + 0.5f + Gap;
            rig.Box = MakeBox("BottomLeft", new Vector2(x0, 0.5f));
            MakeBox("BottomRight", new Vector2(x0 + 1f, 0.5f));
            rig.Stack.Add(MakeBox("TopLeft", new Vector2(x0, 1.5f)));
            rig.Stack.Add(MakeBox("TopRight", new Vector2(x0 + 1f, 1.5f)));
            return Settle(rig);
        }

        private Rig Settle(Rig rig) {
            rig.Sensor = new GroundSensor(rig.Player);
            rig.Gravity = new GravityBody(rig.Player);
            rig.Joint = rig.Player.gameObject.AddComponent<FixedJoint2D>();
            rig.Joint.enableCollision = false;
            rig.Joint.dampingRatio = 0f;
            rig.Joint.frequency = 0f;
            rig.Joint.enabled = false;
            Physics2D.SyncTransforms();
            for (var i = 0; i < 25; i++)
                Step(rig, 0f, false);
            rig.PlayerStartX = rig.Player.position.x;
            rig.BoxStartX = rig.Box.position.x;
            return rig;
        }

        private Result Run(Rig rig, float input, Rigidbody2D target, float cells, bool carry, bool grab = true) {
            var saved = target.mass;
            if (grab) {
                rig.Joint.connectedBody = target;
                rig.Joint.enabled = true;
                target.mass = GrabMass;
            }

            var r = new Result();
            var start = target.position.x;
            var playerStart = rig.Player.position.x;
            for (var i = 0; i < MaxSteps; i++) {
                Step(rig, input, carry && grab);
                r.Steps = i + 1;
                var side = rig.Sensor.LastSide;
                if (side.Blocked) {
                    r.GuardBlocks++;
                    r.LastGuard = side.Reason ?? "";
                }

                if (i % 25 == 0)
                    r.Trace.AppendLine($"  [{i,3}] 플레이어 x {rig.Player.position.x:0.000} vx {rig.Player.linearVelocity.x:0.00}" +
                                       $"  상자 x {target.position.x:0.000} vx {target.linearVelocity.x:0.00}" +
                                       $"  반력 {(rig.Joint.enabled ? rig.Joint.reactionForce.magnitude : 0f):0.0}");
                if (Mathf.Abs(target.position.x - start) >= cells) {
                    r.Reached = true;
                    break;
                }
            }

            r.BoxMoved = target.position.x - start;
            r.PlayerMoved = rig.Player.position.x - playerStart;

            if (grab) {
                rig.Joint.connectedBody = null;
                rig.Joint.enabled = false;
                target.mass = saved;
                target.linearVelocity = Vector2.zero;
                _carry.Release();
            }

            return r;
        }

        // JJBPlayer.FixedUpdate(Tick → Drive) 다음 DragAssist.FixedUpdate, 그리고 물리 스텝.
        private void Step(Rig rig, float input, bool carry) {
            var s = _settings;
            var t = s.Tuning;
            var report = rig.Sensor.Sense(s.StandableLayers, s.MinGroundNormalY);
            rig.Gravity.Apply(report.Grounded, t);

            var body = rig.Player;
            var vx = HorizontalMotor.Step(body.linearVelocityX, input, report.Grounded, Dt, t);
            if (report.Grounded) {
                var limited = rig.Sensor.LimitSide(vx, Dt, s.StepTolerance);
                if (limited != vx) {
                    vx = limited;
                    if (body.linearVelocityY > report.SupportVelocityY)
                        body.linearVelocityY = report.SupportVelocityY;
                }
            }

            body.linearVelocityX = vx;
            if (carry && rig.Joint.enabled)
                _carry.Apply(body, rig.Joint.connectedBody);
            Physics2D.Simulate(Dt);
        }

        private static string Describe(Rig rig) {
            var sb = new StringBuilder("  최종 위치:");
            sb.Append($" 아래 {rig.Box.position}");
            foreach (var b in rig.Stack)
                sb.Append($" / {b.name} {b.position} 회전 {b.rotation:0.0}");
            return sb.AppendLine().ToString();
        }

        private void MakeBlock(string name, Vector2 center, Vector2 size) {
            var go = new GameObject(name);
            go.transform.position = center;
            go.AddComponent<BoxCollider2D>().size = size;
            _made.Add(go);
        }

        private Rigidbody2D MakeBox(string name, Vector2 center) {
            var go = new GameObject(name);
            go.transform.position = center;
            go.AddComponent<BoxCollider2D>().size = Vector2.one;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.mass = BoxMass;
            rb.gravityScale = 1f;
            _made.Add(go);
            return rb;
        }

        private Rigidbody2D MakePlayer(Vector2 feet) {
            var layer = LayerMask.NameToLayer("Player");
            var go = new GameObject("PlayerProbe") { layer = layer >= 0 ? layer : 0 };
            go.transform.position = feet;
            var body = go.AddComponent<Rigidbody2D>();
            body.mass = 1f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _playerMaterial ??= new PhysicsMaterial2D("ZeroFriction") { friction = 0f, bounciness = 0f };
            body.sharedMaterial = _playerMaterial;
            var capsule = go.AddComponent<CapsuleCollider2D>();
            capsule.size = CapsuleSize;
            capsule.offset = new Vector2(0f, CapsuleSize.y * 0.5f);
            _made.Add(go);
            return body;
        }
    }
}
