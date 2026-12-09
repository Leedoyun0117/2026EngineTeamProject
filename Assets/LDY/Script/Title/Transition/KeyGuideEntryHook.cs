using LDY.KeyGuide;
using UnityEngine;

namespace LDY.Script {
    // 첫 실행 키 가이드는 타이틀 시작 전환(줌 → 로딩 → 새 씬 CRT 켜짐)이 끝난 뒤 표시
    // TransitionCarrier가 이 어셈블리에 있어서 LDY.KeyGuide가 직접 못 봄 → 판정만 넘겨줌
    internal static class KeyGuideEntryHook {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install() => KeyGuideOverlay.EntryBusy = () => TransitionCarrier.Instance != null;
    }
}
