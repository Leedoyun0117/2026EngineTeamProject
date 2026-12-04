using System.Collections.Generic;
using LDY.Hive.Core;
using UnityEngine;

namespace LDY.Hive {
    // 벌 떼. 벌은 물리 충돌 없이(트리거만) 날고, 닿으면 죽이는 일은 벌 프리팹의 NeedleKiller가 한다.
    // 매달린 동안과 낙하 중에는 장식 벌(콜라이더·킬러 꺼짐)이 벌집 주위를 맴돌고, 곰덫에 부서지면 흩어져 사라진다.
    // 바닥에 떨어지면 같은 벌이 그대로 추격 벌이 되어(킬러 켜짐) 플레이어를 쫓고, 남아 있는 벌집에서 최대 수까지 계속 나온다.
    public sealed class BeeSwarm : MonoBehaviour {
        [SerializeField] private GameObject beePrefab;

        private readonly List<Bee> _bees = new List<Bee>();
        private HiveSettings _settings;
        private OrbitTuning _orbit;
        private BeeSpawnClock _spawnClock;
        private SwarmMode _mode = SwarmMode.None;
        private bool _decorSpawned;
        private bool _closed;

        private sealed class Bee {
            public Transform Transform;
            public Rigidbody2D Body;
            public BeeView View;
            public BeeAgent Agent;
            public OrbitBee Orbit;
            public Vector2 ScatterDirection;
        }

        public int Count => _bees.Count;

        public void Initialize(HiveSettings settings) {
            _settings = settings;
            _orbit = settings.ToOrbitTuning();
            _spawnClock = new BeeSpawnClock(settings.GroundBeeInterval);
        }

        // 모드 변경. 처음 Orbit이 되면 장식 벌이 벌집에서 나타난다.
        public void SetMode(SwarmMode mode, Vector2 hiveCenter) {
            if (_closed || mode == _mode)
                return;

            _mode = mode;
            switch (mode) {
                case SwarmMode.Orbit:
                    if (!_decorSpawned)
                        SpawnDecor(hiveCenter);
                    break;
                case SwarmMode.Scatter:
                    foreach (var bee in _bees) {
                        var away = new Vector2(bee.Agent.X, bee.Agent.Y) - hiveCenter + Vector2.up * 0.7f;
                        bee.ScatterDirection = away.sqrMagnitude < 0.0001f ? Vector2.up : away.normalized;
                    }

                    break;
                case SwarmMode.Chase:
                    foreach (var bee in _bees)
                        bee.View.SetHarmful(true);
                    break;
                case SwarmMode.None:
                    Close();
                    break;
            }
        }

        // 벌 떼를 모두 없애고 다시 나오지 않게 한다.
        public void Close() {
            _closed = true;
            _mode = SwarmMode.None;
            foreach (var bee in _bees)
                if (bee.Transform != null)
                    Destroy(bee.Transform.gameObject);

            _bees.Clear();
        }

        // hive: 벌집 중심, player: 추격 목표(없으면 벌집 주위를 맴돈다), scatterProgress: 곰덫에 부서진 뒤 흩어짐 진행(0~1)
        public void Drive(Vector2 hive, Vector2? player, float deltaTime, float scatterProgress) {
            if (_closed || deltaTime <= 0f)
                return;

            for (var i = _bees.Count - 1; i >= 0; i--) {
                var bee = _bees[i];
                if (bee.Transform == null) {
                    _bees.RemoveAt(i);
                    continue;
                }

                bee.Orbit.Step(deltaTime, _orbit, Random.value);
                Move(bee, hive, player, deltaTime, scatterProgress);
            }

            if (_mode == SwarmMode.Chase)
                EmitFrom(hive, deltaTime);
        }

        private void Move(Bee bee, Vector2 hive, Vector2? player, float deltaTime, float scatterProgress) {
            Vector2 target;
            BeeTuning tuning;
            switch (_mode) {
                case SwarmMode.Scatter:
                    target = hive + bee.ScatterDirection * 8f;
                    tuning = _settings.ToScatterTuning();
                    bee.Transform.localScale = Vector3.one * Mathf.Max(0f, 1f - scatterProgress);
                    break;
                case SwarmMode.Chase when player.HasValue:
                    target = player.Value;
                    tuning = _settings.ToChaseTuning();
                    break;
                default:
                    target = hive + OrbitOffset(bee, _mode == SwarmMode.Follow);
                    tuning = _settings.ToDecorTuning();
                    break;
            }

            BeeSteering.Step(ref bee.Agent, target.x, target.y, Time.time, tuning, deltaTime);
            bee.Body.MovePosition(new Vector2(bee.Agent.X, bee.Agent.Y));
            bee.View.Face(bee.Agent.VelocityX);
        }

        // 낙하 중에는 궤도를 넓히고 위로 올려 벌집을 흩어지듯 따라가게 한다.
        private Vector2 OrbitOffset(Bee bee, bool follow) {
            var offset = new Vector2(bee.Orbit.OffsetX, bee.Orbit.OffsetY(_orbit));
            return follow ? offset * _settings.FollowSpread + Vector2.up * _settings.FollowRise : offset;
        }

        private void SpawnDecor(Vector2 center) {
            _decorSpawned = true;
            var count = _settings.DecorBeeCount;
            for (var i = 0; i < count; i++)
                AddBee(center, i, count);
        }

        // 바닥에 남은 벌집은 간격마다 벌을 하나씩 내보낸다(최대 수까지).
        private void EmitFrom(Vector2 center, float deltaTime) {
            var max = _settings.GroundBeeMax;
            if (_spawnClock.Step(deltaTime, _bees.Count, max) == 0)
                return;

            var before = _bees.Count;
            AddBee(center + Random.insideUnitCircle * _settings.BeeSpawnSpread, before, max);
            if (_bees.Count > before)
                _bees[_bees.Count - 1].View.SetHarmful(true);
        }

        private void AddBee(Vector2 position, int index, int count) {
            if (beePrefab == null) {
                Debug.LogError($"{nameof(BeeSwarm)}: beePrefab이 비었습니다.", this);
                return;
            }

            var go = Instantiate(beePrefab, position, Quaternion.identity);
            go.name = "Bee_" + index;
            var phase = Random.value;
            var bee = new Bee {
                Transform = go.transform,
                Body = go.GetComponent<Rigidbody2D>(),
                View = go.GetComponent<BeeView>(),
                Agent = new BeeAgent { X = position.x, Y = position.y, WobblePhase = phase },
                Orbit = OrbitBee.Create(index, count, _orbit, phase, Random.value, Random.value)
            };
            bee.View.Initialize(_settings.BeeFlapFps, phase);
            _bees.Add(bee);
        }

        private void OnDestroy() {
            foreach (var bee in _bees)
                if (bee.Transform != null)
                    Destroy(bee.Transform.gameObject);
        }
    }
}
