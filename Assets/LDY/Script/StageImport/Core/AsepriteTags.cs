using System;
using System.Collections.Generic;
using System.Text;

namespace LDY.StageImport.Core {
    public readonly struct AsepriteTag {
        public readonly string Name;
        public readonly int From;
        public readonly int To;

        public AsepriteTag(string name, int from, int to) {
            Name = name;
            From = from;
            To = to;
        }

        public override string ToString() => $"{Name}[{From}-{To}]";
    }

    // .aseprite 파일에서 프레임 수와 태그 범위만 읽는다(엔진 없이). 형식: 헤더 128바이트 → 프레임마다 16바이트 머리 + 청크들, 태그는 청크 0x2018.
    public static class AsepriteTags {
        private const ushort FileMagic = 0xA5E0;
        private const ushort FrameMagic = 0xF1FA;
        private const ushort TagsChunk = 0x2018;

        public static bool TryRead(byte[] data, out int frameCount, out List<AsepriteTag> tags, out string error) {
            frameCount = 0;
            tags = new List<AsepriteTag>();
            error = null;
            try {
                if (data == null || data.Length < 128 || U16(data, 4) != FileMagic) { error = "Aseprite 파일이 아님"; return false; }
                frameCount = U16(data, 6);
                int off = 128;
                for (int f = 0; f < frameCount; f++) {
                    int frameSize = (int)U32(data, off);
                    if (U16(data, off + 4) != FrameMagic || frameSize < 16) { error = $"프레임 {f} 머리가 잘못됨"; return false; }
                    int oldCount = U16(data, off + 6);
                    int newCount = (int)U32(data, off + 12);
                    int chunks = newCount != 0 ? newCount : oldCount;
                    int q = off + 16;
                    for (int c = 0; c < chunks; c++) {
                        int chunkSize = (int)U32(data, q);
                        if (U16(data, q + 4) == TagsChunk) ReadTags(data, q + 6, tags);
                        q += chunkSize;
                    }

                    off += frameSize;
                }

                return true;
            } catch (ArgumentException) {
                error = "파일이 중간에 끊김";
                return false;
            } catch (IndexOutOfRangeException) {
                error = "파일이 중간에 끊김";
                return false;
            }
        }

        // WORD 개수, 8바이트 예약, 태그마다: WORD from, WORD to, BYTE 방향, WORD 반복, 6바이트 예약, 3바이트 색, 1바이트, STRING(WORD 길이 + UTF-8).
        private static void ReadTags(byte[] d, int p, List<AsepriteTag> tags) {
            int count = U16(d, p);
            int r = p + 10;
            for (int t = 0; t < count; t++) {
                int from = U16(d, r);
                int to = U16(d, r + 2);
                r += 17;
                int len = U16(d, r);
                tags.Add(new AsepriteTag(Encoding.UTF8.GetString(d, r + 2, len), from, to));
                r += 2 + len;
            }
        }

        private static ushort U16(byte[] d, int i) => (ushort)(d[i] | d[i + 1] << 8);
        private static uint U32(byte[] d, int i) => (uint)(d[i] | d[i + 1] << 8 | d[i + 2] << 16 | d[i + 3] << 24);
    }
}
