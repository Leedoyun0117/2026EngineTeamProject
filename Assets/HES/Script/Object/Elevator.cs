using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace HES.Script.Object {
    public class Elevator : MonoBehaviour {
        [field: SerializeField] public float Duration { get; private set; }
        [SerializeField] private float moveY;
        [SerializeField] private bool flip;
        [SerializeField] private List<OtherSwitch_HTY> switches;
        public float LastWork { get; private set; }
        
        private bool _isWorked;

        private void Awake() {
            foreach (var item in switches) {
                item.OnPressed += MoveValueChange;
            }
        }

        private void MoveValueChange(int obj) {
            moveY = obj;
        }

        public void MoveElevator() {
            if (!_isWorked) {
                LastWork = Time.time;
                transform.DOMoveY(flip ? transform.position.y + moveY * -1 : transform.position.y + moveY, Duration)
                    .SetEase(Ease.InOutSine);
                _isWorked = true;
            }
            else {
                LastWork = Time.time;
                transform.DOMoveY(flip ? transform.position.y + moveY : transform.position.y + moveY * -1, Duration)
                    .SetEase(Ease.InOutSine);
                _isWorked = false;
            }
        }
    }
}