namespace LDY.StageImport.Core {
    // 앞뒤 공백 무시, 앞자리 0 제거("02-03" → "2-3")
    public static class StageNameId {
        public const string TutorialMark = "T";

        public static bool TryParse(string name, out int world, out string stageId) {
            world = 0;
            stageId = null;
            if (name == null) return false;

            var text = name.Trim();
            var dash = text.IndexOf('-');
            if (dash <= 0 || dash == text.Length - 1 || dash != text.LastIndexOf('-')) return false;

            var left = text.Substring(0, dash);
            var right = text.Substring(dash + 1);
            if (!TryNumber(left, out var w)) return false;

            string second;
            if (right == TutorialMark) second = TutorialMark;
            else if (TryNumber(right, out var number)) second = number.ToString();
            else return false;

            world = w;
            stageId = $"{w}-{second}";
            return true;
        }

        // char.IsDigit은 전각·타 문자권 숫자도 받아서 '0'~'9'만 따로 확인
        private static bool TryNumber(string text, out int value) {
            value = 0;
            if (text.Length == 0 || text.Length > 6) return false;
            foreach (var c in text)
                if (c < '0' || c > '9')
                    return false;
            return int.TryParse(text, out value);
        }
    }
}
