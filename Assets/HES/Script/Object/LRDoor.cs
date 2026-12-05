using LDY.Audio;
using LDY.Audio.Core;
using UnityEngine;

namespace HES.Script.Object {
    public class LRDoor : MonoBehaviour {
        private bool _LPress;
        private bool _RPress;

        private void Update() {
            if (_LPress && _RPress) {
                SfxPlayer.Play(SfxKey.ConditionDone);
                gameObject.SetActive(false);
            }
        }

        public void Press(int choose) {
            switch (choose) {
                case 0:
                    _LPress = true;
                    break;
                case 1:
                    _RPress = true;
                    break;
            }
        }

        public void UnPress(int choose) {
            switch (choose) {
                case 0:
                    _LPress = false;
                    break;
                case 1:
                    _RPress = false;
                    break;
            }
        }
    }
}