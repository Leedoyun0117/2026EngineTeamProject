using LDY.Audio;
using LDY.Audio.Core;
using LDY.PlayerLocate;
using LDY.Spider;
using LDY.TrapSpawn.Core;
using UnityEngine;

namespace LDY.TrapSpawn {
    // 플레이어가 올라설 때마다 지정 위치에 곰덫을 하나 만드는 버튼. 개수 제한은 없다.
    // 연타 방지 간격(minInterval)과 같은 자리 중복 방지(그 자리에 곰덫이 이미 있으면 안 만듦)를 둔다.
    // 팀원 NormalButton은 건드리지 않고 같은 규칙으로 따로 만든 것이다. 그림(눌림 표시)은 ObjectAnimRules의 규칙이 월드 2 버튼과 같게 붙인다.
    public sealed class TrapSpawnButton : MonoBehaviour {
        private const string PlayerTag = PrimaryPlayerLocator.Tag;

        [SerializeField] private GameObject trapPrefab;
        [Tooltip("곰덫을 만들 월드 위치(곰덫 중심). spawnPoint가 있으면 그쪽이 우선")]
        [SerializeField] private Vector2 spawnPosition = new Vector2(47.5f, 2.5625f);
        [SerializeField] private Transform spawnPoint;
        [Tooltip("연타 방지: 곰덫을 만든 뒤 이 시간(초) 안의 누름은 무시")]
        [SerializeField] [Min(0f)] private float minInterval = 0.6f;
        [Tooltip("같은 자리 중복 검사 상자 크기. 이 안에 곰덫이 있으면 만들지 않는다")]
        [SerializeField] private Vector2 duplicateCheckSize = new Vector2(0.8f, 0.5f);

        private readonly PresserSet _pressers = new PresserSet();
        private TrapSpawnGate _gate;

        public bool IsPressed => _pressers.IsPressed;
        public Vector2 SpawnPosition => spawnPoint != null ? (Vector2)spawnPoint.position : spawnPosition;

        private void Awake() {
            _gate = new TrapSpawnGate(minInterval);
            if (trapPrefab == null)
                Debug.LogError($"{nameof(TrapSpawnButton)}: trapPrefab(MouseTrap 프리팹)이 비었습니다.", this);
        }

        private void OnTriggerEnter2D(Collider2D other) {
            if (!other.CompareTag(PlayerTag) || !_pressers.Enter(other.GetInstanceID()))
                return;

            SfxPlayer.Play(SfxKey.ButtonPress);
            TrySpawn();
        }

        private void OnTriggerExit2D(Collider2D other) {
            if (other.CompareTag(PlayerTag) && _pressers.Exit(other.GetInstanceID()))
                SfxPlayer.Play(SfxKey.ButtonPress);
        }

        private void OnDisable() => _pressers.Clear();

        private void TrySpawn() {
            if (trapPrefab == null)
                return;

            var position = SpawnPosition;
            if (_gate.Evaluate(Time.time, IsSpotTaken(position)) != SpawnVerdict.Spawn)
                return;

            Instantiate(trapPrefab, position, Quaternion.identity);
        }

        private bool IsSpotTaken(Vector2 position) {
            var hits = Physics2D.OverlapBoxAll(position, duplicateCheckSize, 0f);
            foreach (var hit in hits)
                if (hit.GetComponentInParent<MouseTrap>() != null)
                    return true;

            return false;
        }

        private void OnDrawGizmosSelected() {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(SpawnPosition, duplicateCheckSize);
        }
    }
}
