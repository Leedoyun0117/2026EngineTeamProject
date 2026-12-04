using System;
using System.Collections.Generic;
using System.Linq;

namespace LDY.StageImport.Core {
    // 신호 블록·버튼 문 묶음(SignalGroup_*)을 켜고 끄는 HES 스위치·버튼. 필드 이름은 HES 코드 그대로.
    public enum SignalSourceKind {
        Switch,          // door (GameObject)
        NormalButton,    // door (GameObject)
        LongPressButton, // door (GameObject)
        ButtonBox        // receiver (List<GameObject>)
    }

    public enum SignalLinkStatus {
        Link,          // 새로 연결
        AlreadyLinked, // 이미 이 묶음이 연결돼 있음
        NeedsUser      // 연결하지 않음 → 사용자 확인 필요
    }

    // 씬의 스위치·버튼 하나. Linked: 지금 door(또는 receiver 목록)에 들어 있는 오브젝트 이름(빈 칸 제외).
    public sealed class SignalSource {
        public SignalSource(int id, SignalSourceKind kind, string name, float x, float y, IReadOnlyList<string> linked) {
            Id = id;
            Kind = kind;
            Name = name;
            X = x;
            Y = y;
            Linked = linked ?? Array.Empty<string>();
        }

        public int Id { get; }
        public SignalSourceKind Kind { get; }
        public string Name { get; }
        public float X { get; }
        public float Y { get; }
        public IReadOnlyList<string> Linked { get; }
        public override string ToString() => $"{Kind} '{Name}' @({X:0.##},{Y:0.##})";
    }

    // 연결할 묶음 하나. Rects: 묶음이 덮는 칸(거리 계산용).
    public sealed class SignalRequest {
        public SignalRequest(string group, AreaFillKind kind, IReadOnlyList<GridRect> rects, bool ignoreMaxDistance = false,
            (float x, float y)? pinnedPoint = null) {
            Group = group;
            PinnedPoint = pinnedPoint;
            if (pinnedPoint.HasValue) ignoreMaxDistance = true;
            Kind = kind;
            Rects = rects ?? Array.Empty<GridRect>();
            IgnoreMaxDistance = ignoreMaxDistance;
        }

        // 같은 이름의 버튼문 영역들을 한 묶음으로 묶고 버튼이 하나뿐일 때(AreaBundleRules)만 12칸 제한을 무시한다.
        public bool IgnoreMaxDistance { get; }

        // 1-5처럼 사용자가 정한 연결: 이 위치에 가장 가까운 스위치·버튼을 쓰고 거리 제한(12칸)은 보지 않는다(SignalFixedLinks).
        public (float x, float y)? PinnedPoint { get; }

        public string Group { get; }
        public AreaFillKind Kind { get; }
        public IReadOnlyList<GridRect> Rects { get; }
    }

    public sealed class SignalLinkPlan {
        public SignalRequest Request;
        public SignalSource Source; // 가장 가까운 스위치·버튼(없으면 null)
        public float Distance;
        public SignalLinkStatus Status;
        public string Reason;       // NeedsUser일 때 까닭

        public string DescribeSource() => Source == null ? "스위치·버튼 없음" : $"{Source} 거리 {Distance:0.##}";

        public string DescribeStatus(bool applied) {
            switch (Status) {
                case SignalLinkStatus.Link: return applied ? "연결함" : "연결할 것";
                case SignalLinkStatus.AlreadyLinked: return "이미 연결됨";
                default: return "사용자 확인 필요: " + Reason;
            }
        }
    }

    public static class SignalLinkRules {
        // 영역에서 이보다 먼 스위치·버튼은 "가까운 것 없음"으로 본다(칸 단위).
        public const float MaxDistance = 12f;

        // HES 코드가 door를 다루는 방식(보고용).
        public static string Behavior(SignalSourceKind kind) {
            switch (kind) {
                case SignalSourceKind.Switch:
                    return "Switch: 닿을 때마다 토글, Update가 매 프레임 door.SetActive(!토글)로 덮어씀(처음엔 켜짐)";
                case SignalSourceKind.NormalButton:
                    return "NormalButton: 닿으면 door.SetActive(false) 한 번(다시 켜지 않음)";
                case SignalSourceKind.LongPressButton:
                    return "LongPressButton: 닿는 동안 door 끔, 떨어지면 켬";
                default:
                    return "ButtonBox: Box 태그가 닿는 동안 receiver 목록을 끔, 떨어지면 켬";
            }
        }

