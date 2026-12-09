using System.Collections.Generic;
using LDY.Script;
using UnityEngine;

namespace LDY.ObjectAnim {
    // Tiled·Sliced 렌더러에 크기 다른 프레임을 넣으면 무늬 간격이 바뀌어 모양이 밀림
    // 그래서 첫 프레임과 크기 다른 프레임은 직전 프레임으로 대체한 클립 사용. Simple은 그대로
    internal static class ClipFrameGuard {
        public static PlayerAnimClip For(PlayerAnimClip clip, SpriteDrawMode mode) {
            if (clip == null || mode == SpriteDrawMode.Simple) return clip;

            var sizes = new List<FrameSize>(clip.frames.Length);
            foreach (var sprite in clip.frames)
                sizes.Add(sprite == null ? new FrameSize(0f, 0f, true) : new FrameSize(sprite.rect.width, sprite.rect.height, false));

            var map = FrameSizeFilter.Substitute(sizes);
            var changed = false;
            var frames = new Sprite[clip.frames.Length];
            for (var i = 0; i < frames.Length; i++) {
                frames[i] = clip.frames[map[i]];
                if (map[i] != i) changed = true;
            }

            return changed ? new PlayerAnimClip { frames = frames, durations = clip.durations, loop = clip.loop } : clip;
        }
    }
}
