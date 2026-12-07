using System.Collections.Generic;
using System.Linq;

namespace LDY.StageImport.Core {
    public enum StillFrameSource { Clip, TagFirstFrame, Fail }

    public readonly struct StillFrameChoice {
        public readonly StillFrameSource Source;
        public readonly string SpriteName; // TagFirstFrame일 때 찾을 스프라이트 이름
        public readonly string Error; // Fail 사유

        public StillFrameChoice(StillFrameSource source, string spriteName, string error) {
            Source = source;
            SpriteName = spriteName;
            Error = error;
        }

        public override string ToString() => Source == StillFrameSource.Fail ? $"Fail: {Error}" : $"{Source} {SpriteName}";
    }

    //   클립이 있으면 클립의 첫 키.
    //   클립 없을 때(임포터가 1프레임 태그엔 클립을 안 만듦):
    //     정지 프레임 칸 → 태그 범위 첫 프레임 스프라이트 직접 사용
    //     반복 애니 칸(idle, walk 등) → 실패(애니 생성 불가)
    // 스프라이트 이름은 Aseprite 임포터 규칙: 1장이면 파일 이름, 여러 장이면 "Frame_{번호}"
    public static class StillFrameRule {
        public static StillFrameChoice Choose(string tag, bool loop, bool hasClip, int frameCount, IReadOnlyList<AsepriteTag> tags, string fileStem) {
            if (hasClip) return new StillFrameChoice(StillFrameSource.Clip, null, null);
            if (loop) return Fail($"반복 애니메이션 태그 '{tag}' 클립 없음 → 임포터의 Generate Animation Clips·태그 프레임 수 확인");

            var found = tags?.Where(t => t.Name == tag).ToList() ?? new List<AsepriteTag>();
            if (found.Count == 0) return Fail($"태그 '{tag}' 없음 (있는 태그: {(tags == null || tags.Count == 0 ? "없음" : string.Join(", ", tags))})");
            int first = found[0].From;
            if (first < 0 || first >= frameCount) return Fail($"태그 '{tag}' 첫 프레임 {first}가 프레임 수 {frameCount} 밖");
            return new StillFrameChoice(StillFrameSource.TagFirstFrame, SpriteName(first, frameCount, fileStem), null);
        }

        public static string SpriteName(int frame, int frameCount, string fileStem) => frameCount == 1 ? fileStem : $"Frame_{frame}";

        private static StillFrameChoice Fail(string error) => new StillFrameChoice(StillFrameSource.Fail, null, error);
    }
}
