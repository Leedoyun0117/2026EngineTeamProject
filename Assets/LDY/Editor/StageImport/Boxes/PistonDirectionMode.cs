using LDY.Piston;
using LDY.StageImport.Core;
using UnityEditor;

namespace LDY.StageImportEditor {
    /// <summary>
    /// 새로 놓는 피스톤의 방향 선택. Apply Map Pistons To Scene과 Convert Box Cluster To Piston이 함께 쓴다.
    /// Auto(기본): 머리 위가 천장이면 Down, 머리 아래가 바닥이고 위가 비어 있으면 Up, 둘 다 없으면 Down.
    /// Down/Up: 판단과 상관없이 그 방향(이번 실행의 모든 덩어리). 값은 에디터를 끄면 Auto로 돌아간다(SessionState).
    /// 이미 놓인 피스톤 하나의 방향은 LDY/Objects/Set Selected Piston Direction 메뉴로 바꾼다.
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

        // 자동 판단 결과와 현재 선택으로 방향을 정하고, 보고용 한 줄을 만든다.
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
