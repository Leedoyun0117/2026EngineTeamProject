using System;
using System.Collections.Generic;

namespace LDY.SignalWire.Core {
    // 신호선을 그리지 않을 연결 목록(데이터). 연결이 드러나면 퍼즐 답이 되는 것을 걸러낸다.
    // stageId가 "*"이면 모든 스테이지. kind는 소스 종류 또는 대상 종류 이름이다(WireKinds).
    public readonly struct WireExclusionRule {
        public readonly string StageId;
        public readonly string Kind;
        public readonly string Reason;

        public WireExclusionRule(string stageId, string kind, string reason) {
            StageId = stageId;
            Kind = kind;
            Reason = reason;
        }
    }

    public static class WireKinds {
        public const string RealBlock = "RealBlock";
        public const string FakeBlock = "FakeBlock";
        public const string DarkOnlyBlock = "DarkOnlyBlock";
        public const string BlockSwitch = "BlockSwitch";   // HES Block / BlockManager: 진짜·가짜 블록을 밟아 고르는 쪽
    }

    public static class WireExclusions {
        public const string AnyStage = "*";

        public static readonly IReadOnlyList<WireExclusionRule> Default = new[] {
            new WireExclusionRule("3-1", WireKinds.RealBlock, "진짜/가짜 블록 구분이 답이 된다"),
            new WireExclusionRule("3-1", WireKinds.FakeBlock, "진짜/가짜 블록 구분이 답이 된다"),
            new WireExclusionRule("3-1", WireKinds.BlockSwitch, "진짜/가짜 블록 구분이 답이 된다"),
            new WireExclusionRule("3-4", WireKinds.RealBlock, "진짜/가짜 블록 구분이 답이 된다"),
            new WireExclusionRule("3-4", WireKinds.FakeBlock, "진짜/가짜 블록 구분이 답이 된다"),
            new WireExclusionRule("3-4", WireKinds.BlockSwitch, "진짜/가짜 블록 구분이 답이 된다"),
            new WireExclusionRule(AnyStage, WireKinds.DarkOnlyBlock, "어둠 속에서만 보이는 블록 위치가 드러난다"),
        };

        // 소스 종류와 대상(묶음 안 전부)의 종류 중 하나라도 규칙에 걸리면 제외한다.
        public static bool IsExcluded(IReadOnlyList<WireExclusionRule> rules, string stageId, string sourceKind,
            IEnumerable<string> targetKinds, out string reason) {
            reason = null;
            if (rules == null) return false;
            foreach (var rule in rules) {
                if (rule.StageId != AnyStage && !string.Equals(rule.StageId, stageId, StringComparison.Ordinal)) continue;
                if (string.Equals(rule.Kind, sourceKind, StringComparison.Ordinal)) {
                    reason = rule.Kind + ": " + rule.Reason;
                    return true;
                }

                if (targetKinds == null) continue;
                foreach (var kind in targetKinds) {
                    if (!string.Equals(rule.Kind, kind, StringComparison.Ordinal)) continue;
                    reason = rule.Kind + ": " + rule.Reason;
                    return true;
                }
            }

            return false;
        }
    }
}
