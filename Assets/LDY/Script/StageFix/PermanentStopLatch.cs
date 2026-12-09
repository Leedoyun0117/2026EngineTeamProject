using UnityEngine;

namespace LDY.StageFix {
    // 한 번 일시정지로 고정하면 영구 고정되는 신호 벽(StopBlack_HTY). 1-4 위쪽 벽(AAA)용
    // 스킬(StopObjSkill_HTY)은 평소대로 풀려 재사용 가능, 벽만 계속 "멈춤"(버튼 신호 무시)
    // 팀원 코드 수정 없음:
    //  - 버튼(NormalBtnofCanon_HTY)은 StopBlack_HTY._isStop이 true면 스킵 → 래치 뒤 매 LateUpdate에 true로 복구
    //    (Release가 false로 만든 같은 프레임 안에 되돌려서 다음 물리 단계 버튼 판정 전에 반영)
    //  - StopBlack_HTY.Release는 신호가 와 있으면 바로 끔 → ButtonSignalProbe가 이 벽 신호를 꺼짐으로 반환(BlocksSignal)
    // 런타임 필드뿐이라 사망 후 씬 재로드 시 초기화
    [DisallowMultipleComponent]
    public sealed class PermanentStopLatch : MonoBehaviour {
        private StopBlack_HTY _wall;
        private bool _latched;

        public bool Latched => _latched;

        private void Awake() => _wall = GetComponent<StopBlack_HTY>();

        private void LateUpdate() {
            if (_wall == null)
                return;

            if (!_latched && _wall.IsHeld) {
                _latched = true;
                FixDbg.Log("permanent-stop latched obj=" + name);
            }

            if (_latched)
                _wall._isStop = true;
        }

        // 멈춤 표시 해제 여부 판단용
        public static bool IsLatched(GameObject target) =>
            target != null && target.TryGetComponent(out PermanentStopLatch latch) && latch.enabled && latch._latched;

        // 이미 래치됐거나 지금 고정 중이라 곧 래치될 벽
        // 고정·해제가 같은 프레임에 일어나 LateUpdate 전에 Release가 불려도 안 꺼지게 IsHeld도 확인
        internal static bool BlocksSignal(GameObject door) {
            if (door == null || !door.TryGetComponent(out PermanentStopLatch latch) || !latch.enabled)
                return false;
            if (latch._wall == null)
                latch._wall = door.GetComponent<StopBlack_HTY>();
            return latch._latched || (latch._wall != null && latch._wall.IsHeld);
        }
    }
}
