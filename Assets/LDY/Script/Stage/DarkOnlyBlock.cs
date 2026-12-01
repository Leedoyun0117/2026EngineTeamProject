using UnityEngine;

namespace LDY.Stage {
    // 어두울 때만 보이는 블록. 밝기가 기준 이상이면 그림과 콜라이더를 끈다(빛에 닿으면 숨음).
    // 밝기를 넘겨 주는 연결(HTY 조명 반전 옵션)은 아직 없어 지금은 늘 보인다.
    [DisallowMultipleComponent]
    public sealed class DarkOnlyBlock : MonoBehaviour, ILightExposureReceiver {
        [SerializeField, Range(0f, 1f)] private float hideAtBrightness = 0.5f;

        public bool IsHidden { get; private set; }

        public void OnLightExposure(float brightness01) => SetHidden(brightness01 >= hideAtBrightness);

        private void SetHidden(bool hidden) {
            if (IsHidden == hidden) return;
            IsHidden = hidden;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = !hidden;
            foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = !hidden;
        }
    }
}
