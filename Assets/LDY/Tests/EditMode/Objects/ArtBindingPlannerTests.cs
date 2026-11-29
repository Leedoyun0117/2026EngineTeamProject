using System.Collections.Generic;
using LDY.ObjectsCore;
using NUnit.Framework;

namespace LDY.Tests {
    public sealed class ArtBindingPlannerTests {
        private const string Hes = "Assets/HES/prefab/FakeBlock.prefab";
        private const string Ldy = "Assets/LDY/Prefabs/Stage1/Stage1_Gear.prefab";

        private static ArtBindingInput In(string path = Hes, bool renderer = true, bool target = true,
            CurrentSprite current = CurrentSprite.DefaultSquare, float ppu = 40f, bool approved = false, bool exists = false) =>
            new ArtBindingInput(path, renderer, target, current, ppu, approved, exists);

        [Test]
        public void TeamPrefab_NotApproved_CreatesVariant() {
            Assert.AreEqual(ArtAction.CreateVariant, ArtBindingPlanner.Decide(In()).Action);
        }

        [Test]
        public void TeamPrefab_Approved_ModifiesOriginal() {
            Assert.AreEqual(ArtAction.ModifyOriginal, ArtBindingPlanner.Decide(In(approved: true)).Action);
        }

        [Test]
        public void LdyPrefab_ModifiesOriginal() {
            Assert.AreEqual(ArtAction.ModifyOriginal, ArtBindingPlanner.Decide(In(path: Ldy)).Action);
        }

        [Test]
        public void MissingSprite_IsTreatedLikeDefault() {
            Assert.AreEqual(ArtAction.ModifyOriginal, ArtBindingPlanner.Decide(In(path: Ldy, current: CurrentSprite.Missing)).Action);
        }

        [Test]
        public void HumanChangedSprite_IsNotOverwritten() {
            var d = ArtBindingPlanner.Decide(In(approved: true, current: CurrentSprite.Other));
            Assert.AreEqual(ArtAction.Skip, d.Action);
            Assert.AreEqual(SkipReason.HumanChanged, d.Reason);
        }

        [Test]
        public void AlreadyTarget_Skips() {
            Assert.AreEqual(SkipReason.AlreadyBound, ArtBindingPlanner.Decide(In(current: CurrentSprite.SameAsTarget)).Reason);
        }

        [Test]
        public void ExistingVariant_Skips() {
            Assert.AreEqual(SkipReason.VariantExists, ArtBindingPlanner.Decide(In(exists: true)).Reason);
        }

        [Test]
        public void ExistingVariant_DoesNotBlockApprovedOriginal() {
            Assert.AreEqual(ArtAction.ModifyOriginal, ArtBindingPlanner.Decide(In(approved: true, exists: true)).Action);
        }

        [Test]
        public void PpuNot40_Skips() {
            Assert.AreEqual(SkipReason.PpuNotCell, ArtBindingPlanner.Decide(In(ppu: 100f)).Reason);
        }

        [Test]
        public void NoSpriteOrRenderer_Skips() {
            Assert.AreEqual(SkipReason.NoTargetSprite, ArtBindingPlanner.Decide(In(target: false)).Reason);
            Assert.AreEqual(SkipReason.NoRenderer, ArtBindingPlanner.Decide(In(renderer: false)).Reason);
        }

        [Test]
        public void VariantPath_UsesOriginalNameAndFolder() {
            Assert.AreEqual("Assets/LDY/Prefab/Variants/FakeBlock_LDY.prefab", ArtBindingPlanner.VariantPath(Hes));
        }

        [TestCase("Assets/HES/prefab/A.prefab", "HES")]
        [TestCase("Assets/LDY/Prefabs/B.prefab", "LDY")]
        [TestCase("Packages/x/y.png", "Package")]
        [TestCase(null, "-")]
        public void OwnerOf(string path, string owner) {
            Assert.AreEqual(owner, ArtBindingPlanner.OwnerOf(path));
        }

        [Test]
        public void ColliderFit_OnlyWhenColliderMatchedOldSprite() {
            Assert.IsTrue(ArtBindingPlanner.ShouldFitCollider(true, 1f, 1f, 1f, 1f));
            Assert.IsFalse(ArtBindingPlanner.ShouldFitCollider(true, 0.7f, 0.7f, 1f, 1f));
            Assert.IsFalse(ArtBindingPlanner.ShouldFitCollider(false, 1f, 1f, 1f, 1f));
        }

        [Test]
        public void RebindTarget_OnlyLdyScenesAndMappedPrefabs() {
            var map = new Dictionary<string, string> { { Hes, "Assets/LDY/Prefab/Variants/FakeBlock_LDY.prefab" } };
            Assert.AreEqual("Assets/LDY/Prefab/Variants/FakeBlock_LDY.prefab", ArtBindingPlanner.RebindTarget(Hes, map, true));
            Assert.IsNull(ArtBindingPlanner.RebindTarget(Hes, map, false));
            Assert.IsNull(ArtBindingPlanner.RebindTarget("Assets/HES/prefab/Other.prefab", map, true));
            Assert.IsNull(ArtBindingPlanner.RebindTarget(null, map, true));
        }
    }
}
