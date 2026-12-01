using System.Text;
using LDY.TitlePlayer.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.Script.Editor {
    // 스테이지 PlayerMoveSettings 값을 TitlePlayerTuning으로 옮긴다.
    // 타이틀 발판은 현재 타이틀 점프 정점 기준이라, 옮긴 정점이 더 낮으면 점프 값은 두고 속도만 옮긴다.
    public static class TitleTuningSync {
        private const string Root = "LDY/Player/Sync Title Tuning From Stage/";
        private const string AltPlayer = "Assets/LDY/Prefab/AltPlayer.prefab";
        private const float ApexTolerance = 0.05f;

        [MenuItem(Root + "Dry Run")]
        private static void DryRun() => Run(false);

        [MenuItem(Root + "Apply")]
        private static void Apply() => Run(true);

        private static void Run(bool apply) {
            var settings = JJBMovementReader.LoadSettings(out var source);
            var stage = JJBMovementReader.Read(settings);
            if (!TryReadBody(out var baseGravity, out var mass)) return;

            var tuning = TitlePlayerAssembler.LoadOrCreateTuning(out var created);
            var current = tuning.Motor;
            var mapped = TuningMapping.FromStage(stage, baseGravity, mass, Time.fixedDeltaTime);
            var currentApex = TuningMapping.Apex(current, baseGravity, mass);
            var mappedApex = TuningMapping.Apex(mapped, baseGravity, mass);
            var jumpFits = mappedApex >= currentApex - ApexTolerance;
            var result = jumpFits ? mapped : TuningMapping.WithMoveSpeed(current, mapped.MoveSpeed);

            var log = new StringBuilder();
            log.AppendLine($"[TitlePlayer] {(apply ? "Apply" : "Dry Run")}: {source} → {TitlePlayerAssembler.TuningPath}{(created ? " (새로 만듦)" : "")}");
            log.AppendLine($"  스테이지: 속도 {stage.MaxSpeed:0.##}, 점프 속도 {stage.JumpVelocity:0.##}, 상승 중력 {stage.RiseGravity:0.##}, 정점 {stage.TimeToApex:0.###}초");
            log.AppendLine($"  타이틀 몸체: 기본 중력 {baseGravity:0.##}, 질량 {mass:0.##} ({AltPlayer})");
            log.AppendLine($"  현재: {Describe(current)} → 정점 {currentApex:0.##}칸");
            log.AppendLine($"  변환: {Describe(mapped)} → 정점 {mappedApex:0.##}칸");
            log.AppendLine(jumpFits
                ? "  적용: 전체"
                : $"  적용: 속도만. 변환 정점 {mappedApex:0.##} < 현재 {currentApex:0.##}라 타이틀 발판에 못 오를 수 있어 점프 값은 유지");
            log.AppendLine("  타이틀 모터에 없는 항목(옮기지 않음): 가속·감속 시간, 공중 가속 배율, 하강 중력 배율, 최고점 중력 약화, 최대 낙하 속도, 코요테, 점프 버퍼, 일찍 뗄 때 ×배율(타이틀은 0으로 자름)");

            if (apply) {
                tuning.ApplyMotor(result);
                EditorUtility.SetDirty(tuning);
                AssetDatabase.SaveAssets();
                log.AppendLine($"  후: {tuning.Describe()}");
            }

            Debug.Log(log.ToString());
        }

        private static bool TryReadBody(out float baseGravity, out float mass) {
            baseGravity = 0f;
            mass = 0f;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AltPlayer);
            if (prefab == null || !prefab.TryGetComponent<Rigidbody2D>(out var body)) {
                Debug.LogWarning($"[TitlePlayer] {AltPlayer}의 Rigidbody2D를 읽을 수 없음");
                return false;
            }

            baseGravity = Mathf.Abs(Physics2D.gravity.y) * body.gravityScale;
            mass = body.mass;
            return true;
        }

        private static string Describe(MotorTuning m) =>
            $"move {m.MoveSpeed:0.##}, jump {m.JumpSpeed:0.##}, hold {m.MaxJumpHoldTime:0.###}, extraGravity {m.ExtraGravity:0.##}, delay {m.GravityDelay:0.###}";
    }
}
