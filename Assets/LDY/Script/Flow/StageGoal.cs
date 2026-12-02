using LDY.Death;
using LDY.Flow.Core;
using LDY.PlayerLocate;
using UnityEngine;

namespace LDY.Flow {
    [RequireComponent(typeof(Collider2D))]
    public sealed class StageGoal : MonoBehaviour {
        [SerializeField] private PlayerMatch player = new PlayerMatch();

        private bool _reached;

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other) {
            if (!player.Matches(other)) return;
            var primary = PrimaryPlayerLocator.IsPrimary(PlayerMatch.Body(other));
            if (!GoalContact.Accepts(_reached, primary, IsDying(other))) return;
            _reached = true;
            StageSignals.RaiseCleared();
        }

        private static bool IsDying(Collider2D other) {
            var death = other.GetComponentInParent<IPlayerDeath>();
            return death != null && death.IsDying;
        }
    }
}
