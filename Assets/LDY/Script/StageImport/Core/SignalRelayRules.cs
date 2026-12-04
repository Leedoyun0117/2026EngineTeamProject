using System;
using System.Collections.Generic;
using System.Linq;

namespace LDY.StageImport.Core {
    public enum RelayRole {
        HideOnPress, // 끄면 꺼질 묶음(연한 블록, 버튼 문)
        ShowOnPress  // 켜질 묶음(나타남)
    }

    public sealed class RelayMember {
        public RelayMember(string group, RelayRole role, IReadOnlyList<GridRect> rects, int blocks) {
            Group = group;
            Role = role;
            Rects = rects ?? Array.Empty<GridRect>();
            Blocks = blocks;
        }

        public string Group { get; }
        public RelayRole Role { get; }
        public IReadOnlyList<GridRect> Rects { get; }
        public int Blocks { get; }
    }

    public sealed class RelayCandidate {
        public RelayCandidate(SignalSource source, float distance) {
            Source = source;
            Distance = distance;
        }

        public SignalSource Source { get; }
        public float Distance { get; }
    }

    // 한 씬의 신호 중계 하나가 어느 버튼에 달리는가.
    public sealed class RelayPlan {
        public string RelayName;
        public IReadOnlyList<RelayMember> Members = Array.Empty<RelayMember>();
        public SignalSource Source;                 // 고른 버튼(없으면 null)
        public float Distance;
        public List<RelayCandidate> Candidates = new List<RelayCandidate>();
        public bool Close;                          // 둘째 후보가 첫째와 거의 같은 거리 → 사용자가 확인
        public bool Picked;                         // ButtonPicks 표로 정함
        public SignalLinkStatus Status;
        public string Reason;

        public int Blocks(RelayRole role) => Members.Where(m => m.Role == role).Sum(m => m.Blocks);
        public int Groups(RelayRole role) => Members.Count(m => m.Role == role);
        public string DescribeSource() => Source == null ? "스위치·버튼 없음" : $"{Source} 거리 {Distance:0.##}";

        public string DescribeStatus(bool applied) {
            switch (Status) {
                case SignalLinkStatus.Link: return applied ? "연결함" : "연결할 것";
                case SignalLinkStatus.AlreadyLinked: return "이미 연결됨";
                default: return "사용자 확인 필요: " + Reason;
            }
        }
    }

    // 신호 중계 규칙(엔진 없이). 나타남 영역(켜질 묶음)에서 가장 가까운 버튼 하나에 중계를 달고,
    // 사라지는 블록 묶음은 같은 중계로 끈다. 버튼 문은 가장 가까운 버튼이 중계의 버튼과 같을 때만 같은 중계로 끈다.
    public static class SignalRelayRules {
        public const string RelayPrefix = "SignalRelay_";

        // 둘째 후보가 첫째보다 이만큼 이내로만 멀면 "접전"으로 알린다(칸).
        public const float CloseMargin = 3f;

        // 사용자가 Dry Run을 보고 버튼을 정한 곳(스테이지 → 버튼 위치). 가장 가까운 것 대신 이 위치에 가장 가까운 버튼을 쓴다. 기본은 2-6만 있다.
        public static readonly Dictionary<string, (float x, float y)> ButtonPicks = new Dictionary<string, (float x, float y)> {
            // 2-6: 나타남 영역 둘 가까이에 버튼이 둘(LongPress 10.5,9.34 / Normal 27.5,6.34)이라 사용자가 Normal로 확정(버튼 문도 같은 버튼).
            ["2-6"] = (27.5f, 6.34f)
            // 1-5는 중계를 쓰지 않는다: 드래그 UI·자르기 UI 앞 세 칸 묶음이 모두 "사라지는 블록"이라 SignalFixedLinks가 위치로 직접 잇는다.
        };

        public static string RelayName(string stageId) => RelayPrefix + stageId;

