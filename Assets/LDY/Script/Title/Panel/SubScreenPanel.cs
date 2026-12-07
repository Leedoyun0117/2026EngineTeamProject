using UnityEngine;

namespace LDY.Script {
    // 내용은 ContentRoot 아래에 채우거나, 상속해서 OnOpened/OnClosed 재정의
    public class SubScreenPanel : MonoBehaviour, ISubScreen {
        [SerializeField] private Transform contentRoot;

        public Transform ContentRoot => contentRoot != null ? contentRoot : transform;

        // 연결 누락 등으로 내용을 못 만들면 false → SubScreenController가 안 엶
        public virtual bool CanOpen => true;

        public void Open() {
            gameObject.SetActive(true);
            OnOpened();
        }

        public void Close() {
            OnClosed();
            gameObject.SetActive(false);
        }

        protected virtual void OnOpened() { }

        protected virtual void OnClosed() { }
    }
}