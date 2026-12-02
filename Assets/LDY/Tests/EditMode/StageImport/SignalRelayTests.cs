using System.Collections.Generic;
using System.Linq;
using LDY.StageImport.Core;
using NUnit.Framework;

namespace LDY.Tests {
    // 좌표는 12-02 Imported 씬에서 읽은 값(1-4 버튼·영역, 2-6 버튼·나타남 영역).
    public sealed class SignalRelayTests {
        private static GridRect R(int x, int y, int w, int h) => new GridRect(x, y, w, h);

        private static SignalSource S(int id, SignalSourceKind kind, float x, float y, params string[] linked) =>
            new SignalSource(id, kind, kind + id.ToString(), x, y, linked);

        // ---- 중계 상태: 묶음 상태 ----

        // 버튼 쪽이 하는 일을 흉내 낸다: 중계 오브젝트를 끄고(Disable) 켠다(Enable). 묶음 상태는 상태 기계가 정한다.
        private sealed class Sim {
            public readonly SignalRelayState State = new SignalRelayState();
            public bool Hide = true;    // 끄면 꺼질 묶음(처음 켜짐)
            public bool Show;           // 켜질 묶음(처음 꺼짐)
            public int Applied;

            public void Enable() { if (State.OnEnabled()) Apply(); }
            public void Disable() { if (State.OnDisabled()) Apply(); }

            private void Apply() {
                Applied++;
                Hide = State.HideGroupsActive;
                Show = State.ShowGroupsActive;
            }
        }

        [Test]
        public void Disable_HidesHideGroups_ShowsShowGroups() {
            var sim = new Sim();
            sim.Enable(); // 씬 시작
            sim.Disable();
            Assert.IsFalse(sim.Hide);
            Assert.IsTrue(sim.Show);
        }

        [Test]
        public void Enable_AfterDisable_ReversesBack() {
            var sim = new Sim();
            sim.Enable();
            sim.Disable();
            sim.Enable(); // LongPressButton·ButtonBox가 다시 켬, Switch 토글
            Assert.IsTrue(sim.Hide);
            Assert.IsFalse(sim.Show);
        }

        [Test]
        public void FirstEnable_IsIgnored_InitialStateKept() {
            var sim = new Sim();
            sim.Enable();
            Assert.AreEqual(0, sim.Applied);
            Assert.IsTrue(sim.Hide);
            Assert.IsFalse(sim.Show);
            Assert.IsFalse(sim.State.Pressed);
        }

        [Test]
        public void NormalButton_DisableOnce_StaysPressed() {
            var sim = new Sim();
            sim.Enable();
            sim.Disable();
            sim.Disable();
            Assert.IsTrue(sim.State.Pressed);
            Assert.IsFalse(sim.Hide);
            Assert.IsTrue(sim.Show);
        }

        [Test]
        public void SwitchRepeatsSameValue_DoesNotChangeAnything() {
            // Switch.Update는 매 프레임 door.SetActive(!토글). 같은 값을 반복해도 한 번만 바뀐다.
            var sim = new Sim();
            sim.Enable();
            for (var i = 0; i < 5; i++) sim.Enable();
            Assert.AreEqual(0, sim.Applied);
            sim.Disable();
            for (var i = 0; i < 5; i++) sim.Disable();
            Assert.AreEqual(1, sim.Applied);
            Assert.IsTrue(sim.State.Pressed);
            sim.Enable();
            for (var i = 0; i < 5; i++) sim.Enable();
            Assert.AreEqual(2, sim.Applied);
            Assert.IsFalse(sim.State.Pressed);
        }

        [Test]
        public void DisableBeforeAnyEnable_CountsAsPressed() {
            var sim = new Sim();
            sim.Disable();
            Assert.IsTrue(sim.State.Pressed);
            sim.Enable();                 // 첫 OnEnable이 아니므로 풀림
            Assert.IsFalse(sim.State.Pressed);
        }

