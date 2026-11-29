using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LDY.Tests.Tiles {
    /// <summary>
    /// Stage1_Ground 룰타일: 규칙 i → tileset_stage1_i, 기본 스프라이트 → tileset_stage1_5.
    /// "LDY/Tiles/Fix Stage1 Ground (Apply)" 실행 전에는 실패하는 것이 정상이다.
    /// </summary>
    public class Stage1GroundRuleTests {
        const string GroundPath = "Assets/LDY/Tiles/Stage1/Stage1_Ground.asset";

        [Test]
        public void RulesUseMatchingSheetSprites_AndDefaultIsInner() {
            var tile = AssetDatabase.LoadMainAssetAtPath(GroundPath);
            Assert.IsNotNull(tile, "룰타일을 찾을 수 없음: " + GroundPath);
            var so = new SerializedObject(tile);

            var rules = so.FindProperty("m_TilingRules");
            Assert.AreEqual(16, rules.arraySize, "규칙 수");
            for (int i = 0; i < 16; i++) {
                var sprites = rules.GetArrayElementAtIndex(i).FindPropertyRelative("m_Sprites");
                Assert.AreEqual(1, sprites.arraySize, "규칙 " + i + " 스프라이트 수");
                var sprite = sprites.GetArrayElementAtIndex(0).objectReferenceValue;
                Assert.IsNotNull(sprite, "규칙 " + i + " 스프라이트가 None");
                Assert.AreEqual("tileset_stage1_" + i, sprite.name, "규칙 " + i);
            }

            var def = so.FindProperty("m_DefaultSprite").objectReferenceValue;
            Assert.IsNotNull(def, "기본 스프라이트가 None");
            Assert.AreEqual("tileset_stage1_5", def.name, "기본 스프라이트");
        }
    }
}
