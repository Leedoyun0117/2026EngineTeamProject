using System.Collections.Generic;

namespace LDY.Flow.Core {
    // Imported 스테이지 씬 하나의 구성. 찾는 일은 에디터 쪽(StageScenePartsScanner)이 하고 여기서는 판정만 한다.
    public readonly struct StageSceneParts {
        public StageSceneParts(bool playerStart, bool player, int goals, string rootId, bool camera, bool hud,
            bool wallpaper) {
            PlayerStart = playerStart;
            Player = player;
            Goals = goals;
            RootId = rootId ?? "";
            Camera = camera;
            Hud = hud;
            Wallpaper = wallpaper;
        }

        public bool PlayerStart { get; }
        public bool Player { get; }
        public int Goals { get; }
        public string RootId { get; }
        public bool Camera { get; }
        public bool Hud { get; }
        public bool Wallpaper { get; }

        // 메뉴가 채울 수 있는 것(프리팹 하나 넣기). 위치를 정해야 하는 것은 채우지 않고 보고만 한다.
        public List<string> Fillable() {
            var parts = new List<string>();
            if (!Hud) parts.Add(Names.Hud);
            if (!Wallpaper) parts.Add(Names.Wallpaper);
            return parts;
        }

        // 손으로 고쳐야 하는 것. 비어 있으면 흐름에 필요한 것은 다 있다.
        public List<string> ManualFixes(string expectedId) {
            var parts = new List<string>();
            if (!PlayerStart) parts.Add("PlayerStart");
            if (!Player) parts.Add("Player");
            if (Goals < 1) parts.Add("StageGoal");
            if (RootId != expectedId) parts.Add(RootId == "" ? "StageRoot" : $"StageRoot id {RootId}≠{expectedId}");
            if (!Camera) parts.Add("Main Camera");
            return parts;
        }

        public static class Names {
            public const string Hud = "HUD";
            public const string Wallpaper = "Wallpaper";
        }
    }
}
