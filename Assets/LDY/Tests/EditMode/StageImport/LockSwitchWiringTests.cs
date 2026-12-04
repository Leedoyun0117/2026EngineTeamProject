using System.Collections.Generic;
using System.Linq;
using LDY.StageImport.Core;
using NUnit.Framework;

namespace LDY.Tests {
    // 1-5 스위치 연결 규칙: 스테이지 전용 교체, 회전 발판 고르기, 신호 블록 고정 연결.
    public sealed class LockSwitchWiringTests {
        private static SignalSource Source(int id, SignalSourceKind kind, float x, float y) =>
            new SignalSource(id, kind, kind + id.ToString(), x, y, null);

        // ---- 스테이지 전용 교체 ----

        [TestCase("1-5", "스위치", true)]
        [TestCase("1-5", " 스위치 ", true)]
        [TestCase("1-5", "레버", false)]
        [TestCase("2-3", "스위치", false)]
        [TestCase("1-4", "스위치", false)]
        [TestCase(null, "스위치", false)]
        public void OnlyStage1_5SwitchIsReplaced(string stage, string name, bool expected) {
            Assert.AreEqual(expected, StageObjectOverrides.TryGet(stage, name, out var key));
            if (expected) Assert.AreEqual(StageObjectOverrides.LockSwitchKey, key);
        }

        // ---- 회전 발판 고르기 ----

        [Test]
        public void Stage1_5_PicksPlatformAtPinnedSpot_EvenIfAnotherIsCloserToSwitch() {
            var platforms = new[] { new PlatformSpot(0, 27.5f, 4.5f), new PlatformSpot(1, 24.5f, 2.5f) };
            var id = LockSwitchLinkRules.Choose("1-5", 28.5f, 4.5f, platforms, out var reason);
            Assert.AreEqual(1, id);
            Assert.AreEqual("고정 연결", reason);
        }

        [Test]
        public void OtherStages_PickNearestPlatform() {
            var platforms = new[] { new PlatformSpot(0, 20f, 5f), new PlatformSpot(1, 6f, 5f) };
            Assert.AreEqual(1, LockSwitchLinkRules.Choose("2-1", 5f, 5f, platforms, out _));
        }

        [Test]
        public void NoPlatformOrTooFar_ReturnsNoLink() {
            Assert.AreEqual(-1, LockSwitchLinkRules.Choose("2-1", 0f, 0f, new PlatformSpot[0], out var none));
            StringAssert.Contains("발판", none);
            var far = new[] { new PlatformSpot(0, 100f, 0f) };
            Assert.AreEqual(-1, LockSwitchLinkRules.Choose("2-1", 0f, 0f, far, out var reason));
            StringAssert.Contains("멂", reason);
        }

        [Test]
        public void Stage1_5_HasPlatformPick() => Assert.IsTrue(LockSwitchLinkRules.HasPick("1-5"));
        // ---- 신호 블록 고정 연결(위치 기준) ----
        // 툴 칸 (x,y) → 씬 칸 (x, 19-y), 월드 중심 (x+0.5, 19-y+0.5). 스위치 (28,15) → (28.5,4.5), 버튼 (3,9) → (3.5,10.5).

        private static GridRect[] Cells(params (int x, int y)[] cells) => cells.Select(c => GridRect.Cell(new GridPoint(c.x, c.y))).ToArray();

        // 드래그 UI 앞 세 칸: 툴 (0,8)(1,8)(1,9) → 씬 칸 (0,11)(1,11)(1,10)
        private static readonly GridRect[] DragGroup = Cells((0, 11), (1, 11), (1, 10));

        // 자르기 UI 앞 세 칸: 툴 (17,8)(18,8)(17,9) → 씬 칸 (17,11)(18,11)(17,10)
        private static readonly GridRect[] CutGroup = Cells((17, 11), (18, 11), (17, 10));

        [Test]
        public void Stage1_5_DragGroup_IsPinnedToSwitch() {
            Assert.IsTrue(SignalFixedLinks.TryPin("1-5", DragGroup, out var pin));
            Assert.AreEqual(28.5f, pin.x, 0.001f);
            Assert.AreEqual(4.5f, pin.y, 0.001f);
        }

        [Test]
        public void Stage1_5_CutGroup_IsPinnedToButton() {
            Assert.IsTrue(SignalFixedLinks.TryPin("1-5", CutGroup, out var pin));
            Assert.AreEqual(3.5f, pin.x, 0.001f);
            Assert.AreEqual(10.5f, pin.y, 0.001f);
        }

