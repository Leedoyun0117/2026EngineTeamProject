#if UNITY_EDITOR || DEVELOPMENT_BUILD
using LDY.PlayerMotion;
using UnityEngine;

namespace LDY.Script {
    // F2 창의 "드래그" 탭. 탭이 열려 있는 동안 매 물리 스텝을 기록하고(최근 300스텝), CSV로 복사한다.
    // 보정·가드 면제를 바로 켜고 끌 수 있어 같은 자리에서 전후를 비교할 수 있다.
    public sealed class DragDiagTab : ITuningTab {
        private Vector2 _scroll;
        private string _copied = "";

        public string Title => "드래그";
        public float PanelWidth => 470f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install() => TuningTabs.Add(new DragDiagTab());

        public void DrawScreen() {
            DragProbe.MarkOpen();
        }

        public void DrawPanel() {
            DragProbe.MarkOpen();
            _scroll = GUILayout.BeginScrollView(_scroll);

            GUILayout.Label("보정 (LDY)");
            DragAssist.CarryEnabled = GUILayout.Toggle(DragAssist.CarryEnabled, " 잡은 상자에 플레이어 수평 속도 넣기 (a)");
            DragAssist.Carry.CarryRiders = GUILayout.Toggle(DragAssist.Carry.CarryRiders, " 위에 얹힌 상자도 같이 옮기기 (c)");
            DragAssist.Carry.Frictionless = GUILayout.Toggle(DragAssist.Carry.Frictionless, " 잡는 동안 상자 마찰 0 (c)");
            GroundSensor.IgnoreJoinedBodies =
                GUILayout.Toggle(GroundSensor.IgnoreJoinedBodies, " 옆면 가드: 잡은 상자 무시 (b)");
            DragAssist.GuardIgnorePushable =
                GUILayout.Toggle(DragAssist.GuardIgnorePushable, " 옆면 가드: 밀 수 있는 상자(DragObj+Dynamic) 무시 (b)");

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            DragProbe.Paused = GUILayout.Toggle(DragProbe.Paused, " 기록 멈춤", GUILayout.Width(90f));
            if (GUILayout.Button($"CSV 복사 ({DragProbe.Count}행)")) {
                GUIUtility.systemCopyBuffer = DragProbe.Csv();
                _copied = $"{DragProbe.Count}행 복사함";
            }

            if (GUILayout.Button("지우기", GUILayout.Width(60f))) {
                DragProbe.Clear();
                _copied = "";
            }

            GUILayout.EndHorizontal();
            if (_copied != "")
                GUILayout.Label(_copied);

            DrawLatest(DragProbe.Latest);
            DrawHints(DragProbe.Seen);
            GUILayout.EndScrollView();
        }

        private static void DrawLatest(DragProbe.Sample s) {
            GUILayout.Label("이번 스텝");
            if (s == null) {
                GUILayout.Label("  기록 없음 (플레이어가 없거나 방금 열었음)");
                return;
            }

            GUILayout.Label(
                $"  C {(s.CPressed ? "누름" : "-")}   스킬 {(s.SkillFound ? (s.SkillActive ? "켜짐" : "꺼짐") : "없음")}" +
                $"   canDrag {s.CanDrag}   잡은 것 {s.DragObj}\n" +
                $"  관절 {(s.JointOn ? "켜짐" : "꺼짐")}  연결 {(s.Box != null ? s.Box.name : "-")}" +
                $"  반력 ({s.Reaction.x:0.0}, {s.Reaction.y:0.0})\n" +
                $"  플레이어 vx 넣은 값 {s.PlayerVxSet,6:0.00} → 물리 후 {s.PlayerVxAfter,6:0.00}   vy {s.PlayerVyAfter,6:0.00}" +
                $"   땅 {(s.Grounded ? "O" : "X")}\n" +
                (s.Box != null
                    ? $"  상자 vx 보정 후 {s.BoxVxSet,6:0.00} → 물리 후 {s.BoxVxAfter,6:0.00}   vy {s.BoxVyAfter,6:0.00}\n" +
                      $"  질량 {s.Mass:0.##}  {s.BodyType}  중력 {s.Gravity:0.##}  고정 {s.Constraints}  회전 {s.Rotation:0.0}°\n" +
                      $"  보정 {(s.Carry ? "적용" : "안 함")}   위 {Or(s.Riders)}   천장 {Or(s.Ceiling)}\n" +
                      $"  접촉 {Or(s.BoxContacts)}\n"
                    : "") +
                $"  가드 {(s.GuardRan ? (s.GuardBlocked ? $"막음 {s.GuardIn:0.00}→{s.GuardOut:0.00} {s.GuardReason}" : "통과") : "안 돎(공중/입력 0)")}\n" +
                (s.GuardExempt != "" ? $"  가드 면제 {s.GuardExempt}\n" : "") +
                $"  사거리 중심 ({s.RangeCenter.x:0.00},{s.RangeCenter.y:0.00}) r {s.RangeRadius:0.00}  안 {Or(s.InRange)}  고를 것 {Or(s.Pick)}");
        }

        private static void DrawHints(DragProbe.Hints h) {
            GUILayout.Label($"기록 {h.Steps}스텝 중 (관절 켜짐 {h.JointSteps})");
            GUILayout.Label(
                $"  (a) 관절 중 플레이어·상자 둘 다 넣은 속도 절반 미만: {h.PulledBack}\n" +
                $"  (b) 옆면 가드가 막음: {h.GuardBlockedAny} (그중 상자 때문: {h.GuardBlockedBox})" +
                (h.LastGuardReason != "" ? $"\n      마지막: {h.LastGuardReason}" : "") + "\n" +
                $"  (c) 잡은 상자 위에 다른 몸: {h.Stacked}   천장/고정물 닿음: {h.Ceiling}\n" +
                $"  (d) C 누름 + 관절 꺼짐 + 사거리에 DragObj 없음: {h.MissedPick}\n" +
                $"      C 누름 + 사거리에 있는데 관절 꺼짐: {h.PickWithoutJoint}" +
                (h.LastPickMiss != "" ? $"\n      마지막: {h.LastPickMiss}" : ""));
        }

        private static string Or(string v) => string.IsNullOrEmpty(v) ? "-" : v;
    }
}
#endif