        // ---- 1-4: 버튼문 영역 둘 → 묶음 하나 ----

        private static AreaBundleInput Door(string marker) => new AreaBundleInput(marker, "버튼문 테스트 열림", AreaFillKind.ButtonDoor);

        [Test]
        public void SameNamedButtonDoorAreas_OneButton_ShareOneGroup() {
            var names = AreaBundleRules.GroupNames(new[] { Door("버튼문 테스트 열림_Area_0"), Door("버튼문 테스트 열림_Area_1") }, "1-4", 1);
            Assert.AreEqual("SignalGroup_1-4_ButtonDoors", names["버튼문 테스트 열림_Area_0"]);
            Assert.AreEqual("SignalGroup_1-4_ButtonDoors", names["버튼문 테스트 열림_Area_1"]);
            Assert.IsTrue(AreaBundleRules.IsShared(names["버튼문 테스트 열림_Area_0"], "버튼문 테스트 열림_Area_0"));
        }

        [Test]
        public void SameNamedButtonDoorAreas_TwoButtons_StaySeparate() {
            var names = AreaBundleRules.GroupNames(new[] { Door("A_Area_0"), Door("A_Area_1") }, "1-3", 2);
            Assert.AreEqual("SignalGroup_A_Area_0", names["A_Area_0"]);
            Assert.AreEqual("SignalGroup_A_Area_1", names["A_Area_1"]);
            Assert.IsFalse(AreaBundleRules.IsShared(names["A_Area_0"], "A_Area_0"));
        }

        [Test]
        public void SingleButtonDoorArea_OrOtherKinds_StaySeparate() {
            var one = AreaBundleRules.GroupNames(new[] { Door("A_Area_0") }, "1-4", 1);
            Assert.AreEqual("SignalGroup_A_Area_0", one["A_Area_0"]);

            var appear = new AreaBundleInput("B_Area_0", "신호가 가면 나타남", AreaFillKind.AppearDoor);
            var appear2 = new AreaBundleInput("B_Area_1", "신호가 가면 나타남", AreaFillKind.AppearDoor);
            var names = AreaBundleRules.GroupNames(new[] { appear, appear2 }, "2-6", 1);
            Assert.AreEqual("SignalGroup_B_Area_0", names["B_Area_0"]);
            Assert.AreEqual("SignalGroup_B_Area_1", names["B_Area_1"]);
        }

        [Test]
        public void DifferentNamedButtonDoorAreas_StaySeparate() {
            var other = new AreaBundleInput("C_Area_0", "다른 버튼문", AreaFillKind.ButtonDoor);
            var names = AreaBundleRules.GroupNames(new[] { Door("A_Area_0"), other }, "1-4", 1);
            Assert.AreEqual("SignalGroup_A_Area_0", names["A_Area_0"]);
            Assert.AreEqual("SignalGroup_C_Area_0", names["C_Area_0"]);
        }

        [Test]
        public void StageIdFromSceneFile() {
            Assert.IsTrue(AreaBundleRules.TryStageId("Stage1-4_1-4.unity", out var id));
            Assert.AreEqual("1-4", id);
            Assert.IsFalse(AreaBundleRules.TryStageId("Other.unity", out _));
        }

        [Test]
        public void Stage1_4_SharedBundle_IgnoresDistanceLimit() {
            // 버튼(11.5,5)과 문 영역 둘이 모두 12칸 밖. 묶은 경우만 연결한다.
            var rects = new[] { R(37, 2, 1, 1), R(28, 14, 3, 1) };
            var sources = new[] { S(0, SignalSourceKind.NormalButton, 11.5f, 5f) };
            var shared = SignalLinkRules.Assign(new[] { new SignalRequest("SignalGroup_1-4_ButtonDoors", AreaFillKind.ButtonDoor, rects, true) },
                sources, new Dictionary<int, string>());
            Assert.AreEqual(SignalLinkStatus.Link, shared[0].Status);

            var plain = SignalLinkRules.Assign(new[] { new SignalRequest("g", AreaFillKind.ButtonDoor, rects) }, sources, new Dictionary<int, string>());
            Assert.AreEqual(SignalLinkStatus.NeedsUser, plain[0].Status);
        }

