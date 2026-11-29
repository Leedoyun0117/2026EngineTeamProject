using NUnit.Framework;
using UnityEditor;

namespace LDY.Tests.Tiles {
    /// <summary>
    /// Stage2/3_Ground 룰타일: 규칙 i → tileset_stage{N}_i, 기본 스프라이트 → tileset_stage{N}_5.
    /// "LDY/Tiles/Create Stage Ground RuleTiles (2,3)" 실행 전에는 실패하는 것이 정상이다.
    /// </summary>
    public class StageGroundRuleTests {
        [TestCase(2)]
        [TestCase(3)]
        public void RulesUseMatchingSheetSprites_AndDefaultIsInner(int world) {
            string path = $"Assets/LDY/Tiles/Stage{world}/Stage{world}_Ground.asset";
            string prefix = $"tileset_stage{world}_";
            var tile = AssetDatabase.LoadMainAssetAtPath(path);
            Assert.IsNotNull(tile, "룰타일을 찾을 수 없음: " + path);
            var so = new SerializedObject(tile);

            var rules = so.FindProperty("m_TilingRules");
            Assert.AreEqual(16, rules.arraySize, "규칙 수");
            for (int i = 0; i < 16; i++) {
                var sprites = rules.GetArrayElementAtIndex(i).FindPropertyRelative("m_Sprites");
                Assert.AreEqual(1, sprites.arraySize, "규칙 " + i + " 스프라이트 수");
                var sprite = sprites.GetArrayElementAtIndex(0).objectReferenceValue;
                Assert.IsNotNull(sprite, "규칙 " + i + " 스프라이트가 None");
                Assert.AreEqual(prefix + i, sprite.name, "규칙 " + i);
            }

            var def = so.FindProperty("m_DefaultSprite").objectReferenceValue;
            Assert.IsNotNull(def, "기본 스프라이트가 None");
            Assert.AreEqual(prefix + "5", def.name, "기본 스프라이트");
        }
    }
}
