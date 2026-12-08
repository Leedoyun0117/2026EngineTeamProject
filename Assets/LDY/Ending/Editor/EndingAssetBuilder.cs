using System.Collections.Generic;
using System.IO;
using LDY.Ending;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace LDY.EndingEditor {
    // Resources/LDY/Ending에 EndingSettings·EndingScript 생성. 기존 에셋은 빈 칸만(수정값 보존)
    // 아래 문구는 빈 칸 초기값 용도. 이후 수정은 에셋에서(런타임 코드엔 문구 없음)
    internal static class EndingAssetBuilder {
        private const string Folder = "Assets/LDY/Ending/Resources/LDY/Ending";
        private const string SettingsPath = Folder + "/EndingSettings.asset";
        private const string ScriptPath = Folder + "/EndingScript.asset";

        // 팀 크레딧(kealean 소유, 읽기 전용). 다른 어셈블리 타입이라 ScriptableObject로 연결
        private const string CreditDataPath = "Assets/LDY/Data/CreditData.asset";
        private const string TitleFontPath = "Assets/LDY/Fonts/Galmuri11 Pixel.asset";

        private const string SeedWindowTitle = "Credits.txt";
        private const string SeedCreditsTitle = "Cursor";
        private const string SeedThanks = "Thank you for playing";
        private const string SeedSkipHint = "Space · Enter · 클릭 길게 눌러 건너뛰기";
        private const string SeedMusicRole = "배경음악";

        private static readonly string[] SeedMusicLines = {
            "Music by David KBD - Pixel Paradise Grooves",
            "https://davidkbd.itch.io/pixel-paradise-grooves-summer-chiptune-music-pack",
            "CC BY 4.0 https://creativecommons.org/licenses/by/4.0/"
        };

        public static void Run() {
            var report = new List<string>();
            EnsureFolder(Folder);

            var script = LoadOrCreate<EndingScript>(ScriptPath, report);
            Fill(ref script.windowTitle, SeedWindowTitle, "windowTitle", report);
            Fill(ref script.creditsTitle, SeedCreditsTitle, "creditsTitle", report);
            Fill(ref script.thanksLine, SeedThanks, "thanksLine", report);
            Fill(ref script.skipHint, SeedSkipHint, "skipHint", report);
            if (script.extraCredits == null) script.extraCredits = new List<ExtraCredit>();
            if (script.extraCredits.Count == 0) {
                script.extraCredits.Add(new ExtraCredit { role = SeedMusicRole, lines = (string[])SeedMusicLines.Clone() });
                report.Add("script.extraCredits ← \"" + SeedMusicRole + "\" " + SeedMusicLines.Length + "줄");
            }

            EditorUtility.SetDirty(script);

            var settings = LoadOrCreate<EndingSettings>(SettingsPath, report);
            if (settings.script == null) {
                settings.script = script;
                report.Add("settings.script ← EndingScript");
            }

            if (settings.creditData == null) {
                settings.creditData = AssetDatabase.LoadAssetAtPath<ScriptableObject>(CreditDataPath);
                report.Add("settings.creditData ← " + Describe(settings.creditData));
            }

            if (settings.titleFont == null) {
                settings.titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleFontPath);
                report.Add("settings.titleFont ← " + Describe(settings.titleFont));
            }

            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            if (report.Count == 0) report.Add("바꿀 것 없음(모든 칸이 이미 채워져 있음)");
            Debug.Log("[Credits] Create Ending Assets\n- " + string.Join("\n- ", report) + "\n위치: " + Folder, settings);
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
