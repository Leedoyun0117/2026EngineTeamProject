using UnityEngine;

namespace LDY.Stage {
    // 회전하는 부모 아래에서도 월드 회전 고정. 천장 고정 장식용
    public sealed class KeepWorldRotation : MonoBehaviour {
        [SerializeField] private Vector3 eulerAngles;

        private void OnEnable() {
            Apply();
        }

        private void LateUpdate() {
            Apply();
        }

        private void Apply() {
            transform.rotation = Quaternion.Euler(eulerAngles);
        }
    }
}