        // 중계가 움직이는 방식은 버튼 종류와 상관없다(모두 door를 끄고 켜는 것뿐).
        public static RelayPlan Plan(string relayName, IReadOnlyList<RelayMember> members, IReadOnlyList<SignalSource> sources,
            IDictionary<int, string> claimed, (float x, float y)? pick = null) {
            var plan = new RelayPlan { RelayName = relayName, Members = members, Status = SignalLinkStatus.NeedsUser };
            // 거리는 나타남 영역 기준(없으면 전체).
            var basis = members.Where(m => m.Role == RelayRole.ShowOnPress).ToList();
            if (basis.Count == 0) basis = members.ToList();
            var rects = basis.SelectMany(m => m.Rects).ToList();
            if (rects.Count == 0 || sources.Count == 0) {
                plan.Reason = sources.Count == 0 ? "씬에 스위치·버튼이 없음" : "나타남 영역이 비어 있음";
                return plan;
            }

            plan.Candidates = sources.Select(s => new RelayCandidate(s, SignalLinkRules.Distance(s.X, s.Y, rects)))
                .OrderBy(c => c.Distance).ThenBy(c => c.Source.Id).ToList();
            var chosen = plan.Candidates[0];
            if (pick.HasValue) {
                chosen = plan.Candidates.OrderBy(c => Math.Abs(c.Source.X - pick.Value.x) + Math.Abs(c.Source.Y - pick.Value.y)).First();
                plan.Picked = true;
            }

            plan.Source = chosen.Source;
            plan.Distance = chosen.Distance;
            plan.Close = !plan.Picked && plan.Candidates.Count > 1 && plan.Candidates[1].Distance - chosen.Distance <= CloseMargin;

            if (plan.Close) {
                var names = string.Join(", ", plan.Candidates.Take(2).Select(c => $"{c.Source.Name}@({c.Source.X:0.##},{c.Source.Y:0.##}) 거리 {c.Distance:0.##}"));
                plan.Reason = $"가까운 버튼이 둘 이상이라 사용자가 정해야 함({names}) → SignalRelayRules.ButtonPicks에 스테이지와 버튼 위치를 넣고 다시 실행";
                return plan;
            }

            if (plan.Distance > SignalLinkRules.MaxDistance && !plan.Picked) {
                plan.Reason = $"가장 가까운 것도 {SignalLinkRules.MaxDistance:0}칸보다 멂";
                return plan;
            }

            if (claimed.TryGetValue(plan.Source.Id, out var owner) && owner != relayName) {
                plan.Reason = $"같은 버튼을 {owner}가 먼저 차지";
                return plan;
            }

            var others = plan.Source.Linked.Where(n => n != relayName).ToList();
            if (others.Count > 0) {
                plan.Reason = $"이미 {string.Join(", ", others)} 연결됨(덮어쓰지 않음)";
                return plan;
            }

            plan.Status = plan.Source.Linked.Count > 0 ? SignalLinkStatus.AlreadyLinked : SignalLinkStatus.Link;
            claimed[plan.Source.Id] = relayName;
            return plan;
        }

        // 버튼 문·사라짐 묶음 하나가 이 중계에 들어가는가: 중계가 정해졌고, 그 묶음에서 가장 가까운 버튼이 중계의 버튼과 같을 때.
        // (한 버튼의 door는 하나뿐이라 따로 연결하면 서로 덮어쓰지 못한다)
        public static bool JoinsRelay(SignalRequest request, RelayPlan plan, IReadOnlyList<SignalSource> sources) {
            if (plan == null || plan.Source == null || plan.Status == SignalLinkStatus.NeedsUser) return false;
            if (request.Kind != AreaFillKind.ButtonDoor && request.Kind != AreaFillKind.DisappearDoor) return false;
            if (request.PinnedPoint.HasValue) {
                var pinned = SignalFixedLinks.NearestTo(request.PinnedPoint.Value, sources);
                return pinned != null && pinned.Id == plan.Source.Id;
            }

            SignalSource nearest = null;
            var best = float.MaxValue;
            foreach (var s in sources.OrderBy(s => s.Id)) {
                var d = SignalLinkRules.Distance(s.X, s.Y, request.Rects);
                if (d >= best) continue;
                best = d;
                nearest = s;
            }

            return nearest != null && nearest.Id == plan.Source.Id &&
                   (best <= SignalLinkRules.MaxDistance || request.IgnoreMaxDistance);
        }
    }
}
