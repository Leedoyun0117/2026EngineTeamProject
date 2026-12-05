using UnityEngine;

namespace HES.Script.Object {
    public class Semaphore : MonoBehaviour {
        protected void OnTriggerEnter2D(Collider2D other) {
            if (!other.CompareTag("Player")) return;
            Receiver.Instance.response = !Receiver.Instance.response;
            Receiver.Instance.Response();
        }
    }
}