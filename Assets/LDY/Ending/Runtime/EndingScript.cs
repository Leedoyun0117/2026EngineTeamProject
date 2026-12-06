using UnityEngine;

namespace LDY.Ending {
    // 엔딩에 나오는 글 전부. 코드에는 문구를 두지 않는다. LDY/Ending/Create Ending Assets 메뉴가 처음 한 번 채운다.
    [CreateAssetMenu(menuName = "LDY/Ending/Ending Script", fileName = "EndingScript")]
    public sealed class EndingScript : ScriptableObject {
        [Header("복원 창")]
        [Tooltip("창 제목")] public string windowTitle;
        [Tooltip("진행 막대 위 문구")] public string restoringCaption;
        [Tooltip("막대가 100%가 된 뒤 문구. 비우면 위 문구를 그대로 둔다")] public string restoredCaption;

        [Header("글")]
        [Tooltip("캐릭터가 나타난 뒤 첫 줄")] [TextArea(1, 3)] public string line1;
        [Tooltip("둘째 줄")] [TextArea(1, 3)] public string line2;
        [Tooltip("포인터가 캐릭터로 바뀐 뒤 마지막 줄")] [TextArea(1, 3)] public string line3;

        [Header("안내")]
        [Tooltip("오른쪽 아래 건너뛰기 안내")] public string skipHint;
    }
}