        // 이 스위치·버튼이 이 묶음을 의도대로 다룰 수 있는가. HES 스위치·버튼은 모두 door를 "끄는" 쪽이라
        // 꺼 둔 묶음을 켜야 하는 "나타남"은 어느 것으로도 의도대로 되지 않는다.
        public static bool CanDrive(AreaFillKind kind, SignalSourceKind source, out string why) {
            why = null;
            if (kind != AreaFillKind.AppearDoor) return AreaFillRules.UsesSignalGroup(kind);
            switch (source) {
                case SignalSourceKind.Switch:
                    why = "Switch.Update가 처음 상태(꺼짐)를 매 프레임 켜짐으로 덮어써 처음부터 보이고, 닿으면 사라짐(반대)";
                    break;
                case SignalSourceKind.NormalButton:
                    why = "NormalButton은 SetActive(false)만 해서 꺼 둔 블록이 영영 나타나지 않음";
                    break;
                case SignalSourceKind.LongPressButton:
                    why = "LongPressButton은 누르는 동안 끄고 떼면 켬 → 처음 한 번 밟았다 떼야 나타나고, 누르는 동안엔 사라짐(반대)";
                    break;
                default:
                    why = "ButtonBox는 상자가 있는 동안 끄고 치우면 켬 → 상자를 치워야 나타남(반대)";
                    break;
            }

            return false;
        }

        // 점(x,y)에서 사각형들(칸 [X, X+W] × [Y, Y+H])까지 가장 짧은 거리. 안에 있으면 0.
        public static float Distance(float x, float y, IEnumerable<GridRect> rects) {
            var best = float.MaxValue;
            foreach (var r in rects) {
                var dx = Math.Max(Math.Max(r.X - x, 0f), x - (r.X + r.Width));
                var dy = Math.Max(Math.Max(r.Y - y, 0f), y - (r.Y + r.Height));
                best = Math.Min(best, (float)Math.Sqrt(dx * dx + dy * dy));
            }

            return best;
        }

        // 묶음마다 가장 가까운 스위치·버튼 하나. 다른 후보로 넘어가지 않는다.
        // 가까운 순서로 차지하며, claimed(같은 실행에서 이미 차지한 스위치 Id)는 갱신된다.
        // 이미 다른 오브젝트가 들어 있거나 먼저 차지된 스위치는 연결하지 않고 NeedsUser.
        public static List<SignalLinkPlan> Assign(IReadOnlyList<SignalRequest> requests, IReadOnlyList<SignalSource> sources, IDictionary<int, string> claimed) {
            var plans = new List<SignalLinkPlan>();
            foreach (var request in requests) {
                var plan = new SignalLinkPlan { Request = request, Distance = float.MaxValue };
                if (request.PinnedPoint.HasValue) {
                    plan.Source = SignalFixedLinks.NearestTo(request.PinnedPoint.Value, sources);
                    plan.Distance = plan.Source == null ? float.MaxValue : Distance(plan.Source.X, plan.Source.Y, request.Rects);
                }
                else {
                    foreach (var s in sources.OrderBy(s => s.Id)) {
                        var d = Distance(s.X, s.Y, request.Rects);
                        if (d >= plan.Distance) continue;
                        plan.Source = s;
                        plan.Distance = d;
                    }
                }

                plans.Add(plan);
            }

            foreach (var plan in plans.OrderBy(p => p.Distance).ThenBy(p => p.Request.Group, StringComparer.Ordinal)) {
                var group = plan.Request.Group;
                var source = plan.Source;
                plan.Status = SignalLinkStatus.NeedsUser;
                if (source == null) {
                    plan.Reason = "씬에 스위치·버튼이 없음";
                    continue;
                }

                if (plan.Distance > MaxDistance && !plan.Request.IgnoreMaxDistance) {
                    plan.Reason = $"가장 가까운 것도 {MaxDistance:0}칸보다 멂";
                    continue;
                }

                if (!CanDrive(plan.Request.Kind, source.Kind, out var why)) {
                    plan.Reason = why;
                    continue;
                }

                if (claimed.TryGetValue(source.Id, out var owner) && owner != group) {
                    plan.Reason = $"같은 스위치를 {owner}가 먼저 차지(더 가까움)";
                    continue;
                }

                var others = source.Linked.Where(n => n != group).ToList();
                if (others.Count > 0) {
                    plan.Reason = $"이미 {string.Join(", ", others)} 연결됨(덮어쓰지 않음)";
                    continue;
                }

                plan.Status = source.Linked.Count > 0 ? SignalLinkStatus.AlreadyLinked : SignalLinkStatus.Link;
                claimed[source.Id] = group;
            }

            return plans;
        }
    }
}
