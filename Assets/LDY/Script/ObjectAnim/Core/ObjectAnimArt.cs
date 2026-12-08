using System.Collections.Generic;

namespace LDY.ObjectAnim {
    // ArtId = 월드 접두사 + 파일명(W1·W3에 같은 이름 signal_block이 있어서 파일명만으론 구분 불가)
    public readonly struct ObjectAnimArt {
        public const float ProjectPpu = 40f;
        private const string W1 = "Assets/LDY/Sprites/stage1_music_objects/stage1_music_objects/";
        private const string W1Root = "Assets/LDY/Sprites/stage1_music_objects/";
        private const string W2 = "Assets/LDY/Sprites/stage2_explorer_objects/stage2_explorer_objects/";
        private const string W3 = "Assets/LDY/Sprites/stage3_recycle_objects (1)/stage3_recycle_objects/";

        public ObjectAnimArt(string id, string path, int frameCount, params int[] blankFrames) {
            Id = id;
            Path = path;
            FrameCount = frameCount;
            BlankFrames = blankFrames ?? new int[0];
        }

        public string Id { get; }
        public string Path { get; }

        // 그림이 바뀌어 표와 달라지면 빌드에서 거부
        public int FrameCount { get; }

        // 완전 투명 프레임 번호. 임포터가 빈 프레임은 스프라이트를 안 만들어서(예: wall_barrier 마지막 vanish) 라이브러리엔 null로
        public int[] BlankFrames { get; }

        public bool IsBlank(int frame) => System.Array.IndexOf(BlankFrames, frame) >= 0;

        public static readonly IReadOnlyList<ObjectAnimArt> All = new[] {
            new ObjectAnimArt("w1.button", W1 + "button.aseprite", 2),
            new ObjectAnimArt("w1.long_press_button", W1 + "long_press_button.aseprite", 6),
            new ObjectAnimArt("w2.drop_zone", W2 + "drop_zone.aseprite", 4),
            new ObjectAnimArt("w1.signal_block", W1 + "signal_block.aseprite", 6),
            new ObjectAnimArt("w1.signal_floor", W1 + "signal_floor.aseprite", 6),
            new ObjectAnimArt("w2.tree_row_block", W2 + "tree_row_block.aseprite", 6),
            new ObjectAnimArt("w1.wall_barrier", W1 + "wall_barrier.aseprite", 5, 4),
            new ObjectAnimArt("w2.lever", W2 + "lever.aseprite", 2),
            new ObjectAnimArt("w3.lever", W3 + "lever.aseprite", 2),
            // 1-5 LockSwitch: off 0 / lit 1-2 / pressed 3-4. 파일은 stage1_music_objects 바로 아래
            new ObjectAnimArt("w1.lockswitch", W1Root + "lockswitch_w1.aseprite", 5)
        };

        public static bool TryFind(string id, out ObjectAnimArt art) {
            foreach (var candidate in All) {
                if (candidate.Id != id) continue;
                art = candidate;
                return true;
            }

            art = default;
            return false;
        }
    }
}
