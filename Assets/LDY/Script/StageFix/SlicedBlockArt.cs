using UnityEngine;

namespace LDY.StageFix {
    // 폐기: 투명화 블록 합치기(한 장 그림) 미사용. 이미 합친 씬이 참조 중이라 빈 클래스만 유지(삭제 금지)
    // LDY/Stage Fix/1-5 Opacity Unmerge로 칸별 블록으로 되돌리면 이 컴포넌트도 제거됨
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SlicedBlockArt : MonoBehaviour {
        [SerializeField, Min(0)] private int borderPixels = 3;
    }
}
