using System.Diagnostics;

namespace LDY.Hive {
    // 에디터·개발 빌드 전용 디버그 로그(일반 빌드에선 호출·인자 계산째 제거)
    public static class HiveDbg {
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string message) {
            UnityEngine.Debug.Log("[HiveDbg] " + message);
        }
    }
}
