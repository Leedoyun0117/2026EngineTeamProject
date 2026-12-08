using System.Diagnostics;
using Debug = UnityEngine.Debug;

namespace LDY.Flow {
    // 흐름 분기 진단 로그. 에디터·Development Build 전용, 릴리스에선 호출(인자 계산 포함)째 제거
    internal static class FlowDbg {
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string message) => Debug.Log("[FlowDbg] " + message);
    }
}
