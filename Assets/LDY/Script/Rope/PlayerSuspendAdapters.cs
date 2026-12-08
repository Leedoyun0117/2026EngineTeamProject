using UnityEngine;

namespace LDY.Script {
    // 허브가 JJB 쪽 타입을 모르게 하는 어댑터
    public class PlayerControlSuspendSink : ISuspendSink {
        private readonly IPlayerControl _control;

        public PlayerControlSuspendSink(IPlayerControl control) {
            _control = control;
        }

        public void SetSuspended(bool suspended) {
            _control.SetSuspended(suspended);
        }
    }

    // Alt 코드가 쓰는 IPlayerControl 모양. SetSuspended를 소유자별 Request/Release로 변환
    public class SuspendRequestControl : IPlayerControl {
        private readonly SuspendRequestHub _hub;
        private readonly object _owner;

        public SuspendRequestControl(SuspendRequestHub hub, object owner) {
            _hub = hub;
            _owner = owner;
        }

        public void SetSuspended(bool suspended) {
            if (suspended)
                _hub.Request(_owner);
            else
                _hub.Release(_owner);
        }
    }

    // 줄과 Alt가 같은 허브를 공유해서 정지 요청 합산
    [DisallowMultipleComponent]
    public class PlayerSuspendHub : MonoBehaviour {
        private SuspendRequestHub _hub;

        // 첫 접근 시 IPlayerControl(타이틀: TitlePlayerControl, 스테이지: JJBControlGate)에 연결
        // 아직 없으면 예전 RequireComponent처럼 JJBControlGate 부착
        public SuspendRequestHub Hub => _hub ??= new SuspendRequestHub(new PlayerControlSuspendSink(Control()));

        private IPlayerControl Control() =>
            TryGetComponent<IPlayerControl>(out var control) ? control : gameObject.AddComponent<JJBControlGate>();

        public static PlayerSuspendHub GetOrAdd(GameObject player) {
            return player.TryGetComponent<PlayerSuspendHub>(out var hub) ? hub : player.AddComponent<PlayerSuspendHub>();
        }
    }

    // 한 번에 줄 하나만 잡기용 HoldSlot 보관
    [DisallowMultipleComponent]
    public class PlayerRopeSlot : MonoBehaviour {
        public HoldSlot Slot { get; } = new();

        public static PlayerRopeSlot GetOrAdd(GameObject player) {
            return player.TryGetComponent<PlayerRopeSlot>(out var slot) ? slot : player.AddComponent<PlayerRopeSlot>();
        }
    }
}
