using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LDY.KeyGuide;
using LDY.Pause.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.KeyGuideEditor {
    // 메뉴 LDY/Title/Key Guide Setup: 첫 실행 키 가이드가 읽는 에셋 두 개를 Resources에 만든다. 씬·프리팹은 건드리지 않는다.
    //   KeyGuideData (슬라이드 내용·문구)  KeyGuideSkin (화살표 그림 슬롯·기호·움직임 값)
    // 이미 있는 에셋은 덮어쓰지 않는다(인스펙터에서 고친 문구·끼운 그림 유지, GUID 유지).
    // 처음 만들 때의 슬라이드는 일시정지 메뉴 키 가이드 표(KeyGuideTable)에서 옮겨 온다. 그 뒤로는 에셋에서 고친다.
    public static class KeyGuideSetup {
        private const string Folder = "Assets/LDY/Resources/LDY/KeyGuide";
        private const string DataPath = "Assets/LDY/Resources/" + KeyGuideData.ResourcePath + ".asset";
        private const string SkinPath = "Assets/LDY/Resources/" + KeyGuideSkin.ResourcePath + ".asset";

        // 처음 만들 때 넣는 기본 문구(에셋을 만든 뒤에는 쓰지 않는다)
        private const string WindowTitle = "조작 가이드";
        private const string CloseCaption = "닫기(Enter)";
        private const string FirstRunHint = "←/→ 넘기기  ·  끝까지 보면 닫을 수 있어요";
        private const string FirstRunEndHint = "Enter / Space 로 닫기";
        private const string ReviewHint = "←/→ 넘기기  ·  ESC 닫기";
        private const string IntroTitle = "어서 오세요!";
        private const string IntroText = "게임에서 쓰는 키를 소개할게요.\n←/→ 방향키나 양옆의 ◀ ▶ 버튼으로 넘겨 보세요.\n" +
                                         "마지막 장까지 보면 닫을 수 있어요.\n나중에 설정.ini 창의 [조작 가이드]에서 다시 볼 수 있어요.";
        private const string TabTitleFormat = "{0} 조작";

        [MenuItem("LDY/Title/Key Guide Setup (Dry Run)", priority = 200)]
        public static void DryRun() => Run(false);

        [MenuItem("LDY/Title/Key Guide Setup (Apply)", priority = 201)]
        public static void Apply() => Run(true);

        [MenuItem("LDY/Title/Reset Key Guide Seen", priority = 202)]
        public static void ResetSeen() {
            var had = KeyGuideSeenStore.HasSeen;
            KeyGuideSeenStore.Reset();
            Debug.Log($"[KeyGuide] PlayerPrefs '{KeyGuideSeenStore.Key}' 지움 (이전: {(had ? "봤음" : "안 봄")}). " +
                      "다음 Play에서 선택 화면에 들어가면 다시 뜬다.");
        }

        private static void Run(bool apply) {
            var log = new StringBuilder();
            log.AppendLine(apply ? "[KeyGuide Setup] 적용" : "[KeyGuide Setup] 미리보기(바꾸지 않음)");

            var slides = DefaultSlides();
            var data = AssetDatabase.LoadAssetAtPath<KeyGuideData>(DataPath);
            if (data != null) {
                log.AppendLine($"  {DataPath}: 있음 → 그대로 둠 (슬라이드 {data.Count}장)");
            }
            else {
                log.AppendLine($"  {DataPath}: 없음 → 새로 만듦 (슬라이드 {slides.Count}장)");
                foreach (var slide in slides)
                    log.AppendLine($"    - {slide.title}  [{string.Join(", ", slide.keyLabels)}]");
            }

            var skin = AssetDatabase.LoadAssetAtPath<KeyGuideSkin>(SkinPath);
            log.AppendLine(skin != null
                ? $"  {SkinPath}: 있음 → 그대로 둠"
                : $"  {SkinPath}: 없음 → 새로 만듦 (화살표 그림 비어 있음 → 글자 ◀ ▶)");

            if (apply) {
                EnsureFolder(Folder);
                if (data == null) {
                    data = ScriptableObject.CreateInstance<KeyGuideData>();
                    data.windowTitle = WindowTitle;
                    data.closeCaption = CloseCaption;
                    data.firstRunHint = FirstRunHint;
                    data.firstRunEndHint = FirstRunEndHint;
                    data.reviewHint = ReviewHint;
                    data.slides = slides;
                    AssetDatabase.CreateAsset(data, DataPath);
                }

                if (skin == null) AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<KeyGuideSkin>(), SkinPath);
                AssetDatabase.SaveAssets();
                log.AppendLine("  완료. 씬/프리팹 변경 없음 (런타임에 자동 생성)");
            }

            Debug.Log(log.ToString());
        }

        // 소개 1장 + 키 가이드 표의 탭마다 1장(개발 키 제외)
        private static List<KeyGuideSlide> DefaultSlides() {
            var slides = new List<KeyGuideSlide> {
                new KeyGuideSlide { title = IntroTitle, description = IntroText, keyLabels = new List<string> { "←", "→" } }
            };

            var visible = KeyGuideFilter.Visible(KeyGuideTable.Entries, KeyGuideTable.ShowDeveloperKeys);
            for (var tab = 0; tab < KeyGuideTable.TabNames.Count; tab++) {
                var rows = visible.Where(entry => (int)entry.Tab == tab).ToList();
                if (rows.Count == 0) continue;
                slides.Add(new KeyGuideSlide {
                    title = string.Format(TabTitleFormat, KeyGuideTable.TabNames[tab]),
                    description = string.Join("\n", rows.Select(entry => $"{entry.Label}  -  {entry.Description}")),
                    keyLabels = rows.Select(entry => entry.Label).ToList()
                });
            }

            return slides;
        }

        private static void EnsureFolder(string path) {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
