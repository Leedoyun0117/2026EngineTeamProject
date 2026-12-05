using UnityEngine;

namespace LDY.StageFix {
    // 폐기: 투명화 블록 합치기(한 장 그림)는 쓰지 않는다. 이미 합친 씬이 이 컴포넌트를 참조하므로 클래스만 남겨 두며 아무 일도 하지 않는다.
    // LDY/Stage Fix/1-5 Opacity Unmerge 로 칸별 블록으로 되돌리면 이 컴포넌트도 사라진다.
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SlicedBlockArt : MonoBehaviour {
        [SerializeField, Min(0)] private int borderPixels = 3;
    }
}
