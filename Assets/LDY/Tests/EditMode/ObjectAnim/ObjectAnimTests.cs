using System.IO;
using System.IO.Compression;
using System.Linq;
using LDY.ObjectAnim;
using LDY.Script;
using NUnit.Framework;
using UnityEngine;

namespace LDY.Tests {
    public class PressMirrorTests {
        [Test]
        public void LatchStaysPressedAfterExit() {
            var m = new PressMirror(PressMode.Latch);
            Assert.AreEqual(PressEdge.Pressed, m.Enter());
            Assert.AreEqual(PressEdge.None, m.Exit());
            Assert.IsTrue(m.IsPressed);
            Assert.AreEqual(PressEdge.None, m.Enter());
        }

        [Test]
        public void HoldReleasesOnExit() {
            var m = new PressMirror(PressMode.Hold);
            Assert.AreEqual(PressEdge.Pressed, m.Enter());
            Assert.AreEqual(PressEdge.Released, m.Exit());
            Assert.IsFalse(m.IsPressed);
        }

        // HES는 개수를 세지 않는다. 둘이 겹쳐도 첫 이탈에 풀린다(코드와 같게 따라간다).
        [Test]
        public void HoldFollowsHesWithTwoOverlaps() {
            var m = new PressMirror(PressMode.Hold);
            m.Enter();
            Assert.AreEqual(PressEdge.None, m.Enter());
            Assert.AreEqual(PressEdge.Released, m.Exit());
            Assert.AreEqual(PressEdge.None, m.Exit());
        }

        [Test]
        public void ExitWithoutEnterDoesNothing() {
            Assert.AreEqual(PressEdge.None, new PressMirror(PressMode.Hold).Exit());
        }

        [Test]
        public void ModeFollowsKind() {
            Assert.AreEqual(PressMode.Latch, PressMirror.ModeOf(ObjectAnimKind.PressLatch));
            Assert.AreEqual(PressMode.Hold, PressMirror.ModeOf(ObjectAnimKind.PressHold));
        }
    }

    public class VisibilityMirrorTests {
        [Test]
        public void ActiveAtAttachFirstEnableIsSilent() {
            var m = new VisibilityMirror(true);
            Assert.AreEqual(VisibilityAction.None, m.OnEnabled());
            Assert.AreEqual(VisibilityAction.PlayAppear, m.OnEnabled());
        }

        [Test]
        public void InactiveAtAttachFirstEnableAppears() {
            Assert.AreEqual(VisibilityAction.PlayAppear, new VisibilityMirror(false).OnEnabled());
        }

        [Test]
        public void DisableAfterShownDisappears() {
            Assert.AreEqual(VisibilityAction.PlayDisappear, new VisibilityMirror(true).OnDisabled(true, false, true));
        }

        [Test]
        public void DisableDuringSceneUnloadOrQuitIsSilent() {
            var m = new VisibilityMirror(true);
            Assert.AreEqual(VisibilityAction.None, m.OnDisabled(false, false, true));
            Assert.AreEqual(VisibilityAction.None, m.OnDisabled(true, true, true));
        }

        [Test]
        public void DisableBeforeFirstFrameIsSilent() {
            Assert.AreEqual(VisibilityAction.None, new VisibilityMirror(true).OnDisabled(true, false, false));
        }
    }

    public class ArtShapeCheckTests {
        private static SpriteShape Shape(float w = 40, float h = 40, float ppu = 40, float px = 0.5f, float py = 0.5f) =>
            new SpriteShape(w, h, px, py, ppu);

        [Test]
        public void SameShapePassesWithoutWarnings() {
            var r = ArtShapeCheck.Validate(new[] { Shape(), Shape(), Shape() }, 40f);
            Assert.IsTrue(r.Ok);
            Assert.IsEmpty(r.Warnings);
        }

        [Test]
        public void WrongPpuIsRejectedPerFrame() {
            var r = ArtShapeCheck.Validate(new[] { Shape(ppu: 100), Shape(ppu: 100) }, 40f);
            Assert.AreEqual(2, r.Errors.Count);
        }

