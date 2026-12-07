namespace LDY.Hud.Core {
    // 대상이 "지금은 안내 보일 때 아님"을 알릴 때 구현(예: 점등 전 스위치). 미구현이면 항상 표시
    public interface IInteractGate {
        bool PromptAvailable { get; }
    }
}
