using LDY.Hud.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public sealed class HighlightMaterialRulesTests {
        private const string Lit = "Sprite-Lit-Default";
        private const string LitShader = "Universal Render Pipeline/2D/Sprite-Lit-Default";
        private const string Outline = "SquareOutLine_HTY";
        private const string OutlineShader = "Shader Graphs/SquareOutLineShader_HTY";
        private const string Origin = "Sprite-Default";
        private const string OriginShader = "Sprites/Default";

        private static HighlightMaterialKind Classify(string name, string shader) =>
            HighlightMaterialRules.Classify(name, shader, Outline, OutlineShader, Origin, OriginShader);

        [TestCase("Foo", "Foo")]
        [TestCase("Foo (Instance)", "Foo")]
        [TestCase("Foo (Instance) (Instance)", "Foo")]
        [TestCase("", "")]
        [TestCase(null, "")]
        public void BaseNameStripsInstanceSuffix(string name, string expected) =>
            Assert.AreEqual(expected, HighlightMaterialRules.BaseName(name));

        [Test]
        public void InstanceCopyOfHighlightIsHighlight() =>
            Assert.AreEqual(HighlightMaterialKind.Highlight, Classify(Outline + " (Instance)", OutlineShader));

        [Test]
        public void RenamedCopyWithHighlightShaderIsHighlight() =>
            Assert.AreEqual(HighlightMaterialKind.Highlight, Classify("Other", OutlineShader));

        [Test]
        public void SameShaderAsOriginIsNotHighlight() =>
            Assert.AreEqual(HighlightMaterialKind.Other,
                HighlightMaterialRules.Classify("Other", OriginShader, Outline, OriginShader, Origin, OriginShader));

        [Test]
        public void OriginInstanceIsDefault() =>
            Assert.AreEqual(HighlightMaterialKind.Default, Classify(Origin + " (Instance)", OriginShader));

        [Test]
        public void LitIsOther() => Assert.AreEqual(HighlightMaterialKind.Other, Classify(Lit, LitShader));

        [Test]
        public void MissingNameIsOther() => Assert.AreEqual(HighlightMaterialKind.Other, Classify(null, null));

        [TestCase(HighlightMaterialKind.Highlight, true, true)]
        [TestCase(HighlightMaterialKind.Default, true, true)]
        [TestCase(HighlightMaterialKind.Other, true, false)]
        [TestCase(HighlightMaterialKind.Highlight, false, false)]
        public void NeedsRepairOnlyWhileHidden(HighlightMaterialKind kind, bool hidden, bool expected) =>
            Assert.AreEqual(expected, HighlightMaterialRules.NeedsRepair(kind, hidden));

        [Test]
        public void SelectedTargetNeverBlinks() {
            for (var t = 0f; t < 1.6f; t += 0.1f)
                Assert.AreEqual(1f, CuePulse.For(true, CuePulse.Brightness(t, 0.8f, 0.55f)));
        }

        [Test]
        public void UnselectedTargetsKeepBlinking() {
            var dim = CuePulse.Brightness(0.4f, 0.8f, 0.55f);
            Assert.AreEqual(dim, CuePulse.For(false, dim), 1e-6f);
            Assert.Less(CuePulse.For(false, dim), 1f);
        }

        [Test]
        public void LedgerKeepsFirstOriginalOnly() {
            var ledger = new OriginalMaterialLedger<object, string>();
            var key = new object();
            Assert.IsTrue(ledger.Remember(key, Lit, HighlightMaterialKind.Other));
            Assert.IsFalse(ledger.Remember(key, "later", HighlightMaterialKind.Other));
            Assert.IsTrue(ledger.TryGet(key, out var found));
            Assert.AreEqual(Lit, found);
        }

        [Test]
        public void LedgerIgnoresHighlightAndDefault() {
            var ledger = new OriginalMaterialLedger<object, string>();
            var key = new object();
            Assert.IsFalse(ledger.Remember(key, Outline, HighlightMaterialKind.Highlight));
            Assert.IsFalse(ledger.Remember(key, Origin, HighlightMaterialKind.Default));
            Assert.IsFalse(ledger.TryGet(key, out _));
        }

        [Test]
        public void LedgerIgnoresNulls() {
            var ledger = new OriginalMaterialLedger<object, string>();
            Assert.IsFalse(ledger.Remember(null, Lit, HighlightMaterialKind.Other));
            Assert.IsFalse(ledger.Remember(new object(), null, HighlightMaterialKind.Other));
            Assert.AreEqual(0, ledger.Count);
        }

        [Test]
        public void LedgerPrunesDeadKeys() {
            var ledger = new OriginalMaterialLedger<object, string>();
            var alive = new object();
            var dead = new object();
            ledger.Remember(alive, Lit, HighlightMaterialKind.Other);
            ledger.Remember(dead, Lit, HighlightMaterialKind.Other);
            ledger.Prune(key => ReferenceEquals(key, dead));
            Assert.AreEqual(1, ledger.Count);
            Assert.IsTrue(ledger.TryGet(alive, out _));
        }
    }
}
