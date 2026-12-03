using System;
using UnityEngine;

namespace HES.Script.Object {
    public class LongSemaphore : MonoBehaviour {
        protected void OnTriggerEnter2D(Collider2D collision) {
            if (collision.CompareTag("Player") || collision.CompareTag("Box")) 
                Receiver.Instance.response = true;
        }

        private void OnTriggerExit2D(Collider2D other) {
            if (other.CompareTag("Player") || other.CompareTag("Box"))
                Receiver.Instance.response = false;
        }
    }
}