        // ---- 중계 계획 ----

        private static RelayMember Show(string g, params GridRect[] r) => new RelayMember(g, RelayRole.ShowOnPress, r, r.Length);
        private static RelayMember Hide(string g, params GridRect[] r) => new RelayMember(g, RelayRole.HideOnPress, r, r.Length);

        [Test]
        public void Relay_NearestButtonChosen_NoMatterWhichKind() {
            foreach (var kind in new[] { SignalSourceKind.Switch, SignalSourceKind.NormalButton, SignalSourceKind.LongPressButton, SignalSourceKind.ButtonBox }) {
                var plan = SignalRelayRules.Plan("SignalRelay_x", new[] { Show("A", R(10, 10, 1, 1)), Hide("B", R(20, 20, 1, 1)) },
                    new[] { S(0, kind, 10.5f, 8f), S(1, SignalSourceKind.NormalButton, 40f, 40f) }, new Dictionary<int, string>());
                Assert.AreEqual(SignalLinkStatus.Link, plan.Status, kind.ToString());
                Assert.AreEqual(0, plan.Source.Id);
                Assert.IsFalse(plan.Close);
            }
        }

        [Test]
        public void Relay_TwoCloseButtons_NeedsUserUntilPicked() {
            // 2-6: 나타남 영역 둘, 가장 가까운 버튼 둘이 거의 같은 거리
            var members = new[] { Show("A0", R(27, 8, 1, 1)), Show("A1", R(11, 11, 9, 1)) };
            var sources = new[] { S(0, SignalSourceKind.LongPressButton, 10.5f, 9.34f), S(1, SignalSourceKind.NormalButton, 27.5f, 6.34f) };
            var plan = SignalRelayRules.Plan("SignalRelay_2-6", members, sources, new Dictionary<int, string>());
            Assert.IsTrue(plan.Close);
            Assert.AreEqual(SignalLinkStatus.NeedsUser, plan.Status);
            Assert.AreEqual(2, plan.Candidates.Count);

            var picked = SignalRelayRules.Plan("SignalRelay_2-6", members, sources, new Dictionary<int, string>(), (27.5f, 6.34f));
            Assert.AreEqual(SignalLinkStatus.Link, picked.Status);
            Assert.AreEqual(1, picked.Source.Id);
            Assert.IsTrue(picked.Picked);
        }

        [Test]
        public void Stage2_6_PickIsNormalButton_PlanLinksIt() {
            Assert.IsTrue(SignalRelayRules.ButtonPicks.TryGetValue("2-6", out var pick));
            var members = new[] { Show("A0", R(27, 8, 1, 1)), Show("A1", R(11, 11, 9, 1)), Hide("Door", R(35, 1, 1, 2), R(39, 1, 1, 2), R(35, 3, 5, 1)) };
            var sources = new[] { S(0, SignalSourceKind.LongPressButton, 10.5f, 9.34f), S(1, SignalSourceKind.NormalButton, 27.5f, 6.34f) };
            var plan = SignalRelayRules.Plan("SignalRelay_2-6", members, sources, new Dictionary<int, string>(), pick);
            Assert.AreEqual(SignalLinkStatus.Link, plan.Status);
            Assert.AreEqual(1, plan.Source.Id);
            Assert.IsTrue(SignalRelayRules.JoinsRelay(new SignalRequest("Door", AreaFillKind.ButtonDoor, members[2].Rects), plan, sources));
        }

