using System.Collections.Generic;
using JJB.Script;
using LDY.Audio;
using LDY.Audio.Core;
using UnityEngine;

namespace HES.Script.Object {
    public class Receiver : MonoSingleton<Receiver> {
        [SerializeField] private List<GameObject> receivers;

        public bool response;

        protected override void Awake() {
            foreach (var receiver in receivers) {
                if (receiver.CompareTag("Invisible"))
                    receiver.SetActive(!response);
                if (receiver.CompareTag("Visible"))
                    receiver.SetActive(response);
            }
        }

        public void Response() {
            SfxPlayer.Play(SfxKey.ConditionDone);
            foreach (var receiver in receivers) {
                if (receiver.CompareTag("Invisible"))
                    receiver.SetActive(!response);
                if (receiver.CompareTag("Visible"))
                    receiver.SetActive(response);
            }
        }
    }
}