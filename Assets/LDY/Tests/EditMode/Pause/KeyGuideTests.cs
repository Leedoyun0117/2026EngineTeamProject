using System.Linq;
using LDY.Pause.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class KeyGuideTests {
        private static KeyGuideModel Model() => new KeyGuideModel(KeyGuideTable.Entries);

        [Test]
        public void EveryTableKeyHasACellInThePicture() {
            foreach (var entry in KeyGuideTable.Entries)
                foreach (var key in entry.Keys)
                    Assert.IsTrue(KeyPicture.Has(key), $"{entry.Label}의 {key} 칸이 키보드 그림에 없다");
        }

        [Test]
        public void EveryTabHasRows() {
            var model = Model();
            for (var i = 0; i < KeyGuideTable.TabNames.Count; i++) {
                model.SetTab((KeyTab)i);
                Assert.Greater(model.Rows.Count, 0, KeyGuideTable.TabNames[i]);
            }
        }

        [Test]
        public void TabNamesMatchTabEnum() =>
            Assert.AreEqual(System.Enum.GetValues(typeof(KeyTab)).Length, KeyGuideTable.TabNames.Count);

        [Test]
        public void ListedKeysAreTheOnesTheSpecAsksFor() {
            var labels = KeyGuideTable.Entries.Select(e => e.Label).ToArray();
            foreach (var expected in new[] { "Space", "C", "R", "Q", "E", "F", "Tab", "Alt", "Esc" })
                Assert.Contains(expected, labels);
        }

        [Test]
        public void KeysAreNotListedTwice() {
            var all = KeyGuideTable.Entries.SelectMany(e => e.Keys).ToArray();
            Assert.AreEqual(all.Length, all.Distinct().Count());
        }

        [Test]
        public void TabMovesWrap() {
            var model = Model();
            Assert.AreEqual(KeyTab.General, model.Tab);
            Assert.IsTrue(model.MoveTab(-1));
            Assert.AreEqual(KeyTab.Other, model.Tab);
            Assert.IsTrue(model.MoveTab(1));
            Assert.AreEqual(KeyTab.General, model.Tab);
            Assert.IsTrue(model.MoveTab(1));
            Assert.AreEqual(KeyTab.Ability, model.Tab);
        }

        [Test]
        public void TabChangeResetsFocusToFirstRow() {
            var model = Model();
            model.MoveFocus(1);
            model.MoveFocus(1);
            model.MoveTab(1);
            Assert.AreEqual(0, model.Focus);
            Assert.AreEqual(model.Rows[0], model.SelectedEntry);
        }

        [Test]
        public void FocusWalksRowsThenBackThenWraps() {
            var model = Model();
            var rows = model.Rows.Count;
            for (var i = 0; i < rows; i++) {
                Assert.IsFalse(model.BackFocused);
                model.MoveFocus(1);
            }

            Assert.IsTrue(model.BackFocused);
            Assert.IsNull(model.SelectedEntry);
            model.MoveFocus(1);
            Assert.AreEqual(0, model.Focus);
            model.MoveFocus(-1);
            Assert.IsTrue(model.BackFocused);
        }

        [Test]
        public void TabKeysAreOnlyThisTabsKeys() {
            var model = Model();
            var keys = model.TabKeys();
            Assert.IsTrue(keys.Contains("A"));
            Assert.IsFalse(keys.Contains("C"));
            model.MoveTab(1);
            keys = model.TabKeys();
            Assert.IsTrue(keys.Contains("C"));
            Assert.IsFalse(keys.Contains("A"));
        }

        [Test]
        public void SelectedKeyFollowsFocus() {
            var model = Model();
            Assert.IsTrue(model.IsSelectedKey("A"));
            Assert.IsTrue(model.IsSelectedKey("D"));
            Assert.IsFalse(model.IsSelectedKey("Space"));
            model.MoveFocus(1);
            Assert.IsTrue(model.IsSelectedKey("Space"));
            model.SetFocus(model.Rows.Count);
            Assert.IsFalse(model.IsSelectedKey("Space"));
        }

        [Test]
        public void MouseLightsOnlyForAltRow() {
            var model = Model();
            model.SetTab(KeyTab.Other);
            Assert.IsTrue(model.TabUsesMouse());
            Assert.IsTrue(model.MouseLit); // 기타 탭 첫 줄이 Alt
            model.MoveFocus(1);
            Assert.IsFalse(model.MouseLit);
            model.SetTab(KeyTab.General);
            Assert.IsFalse(model.TabUsesMouse());
        }

        [Test]
        public void EmptyTableStillWorks() {
            var model = new KeyGuideModel(new KeyEntry[0]);
            Assert.AreEqual(0, model.Rows.Count);
            Assert.IsTrue(model.BackFocused);
            Assert.IsFalse(model.MoveTab(0));
        }

        [Test]
        public void WrapCursorHandlesEmptyAndClamps() {
            var cursor = new WrapCursor(0);
            Assert.IsFalse(cursor.Move(1));
            cursor.Resize(3);
            cursor.Set(9);
            Assert.AreEqual(2, cursor.Index);
            cursor.Resize(2);
            Assert.AreEqual(1, cursor.Index);
        }

        [Test]
        public void DeveloperKeysAreHiddenFromTheGeneralGuide() {
            var visible = KeyGuideFilter.Visible(KeyGuideTable.Entries, false);
            Assert.IsFalse(visible.Any(e => e.Developer));
            Assert.IsFalse(visible.Any(e => e.Keys.Contains("F4")));
            Assert.Less(visible.Count, KeyGuideTable.Entries.Count);
        }

        [Test]
        public void DeveloperKeysShowWhenAsked() {
            var shown = KeyGuideFilter.Visible(KeyGuideTable.Entries, true);
            Assert.AreEqual(KeyGuideTable.Entries.Count, shown.Count);
            Assert.IsTrue(shown.Any(e => e.Keys.Contains("F4")));
        }

        [Test]
        public void ShippedGuideShowsNoDeveloperKeys() {
            Assert.IsFalse(KeyGuideTable.ShowDeveloperKeys);
            var model = new KeyGuideModel(KeyGuideFilter.Visible(KeyGuideTable.Entries, KeyGuideTable.ShowDeveloperKeys));
            model.SetTab(KeyTab.Other);
            Assert.IsFalse(model.Rows.Any(r => r.Developer));
        }

        [Test]
        public void HiddenDeveloperKeyAlsoLeavesThePicture() {
            Assert.IsFalse(KeyGuideFilter.VisibleCells(KeyPicture.Cells, false).Any(c => c.Id == "F4"));
            Assert.IsTrue(KeyGuideFilter.VisibleCells(KeyPicture.Cells, true).Any(c => c.Id == "F4"));
        }

        [Test]
        public void EveryVisibleEntryStillHasItsCellInTheVisiblePicture() {
            var cells = KeyGuideFilter.VisibleCells(KeyPicture.Cells, false);
            foreach (var entry in KeyGuideFilter.Visible(KeyGuideTable.Entries, false))
                foreach (var key in entry.Keys)
                    Assert.IsTrue(cells.Any(c => c.Id == key), key);
        }
    }
}
