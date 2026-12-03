using System.Diagnostics;
using Debug = UnityEngine.Debug;

namespace LDY.Script {
    // Z 되돌리기 진단 로그. 에디터와 개발 빌드에서만 컴파일된다(FlowDbg와 같은 방식).
    internal static class UndoDbg {
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string message) => Debug.Log("[UndoDbg] " + message);
    }
}
