using System.Collections.Generic;
using LDY.Audio;
using LDY.Audio.Core;
using UnityEngine;

namespace HES.Script.Object {
    public class ButtonBox : MonoBehaviour {
        [SerializeField] private List<GameObject> receiver;

        private void OnTriggerEnter2D(Collider2D other) {
            if (other.CompareTag("PushBlock"))
                foreach (var item in receiver) {
                    SfxPlayer.Play(SfxKey.ButtonPress);
                    item.SetActive(false);
                }
        }

        private void OnTriggerExit2D(Collider2D other) {
            if (other.CompareTag("PushBlock"))
                foreach (var item in receiver) {
                    SfxPlayer.Play(SfxKey.ButtonPress);
                    item.SetActive(true);
                }
        }
    }
}