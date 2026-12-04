using LDY.Audio;
using LDY.Audio.Core;
using UnityEngine;

namespace HES.Script.Object {
    public class SwitchElevator : MonoBehaviour {
        [SerializeField] private float pressTime;
        private Elevator _elevator;

        private void Awake() {
            _elevator = GetComponentInParent<Elevator>();
        }

        private void OnTriggerEnter2D(Collider2D other) {
            if (!other.CompareTag("Player") || _elevator.LastWork + _elevator.Duration > Time.time) return;
            SfxPlayer.Play(SfxKey.LeverSwitch);
            _elevator.MoveElevator();
        }
    }
}