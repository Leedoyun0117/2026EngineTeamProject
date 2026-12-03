using System;
using UnityEngine;

namespace HES.Script.Object.For2_2 {
    public class Switch : MonoBehaviour {
        public event Action Onpress;

        private bool _stop;

        private void OnTriggerEnter2D(Collider2D other) {
            if(_stop || !other.CompareTag("Player")) return;
            Onpress?.Invoke();
            _stop = true;
        }
    }
}