        // (b) 눌림 프레임이 더 낮아도(36x13 → 36x8) 바닥 피벗(0.5, 0)이면 통과, 크기 차이는 경고 한 줄.
        [Test]
        public void LowerPressedFrameWithBottomPivotPasses() {
            var r = ArtShapeCheck.Validate(new[] { Shape(36, 13, 40, 0.5f, 0f), Shape(36, 8, 40, 0.5f, 0f) }, 40f);
            Assert.IsTrue(r.Ok, string.Join("; ", r.Errors));
            Assert.AreEqual(1, r.Warnings.Count);
        }

        [Test]
        public void KnownGoodArtShapesPass() {
            // long_press_button 38x13→38x10, drop_zone 40x20→40x11 (바닥 피벗)
            Assert.IsTrue(ArtShapeCheck.Validate(new[] { Shape(38, 13, 40, 0.5f, 0f), Shape(38, 10, 40, 0.5f, 0f) }, 40f).Ok);
            Assert.IsTrue(ArtShapeCheck.Validate(new[] { Shape(40, 20, 40, 0.5f, 0f), Shape(40, 11, 40, 0.5f, 0f) }, 40f).Ok);
        }

        // signal_floor: Frame_0 40x10 피벗 0.5, Frame_3 38x10 피벗 0.5263158 → 둘 다 피벗이 20px
        [Test]
        public void PivotPixelOffsetEqualWithDifferentNormalizedPivotPasses() {
            var r = ArtShapeCheck.Validate(new[] { Shape(40, 10, 40, 0.5f, 0f), Shape(38, 10, 40, 0.5263158f, 0f) }, 40f);
            Assert.IsTrue(r.Ok, string.Join("; ", r.Errors));
        }

        // (c) 피벗의 픽셀 위치가 어긋나면 거부하고 사유에 프레임 번호와 값이 들어간다.
        [Test]
        public void MisalignedPivotIsRejectedWithDetails() {
            var r = ArtShapeCheck.Validate(new[] { Shape(40, 10, 40, 0.5f, 0f), Shape(38, 10, 40, 0.5f, 0f) }, 40f,
                new[] { 0, 3 });
            Assert.IsFalse(r.Ok);
            StringAssert.Contains("Frame_3", r.Errors[0]);
            StringAssert.Contains("피벗 픽셀", r.Errors[0]);
        }

        [Test]
        public void VerticalPivotShiftIsRejected() {
            Assert.IsFalse(ArtShapeCheck.Validate(new[] { Shape(36, 13, 40, 0.5f, 0f), Shape(36, 8, 40, 0.5f, 0.25f) }, 40f).Ok);
        }

        [Test]
        public void ZeroSizeIsRejected() {
            Assert.IsFalse(ArtShapeCheck.Validate(new[] { Shape(), Shape(w: 0) }, 40f).Ok);
        }

        [Test]
        public void NoFramesIsRejected() {
            Assert.IsFalse(ArtShapeCheck.Validate(new SpriteShape[0], 40f).Ok);
        }
    }

    public class FrameSizeFilterTests {
        private static FrameSize Sz(float w, float h) => new FrameSize(w, h, false);
        private static FrameSize Blank => new FrameSize(0, 0, true);

        [Test]
        public void SameSizeFramesAreKept() {
            Assert.AreEqual(new[] { 0, 1, 2 }, FrameSizeFilter.Substitute(new[] { Sz(40, 40), Sz(40, 40), Sz(40, 40) }));
        }

        // wall_barrier vanish: 40x40, 40x40, 40x40, 39x39, 빈 프레임 → 39x39는 직전(2번)으로 대신하고 빈 프레임은 그대로
        [Test]
        public void DifferentSizeFrameIsReplacedByPreviousShown() {
            Assert.AreEqual(new[] { 0, 1, 2, 2, 4 },
                FrameSizeFilter.Substitute(new[] { Sz(40, 40), Sz(40, 40), Sz(40, 40), Sz(39, 39), Blank }));
        }

        [Test]
        public void LeadingBlankDoesNotBecomeReference() {
            Assert.AreEqual(new[] { 0, 1, 1 }, FrameSizeFilter.Substitute(new[] { Blank, Sz(40, 40), Sz(30, 40) }));
        }
    }

