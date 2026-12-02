using System.Collections.Generic;
using System.Linq;
using LDY.StageImport.Core;
using NUnit.Framework;

namespace LDY.Tests {
    // 좌표는 12-02 Imported 씬에서 읽은 값(버튼·스위치 위치, 영역 사각형).
    public sealed class SignalLinkRulesTests {
        private static GridRect R(int x, int y, int w, int h) => new GridRect(x, y, w, h);

        private static SignalSource S(int id, SignalSourceKind kind, float x, float y, params string[] linked) =>
            new SignalSource(id, kind, kind.ToString(), x, y, linked);

        private static List<SignalLinkPlan> Assign(SignalRequest[] requests, SignalSource[] sources) =>
            SignalLinkRules.Assign(requests, sources, new Dictionary<int, string>());

        [Test]
        public void Distance_ZeroInside_EdgeOutside() {
            Assert.AreEqual(0f, SignalLinkRules.Distance(12.5f, 10.5f, new[] { R(12, 10, 1, 1) }), 1e-5f);
            Assert.AreEqual(9f, SignalLinkRules.Distance(12.5f, 1f, new[] { R(12, 10, 1, 1), R(12, 11, 2, 1) }), 1e-5f);
            Assert.AreEqual(5f, SignalLinkRules.Distance(0f, 0f, new[] { R(3, 4, 1, 1) }), 1e-5f);
        }

        [Test]
        public void Stage1_3_TwoDoors_TwoNearestLongPress() {
            var sources = new[] { S(0, SignalSourceKind.LongPressButton, 12.5f, 1f), S(1, SignalSourceKind.LongPressButton, 37.5f, 6f) };
            var plans = Assign(new[] {
                new SignalRequest("A1", AreaFillKind.ButtonDoor, new[] { R(12, 10, 1, 1), R(12, 11, 2, 1) }),
                new SignalRequest("A0", AreaFillKind.ButtonDoor, new[] { R(26, 6, 2, 1) })
            }, sources);
            Assert.AreEqual(SignalLinkStatus.Link, plans[0].Status);
            Assert.AreEqual(0, plans[0].Source.Id);
            Assert.AreEqual(SignalLinkStatus.Link, plans[1].Status);
            Assert.AreEqual(1, plans[1].Source.Id);
            Assert.AreEqual(9.5f, plans[1].Distance, 1e-4f);
        }

        [Test]
        public void TooFar_NeedsUser() {
            // 1-4: 버튼 하나(11.5,5), 문 영역 둘 모두 12칸 밖
            var plans = Assign(new[] {
                new SignalRequest("A0", AreaFillKind.ButtonDoor, new[] { R(37, 2, 1, 1) }),
                new SignalRequest("A1", AreaFillKind.ButtonDoor, new[] { R(28, 14, 3, 1) })
            }, new[] { S(0, SignalSourceKind.NormalButton, 11.5f, 5f) });
            Assert.IsTrue(plans.All(p => p.Status == SignalLinkStatus.NeedsUser));
            Assert.AreEqual(0, plans[0].Source.Id);   // 후보는 보여 준다
        }

        [Test]
        public void SameSource_CloserWins_OtherNeedsUser_NoFallback() {
            var sources = new[] { S(0, SignalSourceKind.NormalButton, 0.5f, 0f), S(1, SignalSourceKind.NormalButton, 10.5f, 0f) };
            var plans = Assign(new[] {
                new SignalRequest("far", AreaFillKind.DisappearDoor, new[] { R(3, 0, 1, 1) }),
                new SignalRequest("near", AreaFillKind.DisappearDoor, new[] { R(1, 0, 1, 1) })
            }, sources);
            Assert.AreEqual(SignalLinkStatus.NeedsUser, plans[0].Status);   // 다른 후보(1)로 넘어가지 않는다
            Assert.AreEqual(0, plans[0].Source.Id);
            StringAssert.Contains("near", plans[0].Reason);
            Assert.AreEqual(SignalLinkStatus.Link, plans[1].Status);
        }

        [Test]
        public void AlreadyFilledDoor_NotOverwritten_SameGroupIsAlreadyLinked() {
            var plans = Assign(new[] { new SignalRequest("G", AreaFillKind.DisappearDoor, new[] { R(0, 0, 1, 1) }) },
                new[] { S(0, SignalSourceKind.Switch, 0.5f, 0.5f, "OtherDoor") });
            Assert.AreEqual(SignalLinkStatus.NeedsUser, plans[0].Status);
            StringAssert.Contains("OtherDoor", plans[0].Reason);

            plans = Assign(new[] { new SignalRequest("G", AreaFillKind.DisappearDoor, new[] { R(0, 0, 1, 1) }) },
                new[] { S(0, SignalSourceKind.Switch, 0.5f, 0.5f, "G") });
            Assert.AreEqual(SignalLinkStatus.AlreadyLinked, plans[0].Status);
        }

        [TestCase(SignalSourceKind.Switch)]
        [TestCase(SignalSourceKind.NormalButton)]
        [TestCase(SignalSourceKind.LongPressButton)]
        [TestCase(SignalSourceKind.ButtonBox)]
        public void Appear_NoHesSourceTurnsItOn(SignalSourceKind kind) {
            Assert.IsFalse(SignalLinkRules.CanDrive(AreaFillKind.AppearDoor, kind, out var why));
            Assert.IsNotEmpty(why);
            Assert.IsTrue(SignalLinkRules.CanDrive(AreaFillKind.DisappearDoor, kind, out _));
            Assert.IsTrue(SignalLinkRules.CanDrive(AreaFillKind.ButtonDoor, kind, out _));
            Assert.IsFalse(SignalLinkRules.CanDrive(AreaFillKind.Blind, kind, out _));
        }

        [Test]
        public void Stage2_6_AppearSkipped_ButtonDoorGetsNormalButton() {
            var sources = new[] { S(0, SignalSourceKind.LongPressButton, 10.5f, 9.34f), S(1, SignalSourceKind.NormalButton, 27.5f, 6.34f) };
            var plans = Assign(new[] {
                new SignalRequest("Appear0", AreaFillKind.AppearDoor, new[] { R(27, 8, 1, 1) }),
                new SignalRequest("Appear1", AreaFillKind.AppearDoor, new[] { R(11, 11, 9, 1) }),
                new SignalRequest("Door0", AreaFillKind.ButtonDoor, new[] { R(35, 1, 1, 2), R(39, 1, 1, 2), R(35, 3, 5, 1) })
            }, sources);
            Assert.AreEqual(SignalLinkStatus.NeedsUser, plans[0].Status);
            Assert.AreEqual(1, plans[0].Source.Id);
            Assert.AreEqual(SignalLinkStatus.NeedsUser, plans[1].Status);
            Assert.AreEqual(0, plans[1].Source.Id);
            Assert.AreEqual(SignalLinkStatus.Link, plans[2].Status);   // 나타남은 차지하지 않는다
            Assert.AreEqual(1, plans[2].Source.Id);
        }

        [Test]
        public void NoSources_NeedsUser() {
            var plans = Assign(new[] { new SignalRequest("G", AreaFillKind.ButtonDoor, new[] { R(0, 0, 1, 1) }) }, new SignalSource[0]);
            Assert.AreEqual(SignalLinkStatus.NeedsUser, plans[0].Status);
            Assert.IsNull(plans[0].Source);
        }
    }
}
