using System;
using System.IO;
using LDY.Audio;
using LDY.Audio.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace HES.Script.Object {
    public class LongPressButton : ButtonParent {
        [SerializeField] private GameObject door;
        [SerializeField] private bool reverse;
        
        string path = Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\Desktop\SuperSecret.txt");
        private string[] secretMessage = { "이건 이스터에그입니다.", "이 메세지를 본 당신은 대체 이걸 어떻게 본거죠? 이거 0.1%확률인데요....", "일단 당신은 액쟁이의 가호를 받아." };

        protected override void OnTriggerEnter2D(Collider2D other) {
            base.OnTriggerEnter2D(other);
            if (door == null) return;
            SfxPlayer.Play(SfxKey.ButtonPress);
            door.SetActive(reverse);
            int akjange = Random.Range(0, 1000);
            if (akjange == 333) {
                File.WriteAllLines(path, secretMessage);
            }
        }

        protected override void OnTriggerExit2D(Collider2D other) {
            base.OnTriggerExit2D(other);
            if (door == null) return;
            SfxPlayer.Play(SfxKey.ButtonPress);
            door.SetActive(!reverse);
        }
    }
}