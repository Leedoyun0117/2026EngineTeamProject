using System;
using LDY.Audio;
using LDY.Audio.Core;
using UnityEngine;

namespace HES.Script.Object {
    public class LongSemaphore : MonoBehaviour {
        protected void OnTriggerEnter2D(Collider2D collision) {
            if (collision.CompareTag("Player") || collision.CompareTag("Box")) {
                SfxPlayer.Play(SfxKey.ButtonPress);
                Receiver.Instance.response = true;
                Receiver.Instance.Response();
            }
        }

        private void OnTriggerExit2D(Collider2D other) {
            if (other.CompareTag("Player") || other.CompareTag("Box")) {
                SfxPlayer.Play(SfxKey.ButtonPress);
                Receiver.Instance.response = false;
                Receiver.Instance.Response();
            }
        }
    }
}