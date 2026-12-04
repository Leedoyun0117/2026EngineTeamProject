using System.Diagnostics;
using Debug = UnityEngine.Debug;

namespace LDY.SignalWire {
    // 신호선 진단 로그. 에디터와 Development Build에서만 컴파일되고, 릴리스 빌드에서는 호출(인자 계산 포함)이 사라진다.
    internal static class WireDbg {
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string message) => Debug.Log("[WireDbg] " + message);
    }
}
