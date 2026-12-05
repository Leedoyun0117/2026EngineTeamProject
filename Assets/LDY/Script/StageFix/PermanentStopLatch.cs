using UnityEngine;

namespace LDY.StageFix {
    // 한 번 일시정지로 고정하면 영구히 고정된 채로 남는 신호 벽(StopBlack_HTY). 1-4 위쪽 벽(AAA)용.
    // 스킬(StopObjSkill_HTY)은 평소대로 풀려 다른 대상에 다시 쓸 수 있고, 벽만 계속 "멈춤"(버튼 신호에 사라지지 않음)으로 남는다.
    // 팀원 코드는 고치지 않는다:
    //  - 버튼(NormalBtnofCanon_HTY)은 StopBlack_HTY._isStop이 true면 건너뛴다 → 래치 뒤 매 LateUpdate에 true로 되돌려 둔다
    //    (Release가 false로 만든 같은 프레임 안에 되돌리므로 다음 물리 단계의 버튼 판정 전에 반영된다).
    //  - StopBlack_HTY.Release는 신호가 와 있으면 바로 끈다 → ButtonSignalProbe가 이 벽의 신호를 꺼짐으로 돌려준다(BlocksSignal).
    // 상태는 런타임 필드뿐이라 죽어서 씬을 다시 불러오면 처음 상태로 돌아간다.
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

        // 래치된 대상인가(멈춤 표시를 풀지 않을지 판단).
        public static bool IsLatched(GameObject target) =>
            target != null && target.TryGetComponent(out PermanentStopLatch latch) && latch.enabled && latch._latched;

        // 버튼 신호를 무시해야 하는 벽인가: 이미 래치됐거나, 지금 고정 중이라 곧 래치될 벽.
        // 고정과 해제가 같은 프레임에 일어나 LateUpdate 전에 Release가 불려도 벽이 꺼지지 않게 IsHeld도 본다.
        internal static bool BlocksSignal(GameObject door) {
            if (door == null || !door.TryGetComponent(out PermanentStopLatch latch) || !latch.enabled)
                return false;
            if (latch._wall == null)
                latch._wall = door.GetComponent<StopBlack_HTY>();
            return latch._latched || (latch._wall != null && latch._wall.IsHeld);
        }
    }
}
