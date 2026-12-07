using System;
using UnityEngine;

namespace LDY.Flow {
    // 카탈로그 마지막 스테이지 클리어 후 진입점. 엔딩 구현 시 이걸 구현해 SceneFlow.Ending에 연결
    // 기록 저장이 끝난 뒤 호출됨
    public interface IEndingEntry {
        // false면 SceneFlow가 선택 화면 복귀로 폴백
        bool Enter(string clearedStageId, float delaySeconds);
    }

    // 엔딩 본문이 없을 때 기본값: 선택 화면 복귀
    public sealed class ReturnToSelectEnding : IEndingEntry {
        private readonly SceneFlow _flow;

        public ReturnToSelectEnding(SceneFlow flow) => _flow = flow;

        public bool Enter(string clearedStageId, float delaySeconds) => _flow != null && _flow.ReturnToSelect(delaySeconds);
    }

    // 엔딩 어셈블리 자가 등록 창구. LDY.Flow는 엔딩 구현을 모름(참조 방향은 엔딩 → Flow 단방향)
    // 등록이 없거나(엔딩 폴더 삭제) 실패하면 기본 구현(선택 화면 복귀)
    public static class EndingEntries {
        public static Func<SceneFlow, IEndingEntry> Factory { get; set; }

        public static IEndingEntry Create(SceneFlow flow) {
            if (Factory == null) return new ReturnToSelectEnding(flow);
            try {
                return Factory(flow) ?? new ReturnToSelectEnding(flow);
            }
            catch (Exception e) {
                Debug.LogException(e);
                return new ReturnToSelectEnding(flow);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Factory = null;
    }
}
