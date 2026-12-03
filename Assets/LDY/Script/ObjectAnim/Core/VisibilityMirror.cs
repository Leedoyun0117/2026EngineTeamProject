namespace LDY.ObjectAnim {
    public enum VisibilityAction { None, PlayDisappear, PlayAppear }

    // 오브젝트가 SetActive로 꺼지고 켜지는 때 어떤 효과를 낼지 정한다.
    public sealed class VisibilityMirror {
        private readonly bool _attachedActive;
        private bool _enabledOnce;

        // attachedActive: 이 컴포넌트를 붙일 때 오브젝트가 이미 켜져 있었는가(처음부터 보이던 것).
        public VisibilityMirror(bool attachedActive) {
            _attachedActive = attachedActive;
        }

        // 켜질 때. 처음부터 켜져 있던 오브젝트의 첫 활성화는 효과가 없다. 꺼진 채 시작해 처음 켜지는 것은 나타나는 순간이다.
        public VisibilityAction OnEnabled() {
            var first = !_enabledOnce;
            _enabledOnce = true;
            return first && _attachedActive ? VisibilityAction.None : VisibilityAction.PlayAppear;
        }

        // 꺼질 때. 씬을 내리거나 종료할 때, 한 프레임도 보인 적 없을 때는 효과가 없다.
        public VisibilityAction OnDisabled(bool sceneLoaded, bool quitting, bool shownAtLeastOneFrame) {
            if (quitting || !sceneLoaded || !shownAtLeastOneFrame) return VisibilityAction.None;
            return VisibilityAction.PlayDisappear;
        }
    }
}
