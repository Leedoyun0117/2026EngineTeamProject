using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LDY.Flow;
using LDY.Flow.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.Tests.Flow {
    // 실제 카탈로그·Build Settings·스테이지 씬으로 시연 흐름 연결을 확인한다. 씬은 잠깐 추가로 열고 저장 없이 닫는다.
    // 실패 메시지에 고칠 곳이 적힌다. Build Settings는 LDY/Flow/Sync Build Settings (Apply)로 맞춘다.
    public class StageLinkAssetTests {
        private const string CatalogPath = "Assets/LDY/Data/Flow/StageCatalog.asset";

        private static StageCatalog LoadCatalog() {
            var catalog = AssetDatabase.LoadAssetAtPath<StageCatalog>(CatalogPath);
            if (catalog == null) Assert.Inconclusive(CatalogPath + " 없음");
            return catalog;
        }

        private static List<StageEntry> Shown(StageCatalog catalog) =>
            catalog.Entries.Where(e => e.IsReady && !e.IsHidden).ToList();

        private static void AssertNoProblems(List<string> problems) =>
            Assert.IsEmpty(problems, string.Join("\n", problems));

        [Test]
        public void ShownStagesAreInBuildSettings() {
            var build = new HashSet<string>(EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path));
            var shown = Shown(LoadCatalog()).Select(e => (e.id, e.scenePath));

            AssertNoProblems(StageLinkAudit.MissingFromBuild(shown, build));
        }

        [Test]
        public void TitleAndSelectAreInBuildSettings() {
            var settings = Resources.Load<FlowSettings>(FlowSettings.ResourcePath);
            if (settings == null) Assert.Inconclusive("Resources/" + FlowSettings.ResourcePath + " 없음");
            var build = new HashSet<string>(EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path));

            AssertNoProblems(StageLinkAudit.MissingFromBuild(
                new[] { ("타이틀", settings.titleScenePath), ("선택 화면", settings.selectScenePath) }, build));
        }

        [Test]
        public void UnlockChainHasNoBreaks() {
            AssertNoProblems(StageLinkAudit.ChainBreaks(LoadCatalog().Slots()));
        }

        // 흐름의 모든 스테이지는 씬 하나 = 스테이지 하나(Imported 씬)이고, StageRoot id가 카탈로그 id와 같으며
        // Start(PlayerStart + Player)와 Goal(StageGoal)이 있다. 하위 루트(JJBLevel) 방식은 흐름에서 쓰지 않는다.
        [Test]
        public void AllFlowStagesAreSingleScenesWithStartAndGoal() {
            var shown = Shown(LoadCatalog());
            var subRoots = shown.Where(e => e.UsesSubRoot).Select(e => $"{e.id}: 하위 루트 {e.subRootName} 사용 (Sync Stage Catalog (Apply) 필요)");
            var facts = new List<StageSceneFacts>();
            foreach (var entry in shown.Where(e => !e.UsesSubRoot))
                WithScene(entry.scenePath, scene => facts.Add(SingleSceneFacts(entry, scene)));

            AssertNoProblems(subRoots.Concat(StageLinkAudit.MissingMarkers(facts)).ToList());
        }

        // 기존 진행도(1-1~1-5 클리어)가 같은 id로 읽히려면 1월드 Normal 항목 id가 기획 id 그대로여야 한다.
        [Test]
        public void WorldOneIdsMatchPlan() {
            var catalog = LoadCatalog();
            foreach (var number in new[] { 1, 2, 3, 4, 5 }) {
                var id = StageNaming.Id(1, number);
                var entry = catalog.Find(id);
                Assert.IsNotNull(entry, id);
                Assert.AreEqual(1, entry.world, id);
                Assert.AreEqual(number, entry.number, id);
            }
        }

        // StageRoot id(씬)가 카탈로그 id와 같아야 클리어가 같은 id로 기록된다.
        private static StageSceneFacts SingleSceneFacts(StageEntry entry, Scene scene) {
            var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Select(t => t.gameObject).ToList();
            var hasRoot = all.Select(go => go.GetComponent<StageRoot>()).Any(r => r != null && r.StageId == entry.id);
            var goals = all.Count(go => go.GetComponent<StageGoal>() != null);
            var hasStart = all.Any(go => go.name == "PlayerStart") && all.Any(go => go.CompareTag(PlayerMatch.DefaultTag));
            return new StageSceneFacts(entry.id, hasRoot, goals, hasStart);
        }

        private static void WithScene(string path, Action<Scene> read) {
            if (Application.isPlaying) Assert.Inconclusive("플레이 중에는 씬을 열지 않는다");
            if (!File.Exists(path)) Assert.Fail("씬 파일 없음 " + path);
            var scene = SceneManager.GetSceneByPath(path);
            var openedHere = !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try {
                read(scene);
            }
            finally {
                if (openedHere) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
