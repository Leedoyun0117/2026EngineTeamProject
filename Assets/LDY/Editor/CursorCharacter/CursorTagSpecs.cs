using System.Collections.Generic;
using System.Linq;

namespace LDY.Script {
    internal readonly struct TagSpec {
        public readonly string Name;
        public readonly PlayerAnimId Id;
        public readonly bool Loop;

        // 파일에 없어도 빌드를 멈추지 않는 태그. 없으면 런타임에 PlayerAnimFallback 대체 클립(Grab)을 쓴다.
        public readonly bool Optional;

        public TagSpec(string name, PlayerAnimId id, bool loop, bool optional = false) {
            Name = name;
            Id = id;
            Loop = loop;
            Optional = optional;
        }
    }

    // player_anim_cursor.aseprite 태그 이름과 PlayerAnimId, 반복 여부. 범위와 프레임 시간은 파일에서 읽는다.
    internal static class CursorTagSpecs {
        public static readonly TagSpec[] All = {
            new("idle", PlayerAnimId.Idle, true),
            new("walk", PlayerAnimId.Walk, true),
            new("run", PlayerAnimId.Run, true),
            new("sit_down", PlayerAnimId.SitDown, false),
            new("sit_loop", PlayerAnimId.SitLoop, true),
            new("stand_up", PlayerAnimId.StandUp, false),
            new("jump", PlayerAnimId.Jump, false),
            new("fall", PlayerAnimId.Fall, true),
            new("grab", PlayerAnimId.Grab, true),
            new("rope_hang", PlayerAnimId.RopeHang, true),
            new("rope_climb", PlayerAnimId.RopeClimb, true),
            new("rope_climb_down", PlayerAnimId.RopeClimbDown, true),
            // 밀기와 당기기는 같은 그림을 쓴다: Push 클립도 pull 태그(새 그림)로 굽는다. 파일의 push 태그는 쓰지 않는다(Ignored).
            new("pull", PlayerAnimId.Push, true),
            new("pull", PlayerAnimId.Pull, true, true),
            new("grip", PlayerAnimId.Grip, true, true),
            new("land", PlayerAnimId.Land, false),
            new("trapped", PlayerAnimId.Trapped, false),
            new("death", PlayerAnimId.Death, false)
        };

        // 파일에 있어도 빌드에 쓰지 않는 태그. 검증에서 "기대한 이름이 아님" 오류로 멈추지 않게 허용한다.
        public static readonly string[] Ignored = { "push" };

        // 자기 이름과 다른 태그를 빌려 쓰는 클립과 그 클립 본래 이름(보고 표시용).
        private static readonly Dictionary<PlayerAnimId, string> Borrowed = new() { [PlayerAnimId.Push] = "push" };

        public static IReadOnlyCollection<string> Names => All.Select(s => s.Name).Distinct().ToArray();

        // 보고용 이름. 다른 태그를 빌려 쓰는 클립은 "push(=pull 태그)"처럼 표시한다.
        public static string Label(PlayerAnimId id) =>
            Borrowed.TryGetValue(id, out var own) ? $"{own}(={NameOf(id)} 태그)" : NameOf(id);

        public static bool IsIgnored(string tagName) => Ignored.Contains(tagName);

        public static string NameOf(PlayerAnimId id) {
            foreach (var spec in All)
                if (spec.Id == id)
                    return spec.Name;

            return id.ToString();
        }
    }
}
