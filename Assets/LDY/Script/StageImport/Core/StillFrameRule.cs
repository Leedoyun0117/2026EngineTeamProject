using System.Collections.Generic;
using System.Linq;

namespace LDY.StageImport.Core {
    public enum StillFrameSource { Clip, TagFirstFrame, Fail }

    public readonly struct StillFrameChoice {
        public readonly StillFrameSource Source;
        public readonly string SpriteName; // TagFirstFrame일 때 찾을 스프라이트 이름
        public readonly string Error;      // Fail일 때 이유

        public StillFrameChoice(StillFrameSource source, string spriteName, string error) {
            Source = source;
            SpriteName = spriteName;
            Error = error;
        }

        public override string ToString() => Source == StillFrameSource.Fail ? $"Fail: {Error}" : $"{Source} {SpriteName}";
    }

    // 태그로 프레임을 고르는 규칙.
    //   클립이 있으면 클립의 첫 키.
    //   클립이 없을 때(임포터는 1프레임 태그에 클립을 만들지 않는다):
    //     정지 프레임 칸 → 태그 범위의 첫 프레임 스프라이트를 직접 쓴다
    //     반복 애니메이션 칸(idle, walk 등) → 실패(애니메이션을 만들 수 없음)
    // 스프라이트 이름은 Aseprite 임포터 규칙: 프레임이 1장이면 파일 이름, 여러 장이면 "Frame_{번호}".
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
