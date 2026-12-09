using LDY.Piston;
using LDY.StageImport.Core;
using UnityEditor;

namespace LDY.StageImportEditor {
    /// <summary>
    /// 새 피스톤 방향 선택. Apply Map Pistons To Scene·Convert Box Cluster To Piston 공용
    /// Auto(기본): 머리 위가 천장이면 Down, 아래가 바닥이고 위가 비면 Up, 둘 다 아니면 Down
    /// Down/Up: 판단 무시하고 이번 실행 전체 덩어리에 강제. SessionState라 에디터 끄면 Auto로 리셋
    /// 이미 놓인 피스톤 하나만 바꿀 땐 LDY/Objects/Set Selected Piston Direction 사용
    /// </summary>
    public static class PistonDirectionMode {
        public enum Choice {
            Auto,
            Down,
            Up
        }

        private const string Key = "LDY.PistonDirectionMode";
        private const string Root = "LDY/Objects/New Piston Direction/";

        public static Choice Current => (Choice)SessionState.GetInt(Key, (int)Choice.Auto);

        [MenuItem(Root + "Auto (Ceiling → Down, Floor → Up)", priority = 90)]
        private static void SetAuto() => SessionState.SetInt(Key, (int)Choice.Auto);

        [MenuItem(Root + "Auto (Ceiling → Down, Floor → Up)", true)]
        private static bool CheckAuto() => Mark(Root + "Auto (Ceiling → Down, Floor → Up)", Choice.Auto);

        [MenuItem(Root + "Always Down", priority = 91)]
        private static void SetDown() => SessionState.SetInt(Key, (int)Choice.Down);

        [MenuItem(Root + "Always Down", true)]
        private static bool CheckDown() => Mark(Root + "Always Down", Choice.Down);

        [MenuItem(Root + "Always Up", priority = 92)]
        private static void SetUp() => SessionState.SetInt(Key, (int)Choice.Up);

        [MenuItem(Root + "Always Up", true)]
        private static bool CheckUp() => Mark(Root + "Always Up", Choice.Up);

        private static bool Mark(string path, Choice choice) {
            Menu.SetChecked(path, Current == choice);
            return true;
        }

        // 자동 판단 + 현재 선택으로 방향 결정, 보고용 한 줄 생성
        public static PistonDirection Decide(PistonMountGuess guess, out string line) {
            var auto = guess.FromFloor ? PistonDirection.Up : PistonDirection.Down;
            switch (Current) {
                case Choice.Down:
                    line = $"Down (선택: Always Down, 자동 판단은 {auto} — {guess.Reason})";
                    return PistonDirection.Down;
                case Choice.Up:
                    line = $"Up (선택: Always Up, 자동 판단은 {auto} — {guess.Reason})";
                    return PistonDirection.Up;
                default:
                    line = $"{auto} (자동: {guess.Reason})";
                    return auto;
            }
        }
    }
}
