using System.Collections.Generic;

namespace LDY.StageImport.Core {
    // 월드마다 그림이 달라야 하는 오브젝트 종류. 새 종류는 여기와 WorldObjectMap 표에만 더한다.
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

        // 신호가 가면 나타나는 블록(HES SwitchToVisibleDoor, 태그 Visible). 그림은 같은 월드의 신호 블록과 같다.
        AppearBlock
    }

    // 9-슬라이스 테두리(픽셀). Tiled로 늘려도 테두리는 한 번만 그려진다.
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

    // 0~1 RGB. SpriteRenderer.color(곱하기)로 흰 그림에 종류 색을 입힌다.
    public readonly struct TintColor {
        public TintColor(float r, float g, float b) {
            R = r;
            G = g;
            B = b;
        }

        public float R { get; }
        public float G { get; }
        public float B { get; }

        // 툴 팔레트 원색(#rrggbb)을 흰색 쪽으로 amount(0~1)만큼 섞는다. 원색 그대로 곱하면 그림 명암이 뭉개져서.
        public static TintColor Lighten(string hex, float amount) {
            var h = hex.TrimStart('#');
            float C(int i) => System.Convert.ToInt32(h.Substring(i, 2), 16) / 255f;
            float Mix(float c) => (float)System.Math.Round((c + (1f - c) * amount) * 255f) / 255f;
            return new TintColor(Mix(C(0)), Mix(C(2)), Mix(C(4)));
        }

        public string Hex => $"#{To255(R):X2}{To255(G):X2}{To255(B):X2}";
        private static int To255(float v) => (int)System.Math.Round(v * 255f);
    }

    // Aseprite 그림의 기본 피벗(캔버스 기준). 같은 그림을 두 칸이 쓰면 피벗이 같아야 한다.
    public enum ArtPivot {
        Center,
        Bottom
    }

    // 그림이 부품(렌더러)을 채우는 방식.
    public enum PartFit {
        // 스프라이트만 바꾼다. 콜라이더·스케일·그리기 방식은 원본(또는 씬 오버라이드) 그대로.
        SpriteOnly,

        // 상자: 스프라이트 + BoxCollider2D 한 칸(1×1, 중심 원점).
        OneCell,

        // 스케일을 1로 되돌리고 콜라이더(Box/Capsule)를 그림 범위에 맞춘다.
        ArtBounds,

        // 스케일을 1로 되돌리고 원래 가로 길이만큼 Tiled로 잇는다. 세로는 그림 높이, 콜라이더는 그린 범위.
        TileOriginalWidth,

        // 크기가 씬마다 다른 것(문). Variant는 스케일 1, Tiled(Continuous) 그림 한 장 크기.
        // Rebind는 씬에 남은 Tiled 크기·콜라이더를 되돌리지 않고, 월드 크기가 그대로이도록 스케일 1 기준으로 환산해 유지한다.
        TiledKeepSceneSize
    }

    // 임포터·Rebind가 칸에 놓을 때 맞추는 기준. Bottom이면 그림 아랫변을 칸 아랫변에 둔다.
    public enum PlaceAnchor {
        Center,
        Bottom
    }

    // Variant 안 컴포넌트의 Vector2 필드 값(원본 스크립트는 고치지 않고 Variant 오버라이드로만).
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

    // 렌더러 하나에 입힐 그림. 정지 그림은 StillTag 클립의 첫 프레임, 없으면 SpriteName(없으면 파일 이름) 스프라이트.
    // LoopTag가 있으면 그 태그를 반복하는 Animator를 붙인다(원본 스크립트가 상태를 바꾸지 않는 계속 동작일 때만).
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

        // 프리팹 루트 기준 경로. ""이면 루트.
        public string RendererPath { get; }
        public string ArtPath { get; }
        public ArtPivot Pivot { get; }
        public PartFit Fit { get; }
        public string StillTag { get; }
        public string LoopTag { get; }
        public string SpriteName { get; }
        public IReadOnlyList<ComponentValue> Values { get; }

        // 그림 임포트 때 넣을 9-슬라이스 테두리(없으면 0). 테두리가 있으면 메시를 Full Rect로 만든다(Tiled 필요).
        public ArtBorder Border { get; internal set; }

        public string Label => RendererPath.Length == 0 ? "(루트)" : RendererPath;
    }

    // 표의 한 칸: 종류 × 월드 → 어떤 프리팹을 바탕으로 어떤 그림을 입힌 Variant.
    // 그림 파일이 아직 없으면 빈칸이다(원본 유지). 그림만 넣고 메뉴를 다시 실행하면 연결된다.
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

        // 툴에서 col=hazard(닿으면 죽음)였던 것. Variant에 LDY StageDeathZone 트리거 자식을 붙여 분홍 블록의 동작을 잇는다.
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

    // 종류 하나의 공통 정보.
    public sealed class WorldObjectKindInfo {
        public WorldObjectKindInfo(WorldObjectKind kind, string label, string newBasePath, params string[] customNames) {
            Kind = kind;
            Label = label;
            NewBasePath = newBasePath;
            CustomNames = customNames ?? new string[0];
        }

        // 종류 기본 색(SpriteRenderer.color). null이면 흰색 그대로. 인스턴스에 색 오버라이드가 있으면 그쪽이 이긴다.
        public TintColor? Tint { get; internal set; }

        // Tint를 만든 툴 팔레트 원색(보고용).
        public string ToolColor { get; internal set; }

        public WorldObjectKind Kind { get; }
        public string Label { get; }

        // 팀원 원본 프리팹이 없어 LDY가 새로 만드는 바탕 프리팹. null이면 칸의 BasePath가 팀원 원본이다.
        public string NewBasePath { get; }

        // custom 대응표 이름. 대응표에 프리팹이 없을 때(분홍 임시 블록) 이 이름으로 종류를 찾고, Rebind가 "Temp_이름"을 바꾼다.
        public IReadOnlyList<string> CustomNames { get; }

        public bool HasNewBase => !string.IsNullOrEmpty(NewBasePath);
    }
}
