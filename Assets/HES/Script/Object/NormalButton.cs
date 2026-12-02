using System.Collections.Generic;
using UnityEngine;

namespace HES.Script.Object {
    public class NormalButton : ButtonParent {
        [SerializeField] private List<GameObject> door;
        
        protected override void OnTriggerEnter2D(Collider2D other) {
            base.OnTriggerEnter2D(other);
            OpenDoor();
        }

        private void OpenDoor() {
            foreach (var i in door) {
                i.SetActive(false);
            }
        }
    }
}