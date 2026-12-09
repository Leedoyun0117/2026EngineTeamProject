using UnityEngine;

namespace LDY.KeyGuide {
    // 끝까지 보고 닫으면 1 저장
    public static class KeyGuideSeenStore {
        public const string Key = "LDY_KeyGuideSeen";

        public static bool HasSeen => PlayerPrefs.GetInt(Key, 0) == 1;

        public static void MarkSeen() {
            PlayerPrefs.SetInt(Key, 1);
            PlayerPrefs.Save();
        }

        public static void Reset() {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
