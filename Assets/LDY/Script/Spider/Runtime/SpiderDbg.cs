using System.Diagnostics;

namespace LDY.Spider {
    // 에디터·개발 빌드 전용. 일반 빌드에선 호출째 제거(인자 계산도 안 함)
    public static class SpiderDbg {
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string message) {
            UnityEngine.Debug.Log("[SpiderDbg] " + message);
        }
    }
}
