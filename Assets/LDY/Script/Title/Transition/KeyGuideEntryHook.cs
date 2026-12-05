using LDY.KeyGuide;
using UnityEngine;

namespace LDY.Script {
    // 첫 실행 키 가이드가 타이틀 시작 전환(줌 → 로딩 → 새 씬 CRT 켜짐)이 다 끝난 뒤에 뜨게 한다.
    // TransitionCarrier는 이 어셈블리에 있어 키 가이드(LDY.KeyGuide)가 직접 볼 수 없으므로 여기서 판정만 넘긴다.
    internal static class KeyGuideEntryHook {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install() => KeyGuideOverlay.EntryBusy = () => TransitionCarrier.Instance != null;
    }
}
