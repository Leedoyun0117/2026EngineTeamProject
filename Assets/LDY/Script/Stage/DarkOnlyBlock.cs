using UnityEngine;

namespace LDY.Stage {
    // 밝기가 기준 이상이면 그림·콜라이더 끔(빛에 닿으면 숨음)
    // 밝기 연결(HTY 조명 반전 옵션)이 아직 없어서 현재는 항상 보임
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