        [Test]
        public void Relay_DoorAlreadyHasSomethingElse_NotOverwritten_SameRelayIsAlreadyLinked() {
            var members = new[] { Show("A", R(0, 0, 1, 1)) };
            var plan = SignalRelayRules.Plan("SignalRelay_x", members, new[] { S(0, SignalSourceKind.NormalButton, 0.5f, 0.5f, "Other") }, new Dictionary<int, string>());
            Assert.AreEqual(SignalLinkStatus.NeedsUser, plan.Status);
            StringAssert.Contains("Other", plan.Reason);

            plan = SignalRelayRules.Plan("SignalRelay_x", members, new[] { S(0, SignalSourceKind.NormalButton, 0.5f, 0.5f, "SignalRelay_x") }, new Dictionary<int, string>());
            Assert.AreEqual(SignalLinkStatus.AlreadyLinked, plan.Status);
        }

        [Test]
        public void Relay_TooFar_OrNoButton_NeedsUser() {
            var members = new[] { Show("A", R(0, 0, 1, 1)) };
            var far = SignalRelayRules.Plan("r", members, new[] { S(0, SignalSourceKind.NormalButton, 40f, 40f) }, new Dictionary<int, string>());
            Assert.AreEqual(SignalLinkStatus.NeedsUser, far.Status);
            var none = SignalRelayRules.Plan("r", members, new SignalSource[0], new Dictionary<int, string>());
            Assert.AreEqual(SignalLinkStatus.NeedsUser, none.Status);
            Assert.IsNull(none.Source);
        }

        [Test]
        public void Relay_CountsBlocksPerRole() {
            var plan = SignalRelayRules.Plan("r", new[] { Show("A", R(0, 0, 1, 1), R(1, 0, 1, 1)), Hide("B", R(5, 0, 1, 1)), Hide("C", R(6, 0, 1, 1)) },
                new[] { S(0, SignalSourceKind.NormalButton, 0.5f, 0.5f) }, new Dictionary<int, string>());
            Assert.AreEqual(1, plan.Groups(RelayRole.ShowOnPress));
            Assert.AreEqual(2, plan.Blocks(RelayRole.ShowOnPress));
            Assert.AreEqual(2, plan.Groups(RelayRole.HideOnPress));
            Assert.AreEqual(2, plan.Blocks(RelayRole.HideOnPress));
        }

        [Test]
        public void ButtonDoor_JoinsRelay_OnlyWhenNearestIsRelayButton() {
            var sources = new[] { S(0, SignalSourceKind.LongPressButton, 10.5f, 9.34f), S(1, SignalSourceKind.NormalButton, 27.5f, 6.34f) };
            var plan = SignalRelayRules.Plan("r", new[] { Show("A", R(27, 8, 1, 1)) }, sources, new Dictionary<int, string>());
            Assert.AreEqual(1, plan.Source.Id);

            var near = new SignalRequest("Door", AreaFillKind.ButtonDoor, new[] { R(35, 1, 1, 2), R(39, 1, 1, 2), R(35, 3, 5, 1) });
            Assert.IsTrue(SignalRelayRules.JoinsRelay(near, plan, sources));

            var other = new SignalRequest("Door2", AreaFillKind.ButtonDoor, new[] { R(11, 10, 1, 1) });
            Assert.IsFalse(SignalRelayRules.JoinsRelay(other, plan, sources));

            var appear = new SignalRequest("App", AreaFillKind.AppearDoor, new[] { R(35, 1, 1, 1) });
            Assert.IsFalse(SignalRelayRules.JoinsRelay(appear, plan, sources));
        }

        [Test]
        public void WorldObjectMap_Stage2Appear_UsesDarkArt_OthersKeepSignalArt() {
            Assert.IsTrue(WorldObjectMap.TryGet(WorldObjectKind.AppearBlock, 2, out var dark));
            StringAssert.EndsWith("stage2_explorer_objects/tree_row_block_dark.aseprite", dark.Parts[0].ArtPath);
            Assert.IsTrue(WorldObjectMap.TryGet(WorldObjectKind.SignalBlock, 2, out var light));
            StringAssert.EndsWith("stage2_explorer_objects/tree_row_block.aseprite", light.Parts[0].ArtPath);
        }
    }
}
