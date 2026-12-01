using System.Collections.Generic;
using System.Linq;
using LDY.PlayerMotion;
using LDY.PlayerMotion.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LDY.Tests.PlayerMotion {
    // 실제 2D 물리를 고정 스텝으로 돌려 땅 판정과 옆면 접촉을 확인한다.
    public sealed class PlayerContactPhysicsTests {
        private const float Dt = 0.02f;
        private const string BoxPrefab = "Assets/Main/02.Prefabs/Obj/Box.prefab";
        private const string DoorPrefab = "Assets/HES/prefab/StandardDoor.prefab";
        private const string PistonPrefab = "Assets/LDY/Prefab/Objects/Piston_LDY.prefab";

        private static readonly Vector2 CapsuleSize = new Vector2(0.87222874f, 1.0718682f);

        private readonly List<GameObject> _made = new List<GameObject>();
        private SimulationMode2D _mode;
        private PlayerMoveSettings _settings;
        private PhysicsMaterial2D _material;

        [SetUp]
        public void SetUp() {
            _mode = Physics2D.simulationMode;
            Physics2D.simulationMode = SimulationMode2D.Script;
            _settings = ScriptableObject.CreateInstance<PlayerMoveSettings>();
        }

        [TearDown]
        public void TearDown() {
            foreach (var go in _made)
                if (go != null)
                    Object.DestroyImmediate(go);
            _made.Clear();
            Object.DestroyImmediate(_settings);
            if (_material != null)
                Object.DestroyImmediate(_material);
            Physics2D.simulationMode = _mode;
        }

        [TestCase(BoxPrefab)]
        [TestCase(DoorPrefab)]
        [TestCase(PistonPrefab)]
        public void StandingOnObjectPrefab_IsGrounded(string path) {
            var top = SpawnPrefabTop(path);
            var body = MakePlayer(top);
            Simulate(body, 15);

            var report = new GroundSensor(body).Sense(_settings.StandableLayers, _settings.MinGroundNormalY);
            Assert.That(report.Grounded, Is.True, $"{path} 위에서 grounded가 아님 (y={body.position.y:0.###}, top={top.y:0.###})");
        }

        [Test]
        public void OldGroundOnlyMask_DoorIsNotGround_ReproducesFallBug() {
            var body = MakePlayer(SpawnPrefabTop(DoorPrefab));
            Simulate(body, 15);

            var oldMask = 1 << LayerMask.NameToLayer("Ground");
            Assert.That(new GroundSensor(body).Sense(oldMask, _settings.MinGroundNormalY).Grounded, Is.False);
        }

        [TestCase("Default")]
        [TestCase("Ground")]
        [TestCase("Object")]
        public void StandingOnStandableLayer_IsGrounded(string layer) {
            MakeBlock("Floor", new Vector2(0f, -0.5f), new Vector2(4f, 1f), LayerMask.NameToLayer(layer));
            var body = MakePlayer(Vector2.zero);
            Simulate(body, 15);

            Assert.That(new GroundSensor(body).Sense(_settings.StandableLayers, _settings.MinGroundNormalY).Grounded, Is.True);
        }

        [Test]
        public void TriggerUnderFeet_IsNotGround() {
            var floor = MakeBlock("Trigger", new Vector2(0f, -0.5f), new Vector2(4f, 1f), 0);
            floor.GetComponent<Collider2D>().isTrigger = true;
            MakeBlock("Floor", new Vector2(0f, -5f), new Vector2(4f, 1f), 6);
            var body = MakePlayer(Vector2.zero);
            Simulate(body, 3);

            Assert.That(new GroundSensor(body).Sense(_settings.StandableLayers, _settings.MinGroundNormalY).Grounded, Is.False);
        }

        [Test]
        public void WallSide_IsNotGround() {
            MakeBlock("Wall", new Vector2(1f, 3f), new Vector2(1f, 6f), 6);
            var body = MakePlayer(new Vector2(1f - 0.5f - CapsuleSize.x * 0.5f, 2f));
            body.gravityScale = 0f;
            body.linearVelocity = new Vector2(3f, 0f);
            Simulate(body, 3);

            Assert.That(new GroundSensor(body).Sense(_settings.StandableLayers, _settings.MinGroundNormalY).Grounded, Is.False);
        }

        // 옆면 접촉 조건. OldInstant = 버그가 보고된 예전 코드(매 스텝 vx = 5 대입, 중력 스케일 3, 하강 ×2.5).
        // NewMotor = 지금 코드(HorizontalMotor 가속, GravityRule 중력).
        public enum Drive { OldInstant, NewMotor }

        private const float ObstacleLeft = 2f;
        private const float LowCorner = 0.3f;
        private const int WalkSteps = 120;
        private const float OldMoveSpeed = 5f;
        private const float OldGravityScale = 3f;
        private const float OldFallMultiplier = 2.5f;
        private const float GuardRiseLimit = 0.02f;
        private static float Radius => CapsuleSize.x * 0.5f;

        private readonly struct WalkResult {
            public WalkResult(float startY, float maxY, float maxX, string firstContact) {
                StartY = startY;
                MaxY = maxY;
                MaxX = maxX;
                FirstContact = firstContact;
            }

            public float StartY { get; }
            public float MaxY { get; }
            public float MaxX { get; }
            public string FirstContact { get; }
            public float Rise => MaxY - StartY;

            public override string ToString() =>
                $"y {StartY:0.####} → 최대 {MaxY:0.####} (상승 {Rise:0.####}), 최대 x {MaxX:0.###}, 첫 장애물 접촉 {FirstContact}";
        }

        // 아래 반구가 높이 h 모서리에 닿을 때 법선의 세로 성분(sin)과, 수평 속도 u가 한 스텝에 만드는 위쪽 속도.
        private static float CornerSin(float h) => (Radius - h) / Radius;

        private static float KickPerStep(float u, float h) {
            var s = CornerSin(h);
            return u * Mathf.Sqrt(1f - s * s) * s;
        }

        private float FirstStepGravity(Drive drive) =>
            drive == Drive.OldInstant ? OldGravityScale * Mathf.Abs(Physics2D.gravity.y) * Dt : _settings.Tuning.Launch.Gravity * Dt;

        [Test]
        [Explicit("가설 재현 실패(2026-12-01 측정 상승 0.0038). player_feel_report.md 7-5 참고")]
        public void Cause_OldInstantDrive_ClimbsLowCorner() {
            var kick = KickPerStep(OldMoveSpeed, LowCorner);
            Assume.That(kick, Is.GreaterThan(FirstStepGravity(Drive.OldInstant)), "조건상 매 스텝 위로 받는 속도가 중력보다 커야 계속 오름");

            var r = WalkInto(LowCorner, Drive.OldInstant, false);
            TestContext.WriteLine($"가드 없음, OldInstant: {r} / 예측 스텝당 {kick:0.###} > 중력 {FirstStepGravity(Drive.OldInstant):0.###}");
            AssertReachedObstacle(r);
            Assert.That(r.Rise, Is.GreaterThan(LowCorner * 0.5f), "둥근 발바닥이 모서리를 타고 끝까지 오르지 않음: " + r);
        }

        [Test]
        [Explicit("원인 가설 검증용. player_feel_report.md 7-5 참고")]
        public void Cause_NewMotor_BumpsOnceButDoesNotClimb() {
            var kick = KickPerStep(_settings.Tuning.MaxSpeed, LowCorner);
            var bump = kick * kick / (2f * _settings.Tuning.Launch.Gravity);

            var r = WalkInto(LowCorner, Drive.NewMotor, false);
            TestContext.WriteLine($"가드 없음, NewMotor: {r} / 예측 첫 튐 {bump:0.####}");
            AssertReachedObstacle(r);
            Assert.That(r.Rise, Is.GreaterThan(bump * 0.4f), "첫 접촉 튐이 재현되지 않음: " + r);
            Assert.That(r.Rise, Is.LessThan(LowCorner * 0.5f), "가속 방식에서도 끝까지 오름: " + r);
        }

        [TestCase(Drive.OldInstant, LowCorner)]
        [TestCase(Drive.NewMotor, LowCorner)]
        [TestCase(Drive.OldInstant, 1f)]
        [TestCase(Drive.NewMotor, 1f)]
        public void Guard_WalkingIntoObjectSide_KeepsHeight(Drive drive, float obstacleHeight) {
            var r = WalkInto(obstacleHeight, drive, true);
            TestContext.WriteLine($"가드 있음, {drive}, 높이 {obstacleHeight}: {r}");
            AssertReachedObstacle(r);
            Assert.That(r.Rise, Is.LessThan(GuardRiseLimit), r.ToString());
            Assert.That(r.MaxX, Is.LessThan(ObstacleLeft), "장애물을 통과함: " + r);
        }

        private static void AssertReachedObstacle(WalkResult r) =>
            Assert.That(r.MaxX + Radius, Is.GreaterThan(ObstacleLeft - 0.1f), "장애물까지 가지 못함(접촉 없음): " + r);

        private WalkResult WalkInto(float obstacleHeight, Drive drive, bool guard) {
            MakeBlock("Floor", new Vector2(0f, -0.5f), new Vector2(40f, 1f), 6);
            MakeBlock("Obstacle", new Vector2(ObstacleLeft + 0.5f, obstacleHeight * 0.5f), new Vector2(1f, obstacleHeight), 0);
            var body = MakePlayer(new Vector2(-1f, 0f));
            var tuning = _settings.Tuning;
            var world = Mathf.Abs(Physics2D.gravity.y);
            body.gravityScale = drive == Drive.OldInstant ? OldGravityScale : tuning.Launch.Gravity / world;
            Simulate(body, 10);

            var sensor = new GroundSensor(body);
            var startY = body.position.y;
            var maxY = startY;
            var maxX = body.position.x;
            string firstContact = null;
            for (var i = 0; i < WalkSteps; i++) {
                var ground = sensor.Sense(_settings.StandableLayers, _settings.MinGroundNormalY);
                var vy = body.linearVelocityY;
                float vx;
                if (drive == Drive.OldInstant) {
                    vx = OldMoveSpeed;
                    body.gravityScale = vy < 0f ? OldGravityScale * OldFallMultiplier : OldGravityScale;
                }
                else {
                    vx = HorizontalMotor.Step(body.linearVelocityX, 1f, ground.Grounded, Dt, tuning);
                    body.gravityScale = GravityRule.Acceleration(ground.Grounded, vy, tuning) / world;
                }

                if (guard && ground.Grounded) {
                    var limited = sensor.LimitSide(vx, Dt, _settings.StepTolerance);
                    if (limited != vx) {
                        vx = limited;
                        vy = Mathf.Min(vy, ground.SupportVelocityY);
                    }
                }

                body.linearVelocity = new Vector2(vx, vy);
                Physics2D.Simulate(Dt);
                maxY = Mathf.Max(maxY, body.position.y);
                maxX = Mathf.Max(maxX, body.position.x);
                firstContact ??= DescribeObstacleContact(body, i);
            }

            return new WalkResult(startY, maxY, maxX, firstContact ?? "없음");
        }

        private static string DescribeObstacleContact(Rigidbody2D body, int step) {
            var contacts = new ContactPoint2D[8];
            var count = body.GetContacts(contacts);
            for (var i = 0; i < count; i++) {
                var c = contacts[i];
                var other = c.collider != null && c.collider.attachedRigidbody != body ? c.collider : c.otherCollider;
                if (other == null || other.name != "Obstacle")
                    continue;

                return $"스텝 {step}: 법선 ({c.normal.x:0.###}, {c.normal.y:0.###}), 점 y {c.point.y - body.position.y:0.###}, " +
                       $"속도 ({body.linearVelocity.x:0.##}, {body.linearVelocity.y:0.##})";
            }

            return null;
        }

        private Vector2 SpawnPrefabTop(string path) {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
                Assert.Ignore($"{path} 없음(아직 생성 안 됨)");

            var instance = (GameObject)Object.Instantiate(prefab, new Vector3(0f, 0f, 0f), Quaternion.identity);
            _made.Add(instance);
            foreach (var rb in instance.GetComponentsInChildren<Rigidbody2D>())
                rb.bodyType = RigidbodyType2D.Kinematic;

            Physics2D.SyncTransforms();
            var solid = instance.GetComponentsInChildren<Collider2D>()
                .Where(c => c.enabled && !c.isTrigger)
                .OrderByDescending(c => c.bounds.size.x * c.bounds.size.y)
                .FirstOrDefault();
            if (solid == null)
                Assert.Ignore($"{path}에 밟을 콜라이더 없음");

            var layerName = LayerMask.LayerToName(solid.gameObject.layer);
            TestContext.WriteLine($"{path}: {solid.name} 레이어 {layerName}({solid.gameObject.layer}) bounds {solid.bounds}");
            return new Vector2(solid.bounds.center.x, solid.bounds.max.y + 0.01f);
        }

        private GameObject MakeBlock(string name, Vector2 center, Vector2 size, int layer) {
            var go = new GameObject(name) { layer = layer };
            go.transform.position = center;
            go.AddComponent<BoxCollider2D>().size = size;
            _made.Add(go);
            return go;
        }

        private Rigidbody2D MakePlayer(Vector2 feet) {
            var go = new GameObject("PlayerProbe") { layer = LayerMask.NameToLayer("Player") };
            go.transform.position = feet;
            var body = go.AddComponent<Rigidbody2D>();
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _material ??= new PhysicsMaterial2D("ZeroFriction") { friction = 0f, bounciness = 0f };
            body.sharedMaterial = _material;
            var capsule = go.AddComponent<CapsuleCollider2D>();
            capsule.size = CapsuleSize;
            capsule.offset = new Vector2(0f, CapsuleSize.y * 0.5f);
            _made.Add(go);
            Physics2D.SyncTransforms();
            return body;
        }

        private static void Simulate(Rigidbody2D body, int steps) {
            for (var i = 0; i < steps; i++)
                Physics2D.Simulate(Dt);
        }
    }
}
