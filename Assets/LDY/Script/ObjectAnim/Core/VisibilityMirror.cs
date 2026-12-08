namespace LDY.ObjectAnim {
    public enum VisibilityAction { None, PlayDisappear, PlayAppear }

    // SetActive on/off 시점의 효과 결정
    public sealed class VisibilityMirror {
        private readonly bool _attachedActive;
        private bool _enabledOnce;

        // 부착 시점에 이미 켜져 있었는지(처음부터 보이던 것)
        public VisibilityMirror(bool attachedActive) {
            _attachedActive = attachedActive;
        }

        // 처음부터 켜져 있던 오브젝트의 첫 활성화는 효과 없음. 꺼진 채 시작해 처음 켜지는 건 등장 순간
        public VisibilityAction OnEnabled() {
            var first = !_enabledOnce;
            _enabledOnce = true;
            return first && _attachedActive ? VisibilityAction.None : VisibilityAction.PlayAppear;
        }

        // 씬 언로드·종료 중이거나 한 프레임도 안 보였으면 효과 없음
        public VisibilityAction OnDisabled(bool sceneLoaded, bool quitting, bool shownAtLeastOneFrame) {
            if (quitting || !sceneLoaded || !shownAtLeastOneFrame) return VisibilityAction.None;
            return VisibilityAction.PlayDisappear;
        }
    }
}
