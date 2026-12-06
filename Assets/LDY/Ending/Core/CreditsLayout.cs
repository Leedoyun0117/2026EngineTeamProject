using System.Collections.Generic;

namespace LDY.Ending.Core {
    public enum CreditLineKind {
        Title,  // 맨 위 제목("Cursor")
        Role,   // 역할
        Name,   // 이름(또는 출처 한 줄)
        Thanks  // 맨 끝 한 줄
    }

    public readonly struct CreditLine {
        public CreditLine(CreditLineKind kind, string text) {
            Kind = kind;
            Text = text;
        }

        public CreditLineKind Kind { get; }
        public string Text { get; }
    }

    // 역할 하나와 그 아래 줄들. 팀 크레딧(CreditData)과 추가 항목(EndingScript.extraCredits)이 같은 모양으로 들어온다.
    public sealed class CreditBlock {
        public CreditBlock(string role, IReadOnlyList<string> lines) {
            Role = role;
            Lines = lines ?? new string[0];
        }

        public string Role { get; }
        public IReadOnlyList<string> Lines { get; }
    }

    // 표시할 줄 목록 만들기: 제목 → 팀 크레딧 → 추가 항목 → 마지막 한 줄. 빈 역할·빈 줄은 건너뛴다.
    public static class CreditsContent {
        public static List<CreditLine> Build(string title, IEnumerable<CreditBlock> primary,
            IEnumerable<CreditBlock> extra, string thanks) {
            var lines = new List<CreditLine>();
            if (!IsBlank(title)) lines.Add(new CreditLine(CreditLineKind.Title, title));
            AddBlocks(lines, primary);
            AddBlocks(lines, extra);
            if (!IsBlank(thanks)) lines.Add(new CreditLine(CreditLineKind.Thanks, thanks));
            return lines;
        }

        // 역할이나 이름이 한 줄이라도 있는가. 없으면 크레딧을 띄우지 않고 선택 화면으로 돌아간다(폴백).
        public static bool HasBody(IReadOnlyList<CreditLine> lines) {
            if (lines == null) return false;
            foreach (var line in lines)
                if (line.Kind == CreditLineKind.Role || line.Kind == CreditLineKind.Name)
                    return true;
            return false;
        }

        private static void AddBlocks(List<CreditLine> lines, IEnumerable<CreditBlock> blocks) {
            if (blocks == null) return;
            foreach (var block in blocks) {
                if (block == null) continue;
                var names = new List<string>();
                foreach (var name in block.Lines)
                    if (!IsBlank(name)) names.Add(name);
                if (IsBlank(block.Role) && names.Count == 0) continue;
                if (!IsBlank(block.Role)) lines.Add(new CreditLine(CreditLineKind.Role, block.Role));
                foreach (var name in names) lines.Add(new CreditLine(CreditLineKind.Name, name));
            }
        }

        private static bool IsBlank(string s) => string.IsNullOrEmpty(s) || s.Trim().Length == 0;
    }

    // 줄 높이(캔버스 픽셀, 640x360 기준이라 해상도와 무관)로 줄 위치와 스크롤 거리를 계산한다.
    // 스크롤 값 s = 내용 맨 위가 보기 영역 바닥에서 올라간 거리. 시작 s = 0(아무것도 안 보임),
    // 끝 s = 마지막 줄 가운데가 보기 영역 가운데에 오는 값. 줄이 많을수록 거리가 길어질 뿐 잘리지 않는다.
    public sealed class CreditsLayout {
        public const float TitleGap = 24f;   // 제목 뒤 첫 역할 앞
        public const float RoleGap = 16f;    // 역할 묶음 사이
        public const float NameGap = 2f;     // 역할과 첫 이름 사이
        public const float ThanksGap = 40f;  // 마지막 한 줄 앞

        private readonly float[] _tops;

        public CreditsLayout(IReadOnlyList<CreditLine> lines, IReadOnlyList<float> heights, float viewportHeight) {
            CoreGuard.NotNull(lines, nameof(lines));
            CoreGuard.NotNull(heights, nameof(heights));
            var count = lines.Count < heights.Count ? lines.Count : heights.Count;
            _tops = new float[count];
            var y = 0f;
            for (var i = 0; i < count; i++) {
                if (i > 0) y += GapBefore(lines[i - 1].Kind, lines[i].Kind);
                _tops[i] = y;
                y += Positive(heights[i]);
            }

            ContentHeight = y;
            ViewportHeight = Positive(viewportHeight);
            var last = count > 0 ? Positive(heights[count - 1]) : 0f;
            ScrollDistance = count == 0 ? 0f : Positive(ViewportHeight * 0.5f + ContentHeight - last * 0.5f);
        }

        public int Count => _tops.Length;
        public float ContentHeight { get; }
        public float ViewportHeight { get; }
        public float ScrollDistance { get; }

        // 내용 맨 위에서 i번째 줄 위쪽까지의 거리
        public float TopOf(int index) => _tops[index];

        public static float GapBefore(CreditLineKind previous, CreditLineKind kind) {
            switch (kind) {
                case CreditLineKind.Thanks: return ThanksGap;
                case CreditLineKind.Role: return previous == CreditLineKind.Title ? TitleGap : RoleGap;
                case CreditLineKind.Name:
                    if (previous == CreditLineKind.Title) return TitleGap;
                    return previous == CreditLineKind.Role ? NameGap : 0f;
                default: return 0f;
            }
        }

        private static float Positive(float v) => float.IsNaN(v) || v < 0f ? 0f : v;
    }
}
