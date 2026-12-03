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

        // 피벗이 스프라이트 사각형의 왼쪽·아래에서 몇 픽셀 떨어진 곳인지.
        public float PivotPixelX => PivotX * Width;
        public float PivotPixelY => PivotY * Height;
    }

    public sealed class ArtShapeReport {
        public List<string> Errors { get; } = new List<string>();
        public List<string> Warnings { get; } = new List<string>();
        public bool Ok => Errors.Count == 0;
    }

    // 스프라이트만 바꿔 끼워도 오브젝트가 어긋나지 않는지 검사한다.
    //   엄격(거부): PPU가 기준과 다르다 / 프레임 크기가 0이다 / 피벗의 픽셀 위치가 프레임마다 다르다.
    //   허용(경고 한 줄): 프레임 사각형 크기가 다르다. 아세프라이트 임포터가 빈 가장자리를 잘라 프레임마다 크기가 달라지고,
    //   피벗은 캔버스 기준 위치가 같도록 프레임별로 다시 계산한다(눌림 프레임이 36x8이고 평소가 36x13이어도 바닥 피벗이 같으면 윗면만 내려간다).
    public static class ArtShapeCheck {
        private const float PpuEpsilon = 0.001f;
        private const float PivotPixelEpsilon = 0.05f;

        // frameIndices: frames[i]의 원래 프레임 번호(빈 프레임을 뺐을 때 번호가 밀리지 않도록). null이면 0부터.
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
