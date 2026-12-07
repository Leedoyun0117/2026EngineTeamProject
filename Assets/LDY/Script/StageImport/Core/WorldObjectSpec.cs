using System.Collections.Generic;

namespace LDY.StageImport.Core {
    // 새 종류는 여기와 WorldObjectMap 표에만 추가
    public enum WorldObjectKind {
        Box,
        SignalBlock,
        BoxButton,
        Elevator,
        FakeBlock,
        RealBlock,
        LrEnemy,
        DarkOnlyBlock,
        Lever,
        Door,
        ButtonDoor,

        // HES SwitchToVisibleDoor, 태그 Visible. 그림은 같은 월드 신호 블록과 동일
        AppearBlock
    }

    // Tiled로 늘려도 테두리는 한 번만 그려짐
    public readonly struct ArtBorder {
        public ArtBorder(int left, int right, int top, int bottom) {
            Left = left;
            Right = right;
            Top = top;
            Bottom = bottom;
        }

        public int Left { get; }
        public int Right { get; }
        public int Top { get; }
        public int Bottom { get; }
        public bool IsZero => Left == 0 && Right == 0 && Top == 0 && Bottom == 0;
        public override string ToString() => $"L{Left} R{Right} T{Top} B{Bottom}";
    }

    // 0~1 RGB. SpriteRenderer.color(곱하기)로 흰 그림에 종류 색 입힘
    public readonly struct TintColor {
        public TintColor(float r, float g, float b) {
            R = r;
            G = g;
            B = b;
        }

        public float R { get; }
        public float G { get; }
        public float B { get; }

        // 원색 그대로 곱하면 그림 명암이 뭉개져서 흰색 쪽으로 섞음
        public static TintColor Lighten(string hex, float amount) {
            var h = hex.TrimStart('#');
            float C(int i) => System.Convert.ToInt32(h.Substring(i, 2), 16) / 255f;
            float Mix(float c) => (float)System.Math.Round((c + (1f - c) * amount) * 255f) / 255f;
            return new TintColor(Mix(C(0)), Mix(C(2)), Mix(C(4)));
        }

        public string Hex => $"#{To255(R):X2}{To255(G):X2}{To255(B):X2}";
        private static int To255(float v) => (int)System.Math.Round(v * 255f);
    }

    // 캔버스 기준. 같은 그림을 두 칸이 쓰면 피벗이 같아야 함
    public enum ArtPivot {
        Center,
        Bottom
    }

    public enum PartFit {
        // 콜라이더·스케일·그리기 방식은 원본(또는 씬 오버라이드) 유지
        SpriteOnly,

        // 스프라이트 + BoxCollider2D 1×1(중심 원점)
        OneCell,

        // 스케일 1로 리셋 + 콜라이더(Box/Capsule)를 그림 범위에 맞춤
        ArtBounds,

        // 스케일 1로 리셋 + 원래 가로 길이만큼 Tiled. 세로는 그림 높이, 콜라이더는 그린 범위
        TileOriginalWidth,

        // 씬마다 크기 다른 것(문). Variant는 스케일 1, Tiled(Continuous) 한 장 크기
        // Rebind는 씬 Tiled 크기·콜라이더를 되돌리지 않고 월드 크기가 유지되게 스케일 1 기준으로 환산
        TiledKeepSceneSize
    }

    // Bottom이면 그림 아랫변을 칸 아랫변에
    public enum PlaceAnchor {
        Center,
        Bottom
    }

    // 원본 스크립트는 안 고치고 Variant 오버라이드로만
    public readonly struct ComponentValue {
        public ComponentValue(string typeName, string field, float x, float y) {
            TypeName = typeName;
            Field = field;
            X = x;
            Y = y;
        }

        public string TypeName { get; }
        public string Field { get; }
        public float X { get; }
        public float Y { get; }
    }

    // 정지 그림은 StillTag 클립 첫 프레임, 없으면 SpriteName(없으면 파일 이름) 스프라이트
    // LoopTag 있으면 반복 Animator 부착(원본 스크립트가 상태를 안 바꾸는 계속 동작일 때만)
    public sealed class WorldPartSpec {
        public WorldPartSpec(string rendererPath, string artPath, ArtPivot pivot, PartFit fit,
            string stillTag = null, string loopTag = null, string spriteName = null, params ComponentValue[] values) {
            RendererPath = rendererPath ?? "";
            ArtPath = artPath;
            Pivot = pivot;
            Fit = fit;
            StillTag = stillTag;
            LoopTag = loopTag;
            SpriteName = spriteName;
            Values = values ?? new ComponentValue[0];
        }

        // ""이면 루트
        public string RendererPath { get; }
        public string ArtPath { get; }
        public ArtPivot Pivot { get; }
        public PartFit Fit { get; }
        public string StillTag { get; }
        public string LoopTag { get; }
        public string SpriteName { get; }
        public IReadOnlyList<ComponentValue> Values { get; }

        // 없으면 0. 테두리 있으면 메시 Full Rect(Tiled 필요)
        public ArtBorder Border { get; internal set; }

        public string Label => RendererPath.Length == 0 ? "(루트)" : RendererPath;
    }

    // 종류 × 월드 → 바탕 프리팹 + 그림 Variant
    // 그림 파일 없으면 빈칸(원본 유지). 그림 넣고 메뉴 재실행하면 연결
    public sealed class WorldObjectCell {
        public WorldObjectCell(WorldObjectKind kind, int world, string variantPath, string basePath, PlaceAnchor anchor,
            params WorldPartSpec[] parts) {
            Kind = kind;
            World = world;
            VariantPath = variantPath;
            BasePath = basePath;
            Anchor = anchor;
            Parts = parts ?? new WorldPartSpec[0];
        }

        public WorldObjectKind Kind { get; }
        public int World { get; }
        public string VariantPath { get; }
        public string BasePath { get; }
        public PlaceAnchor Anchor { get; }
        public IReadOnlyList<WorldPartSpec> Parts { get; }

        // 툴 col=hazard(닿으면 죽음). Variant에 LDY StageDeathZone 트리거 자식을 붙여 분홍 블록 동작 유지
        public bool Hazard { get; internal set; }

        public IEnumerable<string> ArtPaths {
            get {
                foreach (var part in Parts)
                    if (!string.IsNullOrEmpty(part.ArtPath))
                        yield return part.ArtPath;
            }
        }

        public override string ToString() => $"{Kind} 월드{World}";
    }

    public sealed class WorldObjectKindInfo {
        public WorldObjectKindInfo(WorldObjectKind kind, string label, string newBasePath, params string[] customNames) {
            Kind = kind;
            Label = label;
            NewBasePath = newBasePath;
            CustomNames = customNames ?? new string[0];
        }

        // null이면 흰색. 인스턴스 색 오버라이드가 있으면 그쪽 우선
        public TintColor? Tint { get; internal set; }

        // 보고용
        public string ToolColor { get; internal set; }

        public WorldObjectKind Kind { get; }
        public string Label { get; }

        // 팀원 원본이 없어 LDY가 만드는 바탕. null이면 칸 BasePath가 팀원 원본
        public string NewBasePath { get; }

        // 대응표에 프리팹 없을 때(분홍 임시 블록) 이 이름으로 종류 탐색, Rebind가 "Temp_이름" 교체
        public IReadOnlyList<string> CustomNames { get; }

        public bool HasNewBase => !string.IsNullOrEmpty(NewBasePath);
    }
}
