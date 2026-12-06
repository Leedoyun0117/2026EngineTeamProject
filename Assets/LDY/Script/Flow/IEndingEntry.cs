using System;
using UnityEngine;

namespace LDY.Flow {
    // 카탈로그 마지막 스테이지를 깬 뒤 들어가는 단 하나의 지점. 엔딩을 만들면 이것을 구현해 SceneFlow.Ending에 끼운다.
    // 기록 저장은 이미 끝난 뒤에 불린다.
    public interface IEndingEntry {
        // 엔딩으로 넘어가기 시작했으면 true. false면 SceneFlow가 선택 화면 복귀로 되돌아간다.
        bool Enter(string clearedStageId, float delaySeconds);
    }

    // 기본 구현: 엔딩 본문이 없으므로 지금까지처럼 스테이지 선택 화면으로 돌아간다.
    public sealed class ReturnToSelectEnding : IEndingEntry {
        private readonly SceneFlow _flow;

        public ReturnToSelectEnding(SceneFlow flow) => _flow = flow;

        public bool Enter(string clearedStageId, float delaySeconds) => _flow != null && _flow.ReturnToSelect(delaySeconds);
    }

    // 엔딩 구현 어셈블리가 스스로 등록하는 창구. LDY.Flow는 엔딩 구현을 모른다(참조 방향은 엔딩 → Flow 하나뿐).
    // 아무도 등록하지 않았거나(엔딩 폴더 삭제) 등록한 쪽이 실패하면 기본 구현(선택 화면 복귀)을 쓴다.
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