    public class AsepriteBlankScanTests {
        // 최소 aseprite(32비트): 레이어 1개, 프레임마다 셀 1개. pixels[f]가 null이면 셀 없음.
        private static byte[] Build(byte[][] pixelsPerFrame, bool compressed, bool layerVisible = true) {
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms)) {
                var header = new byte[128];
                header[4] = 0xE0; header[5] = 0xA5;
                header[6] = (byte)pixelsPerFrame.Length;
                header[8] = 2; header[10] = 1; header[12] = 32;
                w.Write(header);
                for (var f = 0; f < pixelsPerFrame.Length; f++) {
                    var chunks = new MemoryStream();
                    var cw = new BinaryWriter(chunks);
                    var count = 0;
                    if (f == 0) {
                        cw.Write(26u); cw.Write((ushort)0x2004); cw.Write((ushort)(layerVisible ? 1 : 0)); cw.Write(new byte[18]);
                        count++;
                    }

                    var px = pixelsPerFrame[f];
                    if (px != null) {
                        byte[] data;
                        if (compressed) {
                            var raw = new MemoryStream();
                            raw.WriteByte(0x78); raw.WriteByte(0x9C);
                            using (var ds = new DeflateStream(raw, CompressionMode.Compress, true)) ds.Write(px, 0, px.Length);
                            raw.Write(new byte[4], 0, 4);
                            data = raw.ToArray();
                        }
                        else data = px;

                        cw.Write((uint)(26 + data.Length)); cw.Write((ushort)0x2005);
                        cw.Write((ushort)0); cw.Write((short)0); cw.Write((short)0); cw.Write((byte)255);
                        cw.Write((ushort)(compressed ? 2 : 0)); cw.Write((short)0); cw.Write(new byte[5]);
                        cw.Write((ushort)2); cw.Write((ushort)1); cw.Write(data);
                        count++;
                    }

                    var body = chunks.ToArray();
                    w.Write((uint)(16 + body.Length)); w.Write((ushort)0xF1FA); w.Write((ushort)count);
                    w.Write((ushort)100); w.Write(new byte[2]); w.Write((uint)count);
                    w.Write(body);
                }

                return ms.ToArray();
            }
        }

        private static readonly byte[] Opaque = { 255, 0, 0, 255, 0, 0, 0, 0 };
        private static readonly byte[] Empty = new byte[8];

        [TestCase(false)]
        [TestCase(true)]
        public void FindsFramesWithoutOpaquePixels(bool compressed) {
            var bytes = Build(new[] { Opaque, Empty, null, Opaque }, compressed);
            Assert.IsTrue(AsepriteBlankScan.TryFindBlankFrames(bytes, out var blank, out var error), error);
            Assert.AreEqual(new[] { 1, 2 }, blank);
        }

        [Test]
        public void HiddenLayerDoesNotCount() {
            Assert.IsTrue(AsepriteBlankScan.TryFindBlankFrames(Build(new[] { Opaque }, false, false), out var blank, out _));
            Assert.AreEqual(new[] { 0 }, blank);
        }

        [Test]
        public void GarbageReturnsError() {
            Assert.IsFalse(AsepriteBlankScan.TryFindBlankFrames(new byte[10], out _, out var error));
            Assert.IsNotEmpty(error);
        }
    }

    public class ObjectAnimRulesTests {
        private static string ProjectPath(string assetPath) =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));

        private static byte[] ReadArt(ObjectAnimArt art) {
            var path = ProjectPath(art.Path);
            if (!File.Exists(path)) Assert.Inconclusive("파일 없음: " + art.Path);
            return File.ReadAllBytes(path);
        }

        [Test]
        public void EveryRuleArtIsInTheArtTable() {
            foreach (var rule in ObjectAnimRules.All)
                Assert.IsTrue(ObjectAnimArt.TryFind(rule.ArtId, out _), rule.Id + " → " + rule.ArtId);
        }

        [Test]
        public void ArtIdsAreUnique() {
            Assert.AreEqual(ObjectAnimArt.All.Count, ObjectAnimArt.All.Select(a => a.Id).Distinct().Count());
        }

        [Test]
        public void OnlyWallBarrierHasBlankFrame() {
            foreach (var art in ObjectAnimArt.All)
                Assert.AreEqual(art.Id == "w1.wall_barrier" ? new[] { 4 } : new int[0], art.BlankFrames, art.Id);
            Assert.IsTrue(ObjectAnimArt.TryFind("w1.wall_barrier", out var wall));
            Assert.IsTrue(wall.IsBlank(4));
            Assert.IsFalse(wall.IsBlank(3));
        }

        [Test]
        public void RuleIdsAreUnique() {
            Assert.AreEqual(ObjectAnimRules.All.Count, ObjectAnimRules.All.Select(r => r.Id).Distinct().Count());
        }

        [Test]
        public void ComponentAndArtPairIsUnique() {
            var keys = ObjectAnimRules.All.Select(r => (r.ComponentType, r.ArtId)).ToList();
            Assert.AreEqual(keys.Count, keys.Distinct().Count());
        }

        [Test]
        public void PressRulesNeedBothClipsAndMatchHesTag() {
            foreach (var rule in ObjectAnimRules.All.Where(r => r.IsPress)) {
                Assert.IsFalse(rule.Idle.IsEmpty, rule.Id);
                Assert.IsFalse(rule.Pressed.IsEmpty, rule.Id);
                if (IsLdyOnly(rule)) Assert.IsNotNull(rule.TriggerTag, rule.Id + ": LDY 전용 버튼은 반응 대상을 태그나 표시로 밝힌다");
                else if (rule.ComponentType == "ButtonBox") Assert.AreEqual(ObjectAnimRules.BoxTag, rule.TriggerTag, rule.Id);
                else Assert.IsNull(rule.TriggerTag, rule.Id + ": HES 버튼은 태그를 보지 않는다");
            }
        }

        [Test]
        public void LdyOnlyButtonRulesDeclareTheirTrigger() {
            var expected = new System.Collections.Generic.Dictionary<string, string> {
                [ObjectAnimRules.BoxOnlyButtonType] = ObjectAnimRules.BoxOnlyTrigger,
                [ObjectAnimRules.TrapSpawnButtonType] = ObjectAnimRules.PlayerTag
            };
            var ldyRules = ObjectAnimRules.All.Where(r => r.IsPress && IsLdyOnly(r)).ToList();

            Assert.AreEqual(expected.Count, ldyRules.Count);
            foreach (var rule in ldyRules)
                Assert.AreEqual(expected[rule.ComponentType], rule.TriggerTag, rule.Id);
        }

        // LDY가 만든 전용 컴포넌트(네임스페이스 LDY.)에 거는 규칙. 팀원(HES) 컴포넌트는 타입 이름에 네임스페이스가 없다.
        private static bool IsLdyOnly(ObjectAnimRule rule) {
            return rule.ComponentType != null && rule.ComponentType.StartsWith("LDY.");
        }

        [Test]
        public void FadeRulesNeedOnAndDisappear() {
            foreach (var rule in ObjectAnimRules.All.Where(r => r.Kind == ObjectAnimKind.Visibility)) {
                Assert.IsFalse(rule.Idle.IsEmpty, rule.Id);
                Assert.IsFalse(rule.Disappear.IsEmpty, rule.Id);
            }
        }

        [Test]
        public void TryMatchSeparatesComponentRulesFromArtOnlyRules() {
            Assert.IsTrue(ObjectAnimRules.TryMatch("NormalButton", "w1.button", out var button));
            Assert.AreEqual(ObjectAnimKind.PressLatch, button.Kind);
            Assert.IsFalse(ObjectAnimRules.TryMatch(null, "w1.button", out _));
            // 같은 그림이라도 규칙에 없는 컴포넌트면 매칭하지 않는다. 이 이름이 나중에 규칙이 되면 여기서 먼저 알린다.
            const string unruledComponent = "NoRuleComponentForTest";
            Assert.IsFalse(ObjectAnimRules.UsesComponentType(unruledComponent), "테스트용 이름이 실제 규칙과 겹침: 다른 이름으로 바꿀 것");
            Assert.IsFalse(ObjectAnimRules.TryMatch(unruledComponent, "w1.button", out _));
            Assert.IsTrue(ObjectAnimRules.TryMatch(null, "w1.signal_block", out var block));
            Assert.AreEqual(ObjectAnimKind.Visibility, block.Kind);
        }

        // 1-3·1-4·1-5 버튼 5종: 컴포넌트 이름 + 그림으로 매칭되고, 모두 태그를 보지 않는다.
        [Test]
        public void TryMatchAlwaysButtonOnLongPressArt() {
            AssertButtonMatch(ObjectAnimRules.AlwaysButtonType, "w1.long_press_button", "AlwaysButtonLong", ObjectAnimKind.PressHold);
        }

        [Test]
        public void TryMatchAlwaysButtonOnNormalButtonArt() {
            AssertButtonMatch(ObjectAnimRules.AlwaysButtonType, "w1.button", "AlwaysButtonW1", ObjectAnimKind.PressHold);
        }

        [Test]
        public void TryMatchLButton() {
            AssertButtonMatch(ObjectAnimRules.LButtonType, "w1.button", "LButtonW1", ObjectAnimKind.PressHold);
        }

        [Test]
        public void TryMatchRButton() {
            AssertButtonMatch(ObjectAnimRules.RButtonType, "w1.button", "RButtonW1", ObjectAnimKind.PressHold);
        }

        [Test]
        public void TryMatchCanonButtonLatchesAndPlaysPressSfx() {
            var rule = AssertButtonMatch(ObjectAnimRules.CanonButtonType, "w1.button", "CanonButtonW1", ObjectAnimKind.PressLatch);
            Assert.IsTrue(rule.PlaysPressSfx, "HTY 코드에 효과음 호출이 없어 드라이버가 소리를 낸다");
        }

        private static ObjectAnimRule AssertButtonMatch(string component, string art, string expectedId, ObjectAnimKind expectedKind) {
            Assert.IsTrue(ObjectAnimRules.TryMatch(component, art, out var rule), component + " + " + art);
            Assert.AreEqual(expectedId, rule.Id);
            Assert.AreEqual(expectedKind, rule.Kind, expectedId);
            Assert.IsNull(rule.TriggerTag, expectedId + ": 태그를 보지 않는다");
            Assert.IsFalse(rule.Idle.IsEmpty, expectedId);
            Assert.IsFalse(rule.Pressed.IsEmpty, expectedId);
            return rule;
        }

        // 규칙 표와 실제 파일 대조: 프레임 수, 규칙의 클립 이름, 그 태그의 프레임 범위가 프레임 수 안에 있는지.
        [Test]
        public void ArtTableMatchesAsepriteFrameCountAndTags() {
            foreach (var art in ObjectAnimArt.All) {
                Assert.IsTrue(AsepriteTagParser.TryParse(ReadArt(art), out var info, out var error), art.Id + ": " + error);
                Assert.AreEqual(art.FrameCount, info.FrameCount, art.Id + " 프레임 수");
                foreach (var name in ObjectAnimRules.All.Where(r => r.ArtId == art.Id).SelectMany(r => r.ClipNames()).Distinct()) {
                    var tag = info.Tags.Where(t => t.Name == name).Cast<AsepriteTag?>().FirstOrDefault();
                    Assert.IsTrue(tag.HasValue, art.Id + " 에 태그 " + name + " 없음");
                    Assert.GreaterOrEqual(tag.Value.From, 0, art.Id + "/" + name);
                    Assert.LessOrEqual(tag.Value.From, tag.Value.To, art.Id + "/" + name);
                    Assert.Less(tag.Value.To, info.FrameCount, art.Id + "/" + name + " 범위가 프레임 수 밖");
                }
            }
        }

        // 표의 BlankFrames가 실제로 투명한 프레임과 같다(임포터가 스프라이트를 만들지 않는 프레임).
        [Test]
        public void BlankFramesMatchTheFiles() {
            foreach (var art in ObjectAnimArt.All) {
                Assert.IsTrue(AsepriteBlankScan.TryFindBlankFrames(ReadArt(art), out var actual, out var error), art.Id + ": " + error);
                Assert.AreEqual(art.BlankFrames, actual, art.Id);
            }
        }

        // wall_barrier vanish는 프레임 0~4(5프레임)이고 마지막 프레임은 비어 있다.
        [Test]
        public void WallBarrierVanishIsFiveFramesEndingBlank() {
            Assert.IsTrue(ObjectAnimArt.TryFind("w1.wall_barrier", out var art));
            Assert.IsTrue(AsepriteTagParser.TryParse(ReadArt(art), out var info, out var error), error);
            var vanish = info.Tags.First(t => t.Name == "vanish");
            Assert.AreEqual(0, vanish.From);
            Assert.AreEqual(4, vanish.To);
            Assert.AreEqual(5, vanish.Length);
            Assert.IsTrue(art.IsBlank(vanish.To));
        }
    }
}
