using UnityEngine;

namespace HES.Script.Object {
    public class LongPressButton : ButtonParent {
        [SerializeField] private GameObject door;
        [SerializeField] private bool reverse;
        
        protected override void OnTriggerEnter2D(Collider2D other) {
            base.OnTriggerEnter2D(other);
            if (door == null) return;
            door.SetActive(reverse);
        }

        protected override void OnTriggerExit2D(Collider2D other) {
            base.OnTriggerExit2D(other);
            if (door == null) return;
            door.SetActive(!reverse);
        }
    }
}