using LDY.Audio;
using LDY.Audio.Core;
using LDY.PlayerLocate;
using LDY.Spider;
using LDY.TrapSpawn.Core;
using UnityEngine;

namespace LDY.TrapSpawn {
    // 플레이어가 올라설 때마다 지정 위치에 곰덫을 하나 만드는 버튼. 개수 제한은 없다.
    // 연타 방지 간격(minInterval)과 같은 자리 중복 방지(생성 지점 반경 안에 '작동 전' 곰덫이 있으면 안 만듦)를 둔다.
    // 팀원 NormalButton은 건드리지 않고 같은 규칙으로 따로 만든 것이다. 그림(눌림 표시)은 ObjectAnimRules의 규칙이 월드 2 버튼과 같게 붙인다.
    public sealed class TrapSpawnButton : MonoBehaviour {
        private const string PlayerTag = PrimaryPlayerLocator.Tag;

        [SerializeField] private GameObject trapPrefab;
        [Tooltip("곰덫을 만들 월드 위치(곰덫 중심). spawnPoint가 있으면 그쪽이 우선")]
        [SerializeField] private Vector2 spawnPosition = new Vector2(57.5f, 2.5625f);
        [SerializeField] private Transform spawnPoint;
        [Tooltip("연타 방지: 곰덫을 만든 뒤 이 시간(초) 안의 누름은 무시")]
        [SerializeField] [Min(0f)] private float minInterval = 0.6f;
        [Tooltip("같은 자리 중복 검사 반지름. 생성 지점에서 이 거리 안에 '작동 전' 곰덫이 있을 때만 만들지 않는다(작동했거나 끌려간 곰덫은 무시)")]
        [SerializeField] [Min(0f)] private float duplicateRadius = SpotRule.DefaultRadius;

        private readonly PresserSet _pressers = new PresserSet();
        private TrapSpawnGate _gate;

        public bool IsPressed => _pressers.IsPressed;
        public Vector2 SpawnPosition => spawnPoint != null ? (Vector2)spawnPoint.position : spawnPosition;

        private void Awake() {
            _gate = new TrapSpawnGate(minInterval);
            if (trapPrefab == null)
                Debug.LogError($"{nameof(TrapSpawnButton)}: trapPrefab(MouseTrap 프리팹)이 비었습니다.", this);

            var source = spawnPoint != null ? "TrapSpawnPoint '" + spawnPoint.name + "'" : "spawnPosition";
            TrapDbg.Log($"버튼 준비: '{name}' 위치 {(Vector2)transform.position}, 곰덫 프리팹={(trapPrefab != null ? trapPrefab.name : "(없음)")}, " +
                        $"생성 지점={source} {SpawnPosition}, 간격 {minInterval}초, 중복 반경 {duplicateRadius}");
        }

        private void OnTriggerEnter2D(Collider2D other) {
            if (!other.CompareTag(PlayerTag)) {
                TrapDbg.Log($"버튼에 닿았지만 플레이어가 아님(무시): '{other.name}' 태그 {other.tag} 레이어 {LayerMask.LayerToName(other.gameObject.layer)}");
                return;
            }

            if (!_pressers.Enter(other.GetInstanceID())) {
                TrapDbg.Log($"누름 무시: 이미 눌려 있음('{other.name}')");
                return;
            }

            TrapDbg.Log($"누름 감지: '{other.name}' 태그 {other.tag} 레이어 {LayerMask.LayerToName(other.gameObject.layer)}");
            SfxPlayer.Play(SfxKey.ButtonPress);
            TrySpawn();
        }

        private void OnTriggerExit2D(Collider2D other) {
            if (other.CompareTag(PlayerTag) && _pressers.Exit(other.GetInstanceID()))
                SfxPlayer.Play(SfxKey.ButtonPress);
        }

        private void OnDisable() => _pressers.Clear();

        private void TrySpawn() {
            if (trapPrefab == null) {
                TrapDbg.Log("거절: 곰덫 프리팹 참조 없음");
                return;
            }

            var position = SpawnPosition;
            var blocker = FindBlocker(position);
            var verdict = _gate.Evaluate(Time.time, blocker != null);
            if (verdict == SpawnVerdict.TooSoon) {
                TrapDbg.Log($"거절: 간격 안(최소 {minInterval}초)");
                return;
            }

            if (verdict == SpawnVerdict.SpotTaken) {
                TrapDbg.Log($"거절: 생성 지점 {position} 반경 {duplicateRadius} 안에 작동 전 곰덫 '{blocker.name}' {(Vector2)blocker.transform.position}이 있음");
                return;
            }

            var trap = Instantiate(trapPrefab, position, Quaternion.identity);
            TrapDbg.Log($"생성: '{trap.name}' 위치 {position}");
        }

        // 생성 지점 반경 안의 '작동 전' 곰덫. 작동한 곰덫이나 끌려가 반경 밖에 있는 곰덫은 무시한다.
        private MouseTrap FindBlocker(Vector2 position) {
            foreach (var trap in FindObjectsByType<MouseTrap>(FindObjectsSortMode.None)) {
                var distance = Vector2.Distance(trap.transform.position, position);
                if (SpotRule.Blocks(distance, trap.IsArmed, duplicateRadius))
                    return trap;
            }

            return null;
        }

        private void OnDrawGizmosSelected() {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(SpawnPosition, duplicateRadius);
        }
    }
}
