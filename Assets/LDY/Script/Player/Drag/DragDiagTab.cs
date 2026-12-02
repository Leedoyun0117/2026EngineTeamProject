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
        public float PanelWidth => 540f;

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
            var grab = DragAssist.Grab;
            grab.KeepOffset = GUILayout.Toggle(grab.KeepOffset, " 잡는 순간 상대 위치 유지(관절 anchor 직접) (e)");
            grab.ResolveOverlap = GUILayout.Toggle(grab.ResolveOverlap, " 잡을 때 겹쳐 있으면 맞닿은 위치로 (e)");
            grab.SnapToContact = GUILayout.Toggle(grab.SnapToContact, " 떨어져 잡아도 맞닿게 당기기 (e, 기본 끔)");
            DrawGrab(grab.Last);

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
                      $"  접촉 {Or(s.BoxContacts)}\n" +
                      $"  (e) 콜라이더 거리 {s.Gap:0.000}{(s.Gap < -0.01f ? " 겹침!" : "")}   상대 위치 ({s.Offset.x:0.000}, {s.Offset.y:0.000})\n" +
                      $"      잡은 순간에서 벗어남 {s.Drift:0.000}   한 스텝 떨림 {s.Jitter:0.000}   관절 두 점 거리 {s.AnchorError:0.000}\n" +
                      $"      방향 {s.Facing}   그림이 상자 면을 넘은 폭 {s.SpriteOverlapPx:0.0}px (그림 사각형, 투명 여백 포함)\n"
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
                (h.LastPickMiss != "" ? $"\n      마지막: {h.LastPickMiss}" : "") + "\n" +
                $"  (e) 겹침(0.01 넘게): {h.Overlapped}   최소 거리 {(float.IsInfinity(h.MinGap) ? "-" : h.MinGap.ToString("0.000"))}\n" +
                $"      잡은 순간에서 최대 벗어남 {h.MaxDrift:0.000}   떨림(0.01 넘게) {h.Jittery}스텝, 최대 {h.MaxJitter:0.000}\n" +
                $"      상자 반대쪽 보기 {h.FacingAway}스텝   그림이 상자를 1px 넘게 넘음 {h.SpriteInto}스텝, 최대 {h.MaxSpriteInto:0.0}px\n" +
                $"      상자 회전 최대 {h.MaxRotation:0.0}°");
        }

        // 마지막 잡기: 태영 설정(자동 계산)대로였다면 관절이 메우려 했을 거리 = 원인 확인값.
        private static void DrawGrab(JointGrabFit.Report g) {
            if (!g.Applied) {
                GUILayout.Label("  마지막 잡기: 기록 없음");
                return;
            }

            GUILayout.Label(
                $"  마지막 잡기 t {g.Time:0.00} {g.BoxName}   자동 계산 {(g.AutoConfigure ? "켜짐" : "꺼짐")}\n" +
                $"    원래 anchor ({g.AnchorBefore.x:0.000},{g.AnchorBefore.y:0.000}) connected ({g.ConnectedAnchorBefore.x:0.000},{g.ConnectedAnchorBefore.y:0.000})" +
                $"  → 끌어당길 거리 {g.AutoError:0.000}{(g.AutoError > 0.02f ? " ← 원인" : "")}\n" +
                $"    잡기 직전 상대 위치 ({g.CenterOffset.x:0.000},{g.CenterOffset.y:0.000})  콜라이더 거리 {g.Gap:0.000}" +
                $"  옮긴 목표 ({g.Shift.x:0.000},{g.Shift.y:0.000})\n" +
                $"    맞춘 anchor ({g.AnchorAfter.x:0.000},{g.AnchorAfter.y:0.000}) connected ({g.ConnectedAnchorAfter.x:0.000},{g.ConnectedAnchorAfter.y:0.000})");
        }

        private static string Or(string v) => string.IsNullOrEmpty(v) ? "-" : v;
    }
}
#endif