        [Test]
        public void Pins_AreByPosition_NotByKindOrOtherStages() {
            // 같은 칸 모양이라도 다른 스테이지·다른 자리는 고정되지 않는다.
            Assert.IsFalse(SignalFixedLinks.TryPin("2-6", DragGroup, out _));
            Assert.IsFalse(SignalFixedLinks.TryPin(null, DragGroup, out _));
            Assert.IsFalse(SignalFixedLinks.TryPin("1-5", Cells((5, 5), (6, 5)), out _));
            Assert.IsFalse(SignalFixedLinks.TryPin("1-5", new GridRect[0], out _));
            // 한 칸만 덮어도(앵커 칸이 들어 있으면) 같은 묶음으로 본다.
            Assert.IsTrue(SignalFixedLinks.TryPin("1-5", Cells((17, 11)), out _));
            Assert.IsFalse(SignalFixedLinks.TryPin("1-5", Cells((18, 11), (17, 10)), out _));
        }

        [Test]
        public void PinnedRequest_UsesPinnedSourceAndIgnoresDistanceLimit() {
            var far = new[] { new GridRect(17, 40, 2, 2) };
            var sources = new[] { Source(0, SignalSourceKind.NormalButton, 3.5f, 41.5f), Source(1, SignalSourceKind.Switch, 28.5f, 4.5f) };
            var plain = SignalLinkRules.Assign(new[] { new SignalRequest("G", AreaFillKind.DisappearDoor, far) }, sources, new Dictionary<int, string>());
            Assert.AreEqual(SignalLinkStatus.NeedsUser, plain[0].Status, "pin 없이는 가장 가까운 버튼도 제한 밖");

            var pinned = SignalLinkRules.Assign(new[] { new SignalRequest("G", AreaFillKind.DisappearDoor, far, false, (28.5f, 4.5f)) },
                sources, new Dictionary<int, string>());
            Assert.AreEqual(1, pinned[0].Source.Id);
            Assert.AreEqual(SignalLinkStatus.Link, pinned[0].Status);
        }

        // 1-5 최종 짝: 스위치 → 드래그 UI 묶음, 버튼 → 자르기 UI 묶음. 가장 가까운 것(스위치↔자르기 약 11칸, 버튼↔드래그 약 3칸)과 달라도 고정이 이긴다.
        [Test]
        public void Stage1_5_Pairing_SwitchOpensDragGroup_ButtonOpensCutGroup() {
            var sources = new[] {
                Source(0, SignalSourceKind.NormalButton, 3.5f, 10.5f), // 상자 전용 버튼
                Source(1, SignalSourceKind.Switch, 28.5f, 4.5f)        // 스위치
            };
            Assert.IsTrue(SignalFixedLinks.TryPin("1-5", DragGroup, out var dragPin));
            Assert.IsTrue(SignalFixedLinks.TryPin("1-5", CutGroup, out var cutPin));
            var requests = new[] {
                new SignalRequest("Drag", AreaFillKind.DisappearDoor, DragGroup, false, dragPin),
                new SignalRequest("Cut", AreaFillKind.DisappearDoor, CutGroup, false, cutPin)
            };

            var plans = SignalLinkRules.Assign(requests, sources, new Dictionary<int, string>());
            var drag = plans.First(p => p.Request.Group == "Drag");
            var cut = plans.First(p => p.Request.Group == "Cut");
            Assert.AreEqual(1, drag.Source.Id, "드래그 UI 묶음 ← 스위치");
            Assert.AreEqual(0, cut.Source.Id, "자르기 UI 묶음 ← 버튼");
            Assert.AreEqual(SignalLinkStatus.Link, drag.Status);
            Assert.AreEqual(SignalLinkStatus.Link, cut.Status);
        }

        [Test]
        public void Stage1_5_HasNoRelayPick() => Assert.IsFalse(SignalRelayRules.ButtonPicks.ContainsKey("1-5"));

        [Test]
        public void NearestTo_PicksByPositionThenId() {
            var sources = new[] { Source(2, SignalSourceKind.Switch, 5f, 5f), Source(1, SignalSourceKind.Switch, 5f, 5f), Source(0, SignalSourceKind.NormalButton, 50f, 5f) };
            Assert.AreEqual(1, SignalFixedLinks.NearestTo((5f, 5f), sources).Id);
            Assert.IsNull(SignalFixedLinks.NearestTo((5f, 5f), new SignalSource[0]));
        }

        // ---- 1-5 버튼 교체 ----

        [TestCase("1-5", "버튼", true)]
        [TestCase("1-5", " 버튼 ", true)]
        [TestCase("1-5", "버튼 문", false)]
        [TestCase("1-5", "길게 누르기 버튼", false)]
        [TestCase("2-6", "버튼", false)]
        [TestCase("1-4", "버튼", false)]
        public void OnlyStage1_5ButtonBecomesBoxButton(string stage, string name, bool expected) {
            Assert.AreEqual(expected, StageObjectOverrides.TryGet(stage, name, out var key));
            if (expected) Assert.AreEqual(StageObjectOverrides.BoxButtonKey, key);
        }
    }
}
