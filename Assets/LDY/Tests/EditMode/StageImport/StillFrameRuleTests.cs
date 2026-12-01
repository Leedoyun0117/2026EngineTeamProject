using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LDY.StageImport.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public sealed class StillFrameRuleTests {
        private static readonly List<AsepriteTag> SixFrames = new List<AsepriteTag> {
            new AsepriteTag("on", 0, 0), new AsepriteTag("disappear", 0, 3), new AsepriteTag("off", 3, 3), new AsepriteTag("appear", 3, 5),
        };

        // ---- 규칙 ----

        [Test]
        public void ClipExists_UsesClip_ForStillAndLoop() {
            Assert.AreEqual(StillFrameSource.Clip, StillFrameRule.Choose("on", false, true, 6, SixFrames, "signal_block").Source);
            Assert.AreEqual(StillFrameSource.Clip, StillFrameRule.Choose("idle", true, true, 6, SixFrames, "x").Source);
        }

        [Test]
        public void Still_NoClip_OneFrameFile_UsesTheOnlySprite() {
            var c = StillFrameRule.Choose("on", false, false, 1, new List<AsepriteTag> { new AsepriteTag("on", 0, 0) }, "signal_block");
            Assert.AreEqual(StillFrameSource.TagFirstFrame, c.Source);
            Assert.AreEqual("signal_block", c.SpriteName);
        }

        [Test]
        public void Still_NoClip_MultiFrameFile_UsesTagFirstFrame() {
            var off = StillFrameRule.Choose("off", false, false, 6, SixFrames, "signal_block");
            Assert.AreEqual(StillFrameSource.TagFirstFrame, off.Source);
            Assert.AreEqual("Frame_3", off.SpriteName);
            Assert.AreEqual("Frame_3", StillFrameRule.Choose("appear", false, false, 6, SixFrames, "signal_block").SpriteName);
        }

        [Test]
        public void Loop_NoClip_Fails() {
            foreach (var tag in new[] { "idle", "walk" }) {
                var c = StillFrameRule.Choose(tag, true, false, 4, new List<AsepriteTag> { new AsepriteTag(tag, 0, 3) }, "x");
                Assert.AreEqual(StillFrameSource.Fail, c.Source, tag);
                StringAssert.Contains(tag, c.Error);
            }

            // 1프레임 반복 태그도 실패(애니메이션을 만들 수 없음)
            Assert.AreEqual(StillFrameSource.Fail, StillFrameRule.Choose("idle", true, false, 1, new List<AsepriteTag> { new AsepriteTag("idle", 0, 0) }, "x").Source);
        }

        [Test]
        public void Still_NoClip_MissingTag_OrOutOfRange_Fails() {
            var missing = StillFrameRule.Choose("dark", false, false, 6, SixFrames, "x");
            Assert.AreEqual(StillFrameSource.Fail, missing.Source);
            StringAssert.Contains("on[0-0]", missing.Error);
            Assert.AreEqual(StillFrameSource.Fail, StillFrameRule.Choose("on", false, false, 1, new List<AsepriteTag> { new AsepriteTag("on", 2, 2) }, "x").Source);
            Assert.AreEqual(StillFrameSource.Fail, StillFrameRule.Choose("on", false, false, 1, null, "x").Source);
        }

        [Test]
        public void Table_SignalBlockWorld3_IsStillFrame_AndLoopCellsHaveNoStillTag() {
            Assert.IsTrue(WorldObjectMap.TryGet(WorldObjectKind.SignalBlock, 3, out var cell));
            Assert.AreEqual("on", cell.Parts[0].StillTag);
            foreach (var part in WorldObjectMap.All.SelectMany(c => c.Parts).Where(p => p.LoopTag == "idle" || p.LoopTag == "walk"))
                Assert.IsNull(part.StillTag, part.ArtPath);
        }

        // ---- .aseprite 태그 읽기 ----

        [Test]
        public void Read_SyntheticFile_FramesAndTags() {
            var data = Ase(3, new[] { ("on", 0, 0), ("blink", 1, 2) });
            Assert.IsTrue(AsepriteTags.TryRead(data, out var frames, out var tags, out var error), error);
            Assert.AreEqual(3, frames);
            CollectionAssert.AreEqual(new[] { "on[0-0]", "blink[1-2]" }, tags.Select(t => t.ToString()).ToArray());
        }

        [Test]
        public void Read_NotAseprite_OrTruncated_Fails() {
            Assert.IsFalse(AsepriteTags.TryRead(new byte[10], out _, out _, out _));
            var data = Ase(2, new[] { ("on", 0, 0) });
            Assert.IsFalse(AsepriteTags.TryRead(data.Take(150).ToArray(), out _, out _, out var error));
            Assert.IsNotNull(error);
        }

        [Test]
        public void Read_Stage3SignalBlock_OneFrame_OnTag() {
            var path = WorldObjectPaths.Art3 + "signal_block.aseprite";
            if (!File.Exists(path)) Assert.Ignore("그림 없음: " + path);
            Assert.IsTrue(AsepriteTags.TryRead(File.ReadAllBytes(path), out var frames, out var tags, out var error), error);
            Assert.AreEqual(1, frames);
            var c = StillFrameRule.Choose("on", false, false, frames, tags, "signal_block");
            Assert.AreEqual(StillFrameSource.TagFirstFrame, c.Source);
            Assert.AreEqual("signal_block", c.SpriteName);
        }

        // 헤더 128바이트 + 프레임(16바이트 머리, 첫 프레임에만 태그 청크).
        private static byte[] Ase(int frameCount, (string name, int from, int to)[] tags) {
            var body = new List<byte>();
            for (int f = 0; f < frameCount; f++) {
                var chunk = new List<byte>();
                if (f == 0) {
                    var tagData = new List<byte>();
                    tagData.AddRange(U16(tags.Length));
                    tagData.AddRange(new byte[8]);
                    foreach (var (name, from, to) in tags) {
                        tagData.AddRange(U16(from));
                        tagData.AddRange(U16(to));
                        tagData.AddRange(new byte[13]);
                        var n = Encoding.UTF8.GetBytes(name);
                        tagData.AddRange(U16(n.Length));
                        tagData.AddRange(n);
                    }

                    chunk.AddRange(U32(6 + tagData.Count));
                    chunk.AddRange(U16(0x2018));
                    chunk.AddRange(tagData);
                }

                body.AddRange(U32(16 + chunk.Count));
                body.AddRange(U16(0xF1FA));
                body.AddRange(U16(f == 0 ? 1 : 0));
                body.AddRange(U16(100));
                body.AddRange(new byte[2]);
                body.AddRange(U32(f == 0 ? 1 : 0));
                body.AddRange(chunk);
            }

            var header = new byte[128];
            U32(128 + body.Count).CopyTo(header, 0);
            U16(0xA5E0).CopyTo(header, 4);
            U16(frameCount).CopyTo(header, 6);
            return header.Concat(body).ToArray();
        }

        private static byte[] U16(int v) => new[] { (byte)v, (byte)(v >> 8) };
        private static byte[] U32(int v) => new[] { (byte)v, (byte)(v >> 8), (byte)(v >> 16), (byte)(v >> 24) };
    }
}
