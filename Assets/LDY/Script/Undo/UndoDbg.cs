using System.Diagnostics;
using Debug = UnityEngine.Debug;

namespace LDY.Script {
    // 에디터·개발 빌드 전용(FlowDbg와 같은 방식)
    internal static class UndoDbg {
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string message) => Debug.Log("[UndoDbg] " + message);
    }
}
