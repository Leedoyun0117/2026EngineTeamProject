namespace LDY.Hud.Core {
    // 상호작용 대상이 "지금은 안내를 보일 때가 아니다"를 알릴 때 구현한다(예: 점등 전의 스위치). 구현이 없으면 항상 보인다.
    public interface IInteractGate {
        bool PromptAvailable { get; }
    }
}
