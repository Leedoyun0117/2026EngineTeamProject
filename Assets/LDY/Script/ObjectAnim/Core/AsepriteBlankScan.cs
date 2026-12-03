using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace LDY.ObjectAnim {
    // .aseprite에서 보이는 레이어에 불투명 픽셀이 하나도 없는 프레임을 찾는다.
    // 유니티 임포터는 이런 프레임에는 스프라이트(Frame_N)를 만들지 않아서(예: wall_barrier의 마지막 vanish 프레임) 규칙 표의 BlankFrames와 맞춰 본다.
    public static class AsepriteBlankScan {
        private const int FileMagic = 0xA5E0;
        private const int FrameMagic = 0xF1FA;
        private const int LayerChunk = 0x2004;
        private const int CelChunk = 0x2005;

        public static bool TryFindBlankFrames(byte[] data, out int[] blank, out string error) {
            blank = null;
            error = null;
            try {
                blank = Scan(data);
                return true;
            }
            catch (Exception e) when (e is IndexOutOfRangeException || e is ArgumentException || e is FormatException || e is InvalidDataException) {
                error = e.Message;
                return false;
            }
        }

        private static int[] Scan(byte[] data) {
            if (data == null || data.Length < 128 || U16(data, 4) != FileMagic)
                throw new FormatException("aseprite 헤더가 아님");
            if (U16(data, 12) != 32)
                throw new FormatException("32비트 색상만 지원함");

            var frameCount = U16(data, 6);
            var layerVisible = new List<bool>();
            var celOpaque = new Dictionary<int, bool>();
            var frameOpaque = new bool[frameCount];
            var offset = 128;

            for (var frame = 0; frame < frameCount; frame++) {
                if (U16(data, offset + 4) != FrameMagic)
                    throw new FormatException($"프레임 {frame} 헤더가 잘못됨");

                var chunks = (int)U32(data, offset + 12);
                if (chunks == 0) chunks = U16(data, offset + 6);
                var chunk = offset + 16;
                for (var i = 0; i < chunks; i++) {
                    var size = (int)U32(data, chunk);
                    var type = U16(data, chunk + 4);
                    if (type == LayerChunk)
                        layerVisible.Add((U16(data, chunk + 6) & 1) != 0);
                    else if (type == CelChunk)
                        ReadCel(data, chunk, size, frame, layerVisible, celOpaque, frameOpaque);
                    chunk += size;
                }

                offset += (int)U32(data, offset);
            }

            var blank = new List<int>();
            for (var f = 0; f < frameCount; f++)
                if (!frameOpaque[f])
                    blank.Add(f);
            return blank.ToArray();
        }

        private static void ReadCel(byte[] data, int chunk, int size, int frame, List<bool> layerVisible,
            Dictionary<int, bool> celOpaque, bool[] frameOpaque) {
            var layer = U16(data, chunk + 6);
            var celType = U16(data, chunk + 13);
            var opaque = false;
            if (celType == 1) {
                celOpaque.TryGetValue((U16(data, chunk + 22) << 16) | layer, out opaque);
            }
            else if (celType == 0 || celType == 2) {
                var w = U16(data, chunk + 22);
                var h = U16(data, chunk + 24);
                var pixels = celType == 0 ? Slice(data, chunk + 26, chunk + size) : Inflate(data, chunk + 28, chunk + size);
                for (var p = 3; p < w * h * 4 && p < pixels.Length; p += 4)
                    if (pixels[p] != 0) {
                        opaque = true;
                        break;
                    }
            }
            else {
                opaque = true; // 타일맵 등은 비었다고 단정하지 않는다
            }

            celOpaque[(frame << 16) | layer] = opaque;
            var visible = layer >= layerVisible.Count || layerVisible[layer];
            if (opaque && visible) frameOpaque[frame] = true;
        }

        private static byte[] Slice(byte[] data, int start, int end) {
            var result = new byte[Math.Max(0, end - start)];
            Array.Copy(data, start, result, 0, result.Length);
            return result;
        }

        // zlib 스트림에서 2바이트 헤더를 건너뛴 deflate 본문(chunk+28부터)을 푼다.
        private static byte[] Inflate(byte[] data, int start, int end) {
            using (var input = new MemoryStream(data, start, end - start))
            using (var deflate = new DeflateStream(input, CompressionMode.Decompress))
            using (var output = new MemoryStream()) {
                deflate.CopyTo(output);
                return output.ToArray();
            }
        }

        private static int U16(byte[] data, int offset) => data[offset] | (data[offset + 1] << 8);

        private static uint U32(byte[] data, int offset) => (uint)(U16(data, offset) | (U16(data, offset + 2) << 16));
    }
}
