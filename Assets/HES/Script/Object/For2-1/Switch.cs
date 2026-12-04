using System;
using LDY.Audio;
using LDY.Audio.Core;
using UnityEngine;

namespace HES.Script.Object.For2_1 {
    public class Switch : MonoBehaviour {
        [Tooltip("엘리베이터가 움직일 범위를 지정합니다 -면 아래로, +면 위로갑니다.")]
        [SerializeField] private int ChangeElevatorRange;
        [SerializeField] private Elevator elevator;
        
        public event Action<int> OnPressed;

        private float _t;
        
        private void OnTriggerEnter2D(Collider2D other) {
            if (!other.CompareTag("Player") && _t + elevator.Duration > Time.time) return;
            _t = Time.time;
            SfxPlayer.Play(SfxKey.LeverSwitch);
            OnPressed?.Invoke(ChangeElevatorRange);
            elevator.MoveElevator();
        }
    }
}