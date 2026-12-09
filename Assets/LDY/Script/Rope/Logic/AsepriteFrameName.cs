using System.Globalization;

namespace LDY.Script {
    // "Frame_12" 같은 Aseprite 스프라이트 이름에서 프레임 번호 추출
    public static class AsepriteFrameName {
        private const string Prefix = "Frame_";

        public static bool TryParse(string name, out int frame) {
            frame = -1;
            if (name == null || !name.StartsWith(Prefix))
                return false;

            if (int.TryParse(name.Substring(Prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var parsed)) {
                frame = parsed;
                return true;
            }

            return false;
        }
    }
}
