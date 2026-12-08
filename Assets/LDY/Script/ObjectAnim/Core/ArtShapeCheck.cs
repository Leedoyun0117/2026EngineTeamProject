using System;
using System.Collections.Generic;
using System.Linq;

namespace LDY.ObjectAnim {
    public readonly struct SpriteShape {
        public SpriteShape(float width, float height, float pivotX, float pivotY, float pixelsPerUnit) {
            Width = width;
            Height = height;
            PivotX = pivotX;
            PivotY = pivotY;
            PixelsPerUnit = pixelsPerUnit;
        }

        public float Width { get; }
        public float Height { get; }
        public float PivotX { get; }
        public float PivotY { get; }
        public float PixelsPerUnit { get; }

        // 스프라이트 사각형 좌·하단에서 피벗까지 px
        public float PivotPixelX => PivotX * Width;
        public float PivotPixelY => PivotY * Height;
    }

    public sealed class ArtShapeReport {
        public List<string> Errors { get; } = new List<string>();
        public List<string> Warnings { get; } = new List<string>();
        public bool Ok => Errors.Count == 0;
    }

    // 스프라이트만 바꿔 끼워도 오브젝트가 안 어긋나는지 검사
    //   엄격(거부): PPU 불일치 / 프레임 크기 0 / 피벗 픽셀 위치가 프레임마다 다름
    //   허용(경고): 프레임 사각형 크기 다름. Aseprite 임포터가 빈 가장자리를 잘라서 프레임마다 크기가 달라지고,
    //   피벗은 캔버스 기준 위치가 같게 프레임별 재계산됨(눌림 36x8, 평소 36x13이어도 바닥 피벗이 같으면 윗면만 내려감)
    public static class ArtShapeCheck {
        private const float PpuEpsilon = 0.001f;
        private const float PivotPixelEpsilon = 0.05f;

        // frames[i]의 원래 프레임 번호(빈 프레임 제외로 번호 밀림 방지). null이면 0부터
        public static ArtShapeReport Validate(IReadOnlyList<SpriteShape> frames, float expectedPpu,
            IReadOnlyList<int> frameIndices = null) {
            var report = new ArtShapeReport();
            if (frames == null || frames.Count == 0) {
                report.Errors.Add("프레임이 없음");
                return report;
            }

            var first = frames[0];
            for (var i = 0; i < frames.Count; i++) {
                var f = frames[i];
                var name = "Frame_" + (frameIndices != null ? frameIndices[i] : i);
                if (f.Width <= 0f || f.Height <= 0f)
                    report.Errors.Add($"{name}: 크기가 0");
                if (Math.Abs(f.PixelsPerUnit - expectedPpu) > PpuEpsilon)
                    report.Errors.Add($"{name}: PPU {f.PixelsPerUnit} (기준 {expectedPpu})");
                if (i == 0) continue;

                if (Math.Abs(f.PivotPixelX - first.PivotPixelX) > PivotPixelEpsilon
                    || Math.Abs(f.PivotPixelY - first.PivotPixelY) > PivotPixelEpsilon)
                    report.Errors.Add($"{name}: 피벗 픽셀 ({f.PivotPixelX:0.###},{f.PivotPixelY:0.###})가 " +
                                      $"Frame_{(frameIndices != null ? frameIndices[0] : 0)} ({first.PivotPixelX:0.###},{first.PivotPixelY:0.###})와 다름 " +
                                      $"(크기 {f.Width}x{f.Height}, 피벗 {f.PivotX:0.####},{f.PivotY:0.####})");
            }

            var sizes = frames.Select(f => $"{f.Width}x{f.Height}").Distinct().ToList();
            if (sizes.Count > 1)
                report.Warnings.Add($"프레임 크기가 다름({string.Join(", ", sizes)}). 피벗 위치가 같은지만 확인하고 연결함");

            return report;
        }
    }
}
