using UnityEngine;

namespace LDY.Piston {
    // 피스톤 그림을 한 곳에 모은다. 원본 그림을 바꾸고 'Create Piston Prefabs'를 다시 실행하면 윗변 피벗 사본과 프리팹이 갱신된다.
    [CreateAssetMenu(menuName = "LDY/Piston/Piston Art", fileName = "PistonArt")]
    public sealed class PistonArt : ScriptableObject {
        [Tooltip("머리 한 칸. Sprite Border(위 파란 줄·아래 줄무늬)를 두고 Tiled(Continuous)로 머리 크기만큼 반복")]
        public Sprite headSource;

        [Tooltip("기둥. Tiled로 천장 고정부에서 머리 윗면까지 반복")]
        public Sprite rodSource;

        [Tooltip("천장 고정부. 천장 면에 한 번 놓는다")]
        public Sprite mountSource;

        [Tooltip("메뉴가 머리 원본 스프라이트에 넣는 Sprite Border(픽셀, x=왼 y=아래 z=오른 w=위)")]
        public Vector4 headBorder = new Vector4(8f, 8f, 8f, 8f);

        [Tooltip("그림 한 칸(1유닛)의 픽셀 수. 사본은 이 값을 PPU로 쓴다")]
        [Min(1f)] public float pixelsPerCell = 40f;

        public int sortingOrder = 4;

        [Header("메뉴가 만드는 윗변 피벗 사본(직접 고치지 않음)")]
        public Sprite headBaked;
        public Sprite rodBaked;
        public Sprite mountBaked;
    }
}
