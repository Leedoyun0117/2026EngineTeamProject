using System.Text;

namespace LDY.KeyGuide.Core {
    // 하단 장 표시(● ○ ○). 기호는 스킨에서 받는다.
    public static class KeyGuideDots {
        public static string Build(int count, int index, string on, string off) {
            var builder = new StringBuilder();
            for (var i = 0; i < count; i++) {
                if (i > 0) builder.Append(' ');
                builder.Append(i == index ? on : off);
            }

            return builder.ToString();
        }
    }
}
