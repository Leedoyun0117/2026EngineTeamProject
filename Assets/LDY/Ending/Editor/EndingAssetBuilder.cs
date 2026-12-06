using System.Collections.Generic;
using System.IO;
using System.Linq;
using LDY.Ending;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace LDY.EndingEditor {
    // Resources/LDY/Ending 아래에 EndingSettings · EndingScript를 만든다. 이미 있으면 비어 있는 칸만 채운다(고친 문구는 덮어쓰지 않는다).
    // 아래 문구는 처음 만들 때 한 번 넣는 기본값이다. 이후 문구는 에셋에서 고친다(런타임 코드에는 문구가 없다).
    internal static class EndingAssetBuilder {
        private const string Folder = "Assets/LDY/Ending/Resources/LDY/Ending";
        private const string SettingsPath = Folder + "/EndingSettings.asset";
        private const string ScriptPath = Folder + "/EndingScript.asset";

        // 기존 목표 아이콘(goal_music_file.aseprite의 스프라이트, Stage1_GoalMusicFile 프리팹이 쓰는 것)
        private const string GoalSpriteGuid = "13c181da9faa2d346b16c8f9eb51e06a";
        private const long GoalSpriteLocalId = 8425158979803203299;
        private const string LineFontPath = "Assets/LDY/Fonts/Galmuri11 Pixel.asset";
        private const string CharacterFile = "player_anim_cursor.aseprite";

        private const string SeedWindowTitle = "Cursor.exe";
        private const string SeedRestoring = "복원 중…";
        private const string SeedLine1 = "커서는 늘 누군가의 손끝을 기다렸다.";
        private const string SeedLine2 = "이제 커서가 스스로 움직인다.";
        private const string SeedLine3 = "이제 네가 나를 움직여.";
        private const string SeedSkipHint = "Space · Enter · 클릭 길게 눌러 건너뛰기";

        public static void Run() {
            var report = new List<string>();
            EnsureFolder(Folder);

            var script = LoadOrCreate<EndingScript>(ScriptPath, report);
            Fill(ref script.windowTitle, SeedWindowTitle, "windowTitle", report);
            Fill(ref script.restoringCaption, SeedRestoring, "restoringCaption", report);
            Fill(ref script.line1, SeedLine1, "line1", report);
            Fill(ref script.line2, SeedLine2, "line2", report);
            Fill(ref script.line3, SeedLine3, "line3", report);
            Fill(ref script.skipHint, SeedSkipHint, "skipHint", report);
            EditorUtility.SetDirty(script);

            var settings = LoadOrCreate<EndingSettings>(SettingsPath, report);
            if (settings.script == null) {
                settings.script = script;
                report.Add("settings.script ← EndingScript");
            }

            if (settings.fileIcon == null) {
                settings.fileIcon = GoalSprite();
                report.Add("settings.fileIcon ← " + Describe(settings.fileIcon));
            }

            if (settings.lineFont == null) {
                settings.lineFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LineFontPath);
                report.Add("settings.lineFont ← " + Describe(settings.lineFont));
            }

            if (settings.fallbackCharacter == null) {
                settings.fallbackCharacter = CharacterSprite(report);
                report.Add("settings.fallbackCharacter ← " + Describe(settings.fallbackCharacter));
            }

            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            if (report.Count == 0) report.Add("바꿀 것 없음(모든 칸이 이미 채워져 있음)");
            Debug.Log("[Ending] Create Ending Assets\n- " + string.Join("\n- ", report) + "\n위치: " + Folder, settings);
            Selection.activeObject = settings;
        }

        private static T LoadOrCreate<T>(string path, List<string> report) where T : ScriptableObject {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            report.Add("새로 만듦: " + path);
            return asset;
        }

        private static void Fill(ref string field, string seed, string name, List<string> report) {
            if (!string.IsNullOrEmpty(field)) return;
            field = seed;
            report.Add("script." + name + " ← \"" + seed + "\"");
        }

        private static Sprite GoalSprite() {
            var path = AssetDatabase.GUIDToAssetPath(GoalSpriteGuid);
            if (string.IsNullOrEmpty(path)) return null;
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToList();
            foreach (var sprite in sprites)
                if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out _, out long id) && id == GoalSpriteLocalId)
                    return sprite;
            return sprites.OrderBy(s => s.name).FirstOrDefault();
        }

        // 플레이어 그림 파일에서 첫 프레임(이름이 _0으로 끝나는 것, 없으면 이름순 첫 번째)
        private static Sprite CharacterSprite(List<string> report) {
            var found = AssetDatabase.FindAssets(Path.GetFileNameWithoutExtension(CharacterFile))
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => Path.GetFileName(p) == CharacterFile)
                .Distinct()
                .ToList();
            if (found.Count != 1) {
                report.Add(CharacterFile + " 을 하나로 특정하지 못함(" + found.Count + "개). fallbackCharacter는 손으로 지정");
                return null;
            }

            var sprites = AssetDatabase.LoadAllAssetsAtPath(found[0]).OfType<Sprite>().OrderBy(s => s.name).ToList();
            return sprites.FirstOrDefault(s => s.name.EndsWith("_0")) ?? sprites.FirstOrDefault();
        }

        private static void EnsureFolder(string path) {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static string Describe(Object asset) =>
            asset != null ? asset.name + " (" + AssetDatabase.GetAssetPath(asset) + ")" : "못 찾음(손으로 지정)";
    }
}
