using UnityEngine;

namespace HES.Script.Object {
    public class Semaphore : MonoBehaviour {
        protected void OnTriggerEnter2D(Collider2D other) {
            Receiver.Instance.response = !Receiver.Instance.response;
        }
    }
}