using LDY.Audio;
using LDY.Audio.Core;
using LDY.PlayerLocate;
using LDY.TrapSpawn.Core;
using UnityEngine;

namespace LDY.TrapSpawn
{
    public class SpawnBox_HTY : MonoBehaviour
    {
        private const string PlayerTag = PrimaryPlayerLocator.Tag;

        [SerializeField] private GameObject trapPrefab;
        [SerializeField] private GameObject currentTrap;
        [SerializeField] private Vector2 spawnPosition = new Vector2(57.5f, 2.5f);
        [SerializeField] private Transform spawnPoint;
        [SerializeField][Min(0f)] private float minInterval = 0.6f;

        private readonly PresserSet _pressers = new PresserSet();
        private TrapSpawnGate _gate;

        public bool IsPressed => _pressers.IsPressed;
        public Vector2 SpawnPosition => spawnPoint != null ? (Vector2)spawnPoint.position : spawnPosition;

        private void Awake()
        {
            _gate = new TrapSpawnGate(minInterval);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag(PlayerTag)) return;
            if (!_pressers.Enter(other.GetInstanceID())) return;

            SfxPlayer.Play(SfxKey.ButtonPress);
            TrySpawn();
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag(PlayerTag) && _pressers.Exit(other.GetInstanceID()))
                SfxPlayer.Play(SfxKey.ButtonPress);
        }

        private void OnDisable() => _pressers.Clear();

        private void TrySpawn()
        {
            if (trapPrefab == null) return;

            var verdict = _gate.Evaluate(Time.time, false);
            if (verdict == SpawnVerdict.TooSoon) return;

            if (currentTrap != null)
            {
                Destroy(currentTrap);
                currentTrap = null;
            }

            currentTrap = Instantiate(trapPrefab, SpawnPosition, Quaternion.identity);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(SpawnPosition, 0.3f);
        }
    }
}
