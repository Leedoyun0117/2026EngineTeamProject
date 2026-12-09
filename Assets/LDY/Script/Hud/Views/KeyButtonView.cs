using UnityEngine;

namespace LDY.Hud {
    // 활성/비활성 모양 둘 다 프리팹에 있고 on/off만
    public sealed class KeyButtonView : MonoBehaviour {
        [SerializeField] private GameObject enabledFace;
        [SerializeField] private GameObject disabledFace;

        public void SetInteractable(bool interactable) {
            if (enabledFace != null)
                enabledFace.SetActive(interactable);
            if (disabledFace != null)
                disabledFace.SetActive(!interactable);
        }
    }
}
