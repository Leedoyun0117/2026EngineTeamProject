using System.Collections.Generic;
using System.Linq;

namespace LDY.Flow.Core {
    // 탐색은 에디터(StageScenePartsScanner), 여기선 판정만
    // wallpaperWorlds = 씬의 Wallpaper별 월드 번호(0 = 모름)
    public readonly struct StageSceneParts {
        public StageSceneParts(bool playerStart, bool player, int goals, string rootId, bool camera, int huds,
            IReadOnlyList<int> wallpaperWorlds, bool patternFitScreen, bool cameraColorMatches) {
            PlayerStart = playerStart;
            Player = player;
            Goals = goals;
            RootId = rootId ?? "";
            Camera = camera;
            Huds = huds;
            WallpaperWorlds = wallpaperWorlds ?? new int[0];
            PatternFitScreen = patternFitScreen;
            CameraColorMatches = cameraColorMatches;
        }

        public bool PlayerStart { get; }
        public bool Player { get; }
        public int Goals { get; }
        public string RootId { get; }
        public bool Camera { get; }
        public int Huds { get; }
        public IReadOnlyList<int> WallpaperWorlds { get; }
        public bool PatternFitScreen { get; }
        public bool CameraColorMatches { get; }

        public bool WallpaperOk(int world) => WallpaperWorlds.Count == 1 && WallpaperWorlds[0] == world && PatternFitScreen;

        // 메뉴가 자동으로 채울 수 있는 것(프리팹 추가·교체, 값 하나 맞추기). 위치 결정이 필요한 건 보고만
        public List<string> Fillable(int world) {
            var parts = new List<string>();
            if (!WallpaperOk(world)) parts.Add(Names.Wallpaper);
            if (Huds == 0) parts.Add(Names.Hud);
            if (Camera && !CameraColorMatches) parts.Add(Names.CameraColor);
            return parts;
        }

        // 저장 전 검증. 비어 있어야 저장
        public List<string> Problems(int world) {
            var problems = new List<string>();
            if (WallpaperWorlds.Count != 1) problems.Add($"Wallpaper {WallpaperWorlds.Count}개");
            else if (WallpaperWorlds[0] != world) problems.Add($"Wallpaper World {WallpaperWorlds[0]}≠{world}");
            else if (!PatternFitScreen) problems.Add("바탕 띠 FitScreen 아님");
            if (Huds != 1) problems.Add($"HUD {Huds}개");
            if (!Camera) problems.Add("카메라 없음");
            else if (!CameraColorMatches) problems.Add("카메라 배경색 다름");
            return problems;
        }

        // 수동 수정 필요 항목. 비면 흐름에 필요한 건 다 있음
        public List<string> ManualFixes(string expectedId) {
            var parts = new List<string>();
            if (!PlayerStart) parts.Add("PlayerStart");
            if (!Player) parts.Add("Player");
            if (Goals < 1) parts.Add("StageGoal");
            if (RootId != expectedId) parts.Add(RootId == "" ? "StageRoot" : $"StageRoot id {RootId}≠{expectedId}");
            if (!Camera) parts.Add("Main Camera");
            if (Huds > 1) parts.Add($"HUD 중복 {Huds}개");
            return parts;
        }

        public string WallpaperText =>
            WallpaperWorlds.Count == 0 ? "X" : string.Join("/", WallpaperWorlds.Select(w => w == 0 ? "?" : "W" + w));

        public static class Names {
            public const string Hud = "HUD";
            public const string Wallpaper = "Wallpaper";
            public const string CameraColor = "CameraColor";
        }
    }
}
