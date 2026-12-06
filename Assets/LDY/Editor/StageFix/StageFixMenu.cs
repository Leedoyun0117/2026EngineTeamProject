using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LDY.StageFixTools {
    // 피드백 수정 메뉴. 모두 Dry Run(보고만) → Apply(적용) 순서. 씬은 저장하지 않으니 Apply 뒤 사용자가 저장한다.
    internal static class StageFixMenu {
        private const string Root = "LDY/Stage Fix/";

        [MenuItem(Root + "1-4 Bullet_CD (Dry Run)", priority = 0)]
        private static void BulletDry() => StageFixScenes.Print("Bullet_CD Dry Run", BulletPrefabTool.Run(false));

        [MenuItem(Root + "1-4 Bullet_CD (Apply)", priority = 1)]
        private static void BulletApply() {
            if (StageFixScenes.Confirm("Bullet_CD 적용", "팀원(Main) 프리팹 Bullet_CD를 고칩니다(트리거, speed 12, BulletSweeper).\n소유자 허락을 받았습니까?"))
                StageFixScenes.Print("Bullet_CD Apply", BulletPrefabTool.Run(true));
        }

        [MenuItem(Root + "1-4 Box Start (Dry Run)", priority = 20)]
        private static void BoxDry() => StageFixScenes.Print("1-4 Box Start Dry Run", BoxStartTool.Run(false));

        [MenuItem(Root + "1-4 Box Start (Apply)", priority = 21)]
        private static void BoxApply() => StageFixScenes.Print("1-4 Box Start Apply", BoxStartTool.Run(true));

        [MenuItem(Root + "1-4 AAA Permanent Stop (Dry Run)", priority = 22)]
        private static void PermanentStopDry() => StageFixScenes.Print("1-4 AAA Permanent Stop Dry Run", PermanentStopTool.Run(false));

        [MenuItem(Root + "1-4 AAA Permanent Stop (Apply)", priority = 23)]
        private static void PermanentStopApply() => StageFixScenes.Print("1-4 AAA Permanent Stop Apply", PermanentStopTool.Run(true));

        [MenuItem(Root + "1-5 Opacity Unmerge (Dry Run)", priority = 40)]
        private static void UnmergeDry() => StageFixScenes.Print("1-5 Opacity Unmerge Dry Run", OpacityUnmerger.RunScene(StageFixScenes.Stage15, false));

        [MenuItem(Root + "1-5 Opacity Unmerge (Apply)", priority = 41)]
        private static void UnmergeApply() {
            if (StageFixScenes.Confirm("1-5 투명화 합치기 취소", "합친 투명화 블록을 칸별 OpacityBlock으로 되돌립니다(씬은 저장하지 않음)."))
                StageFixScenes.Print("1-5 Opacity Unmerge Apply", OpacityUnmerger.RunScene(StageFixScenes.Stage15, true));
        }

        [MenuItem(Root + "Opacity Groups in Other Stages (Report)", priority = 42)]
        private static void OpacityReport() =>
            StageFixScenes.Print("다른 스테이지의 이어진 투명화 블록 (적용 안 함)", OpacityUnmerger.ReportOtherStages(StageFixScenes.Stage15));

        [MenuItem(Root + "1-5 Blank Art (Dry Run)", priority = 50)]
        private static void BlankDry() => StageFixScenes.Print("1-5 Blank Art Dry Run", BlankArtTool.Run(false));

        [MenuItem(Root + "1-5 Blank Art (Apply)", priority = 51)]
        private static void BlankApply() {
            if (StageFixScenes.Confirm("1-5 빈 그림 고치기", "프리팹 원본에는 그림이 있는데 씬에서 비워진 렌더러의 오버라이드를 되돌립니다(씬은 저장하지 않음)."))
                StageFixScenes.Print("1-5 Blank Art Apply", BlankArtTool.Run(true));
        }

        [MenuItem(Root + "1-5 Fill Blank Art (Dry Run)", priority = 54)]
        private static void FillDry() => StageFixScenes.Print("1-5 Fill Blank Art Dry Run", BlankArtFillTool.Run(false));

        [MenuItem(Root + "1-5 Fill Blank Art (Apply)", priority = 55)]
        private static void FillApply() {
            if (StageFixScenes.Confirm("1-5 흰 네모에 그림 넣기", "매칭이 확정된 항목만 열린 1-5 씬 인스턴스의 스프라이트를 바꿉니다(프리팹·.meta는 그대로, 씬은 저장하지 않음)."))
                StageFixScenes.Print("1-5 Fill Blank Art Apply", BlankArtFillTool.Run(true));
        }

        [MenuItem(Root + "1-5 LockSwitch Art (Dry Run)", priority = 52)]
        private static void LockArtDry() => StageFixScenes.Print("1-5 LockSwitch Art Dry Run", LockSwitchArtTool.Run(false));

        [MenuItem(Root + "1-5 LockSwitch Art (Apply)", priority = 53)]
        private static void LockArtApply() {
            if (StageFixScenes.Confirm("1-5 LockSwitch 그림 연결", "LockSwitch_LDY 프리팹 그림을 lockswitch_w1로 바꾸고 ObjectAnim 라이브러리를 다시 굽습니다(그림 PPU가 40이 아니면 그 파일의 PPU만 40으로 바꿈). 씬은 건드리지 않습니다."))
                StageFixScenes.Print("1-5 LockSwitch Art Apply", LockSwitchArtTool.Run(true));
        }

        [MenuItem(Root + "Spike Collider Shrink (Dry Run)", priority = 70)]
        private static void SpikeDry() => StageFixScenes.Print("Spike Collider Shrink Dry Run", SpikeColliderTool.Run(false));

        [MenuItem(Root + "Spike Collider Shrink (Apply)", priority = 71)]
        private static void SpikeApply() {
            if (StageFixScenes.Confirm("가시 콜라이더 줄이기", "tileset_stage1.png의 가시 4방향 스프라이트에 사용자 물리 모양을 넣습니다(이 타일을 쓰는 모든 스테이지에 적용, 이전 모양은 UserSettings에 백업, 씬은 건드리지 않음)."))
                StageFixScenes.Print("Spike Collider Shrink Apply", SpikeColliderTool.Run(true));
        }

        [MenuItem(Root + "Spike Collider Shrink (Revert)", priority = 72)]
        private static void SpikeRevert() {
            if (StageFixScenes.Confirm("가시 콜라이더 되돌리기", "백업한 이전 물리 모양으로 되돌립니다."))
                StageFixScenes.Print("Spike Collider Shrink Revert", SpikeColliderTool.Revert());
        }

        [MenuItem(Root + "1-5 Platform Range (Dry Run)", priority = 60)]
        private static void PlatformDry() => StageFixScenes.Print("1-5 Platform Range Dry Run", PlatformRangeTool.RunScene(StageFixScenes.Stage15, false));

        [MenuItem(Root + "1-5 Platform Range (Apply)", priority = 61)]
        private static void PlatformApply() {
            if (StageFixScenes.Confirm("1-5 발판 범위 적용", "1-5 씬의 움직이는 발판에 PlatformRangeLimiter를 붙이고 지형에서 계산한 범위를 넣습니다(씬은 저장하지 않음)."))
                StageFixScenes.Print("1-5 Platform Range Apply", PlatformRangeTool.RunScene(StageFixScenes.Stage15, true));
        }

        [MenuItem(Root + "3-5 Fix (Dry Run)", priority = 80)]
        private static void Stage35Dry() => StageFixScenes.Print("3-5 Fix Dry Run", Stage35GoalTool.Run(false));

        [MenuItem(Root + "3-5 Fix (Apply)", priority = 81)]
        private static void Stage35Apply() {
            if (StageFixScenes.Confirm("3-5 목표 트리거 옮기기", "열린 3-5 씬(Stage3-6_3-6)의 StageGoal 트리거를 목표 그림 자리로 옮깁니다(그림 위치는 그대로, 씬은 dirty만, 저장은 직접)."))
                StageFixScenes.Print("3-5 Fix Apply", Stage35GoalTool.Run(true));
        }

        [MenuItem(Root + "Platforms in Other Stages (Report)", priority = 62)]
        private static void PlatformReport() =>
            StageFixScenes.Print("다른 스테이지의 움직이는 발판 (적용 안 함)", PlatformRangeTool.ReportOtherStages(StageFixScenes.Stage15));
    }
}
