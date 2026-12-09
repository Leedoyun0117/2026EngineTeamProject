using System.Collections.Generic;
using System.Linq;

namespace LDY.Script {
    internal readonly struct TagSpec {
        public readonly string Name;
        public readonly PlayerAnimId Id;
        public readonly bool Loop;

        // 없어도 빌드 안 멈추는 태그. 런타임엔 PlayerAnimFallback(Grab)으로 대체
        public readonly bool Optional;

        public TagSpec(string name, PlayerAnimId id, bool loop, bool optional = false) {
            Name = name;
            Id = id;
            Loop = loop;
            Optional = optional;
        }
    }

    // 범위·프레임 시간은 파일에서 읽음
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
            // 밀기/당기기 같은 그림 사용 - Push 클립도 pull 태그(새 그림)로 굽고, 파일의 push 태그는 무시
            new("pull", PlayerAnimId.Push, true),
            new("pull", PlayerAnimId.Pull, true, true),
            new("grip", PlayerAnimId.Grip, true, true),
            new("land", PlayerAnimId.Land, false),
            new("trapped", PlayerAnimId.Trapped, false),
            new("death", PlayerAnimId.Death, false)
        };

        // 파일에 있어도 빌드에 안 쓰는 태그. 검증 단계에서 "예상 외 이름"으로 멈추지 않게 허용
        public static readonly string[] Ignored = { "push" };

        // 다른 태그를 빌려 쓰는 클립 → 본래 이름(보고 표시용)
        private static readonly Dictionary<PlayerAnimId, string> Borrowed = new() { [PlayerAnimId.Push] = "push" };

        public static IReadOnlyCollection<string> Names => All.Select(s => s.Name).Distinct().ToArray();

        // 보고용. 빌려 쓰는 클립은 "push(=pull 태그)" 식으로 표시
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
