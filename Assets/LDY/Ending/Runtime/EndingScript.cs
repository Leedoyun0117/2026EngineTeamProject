using System;
using System.Collections.Generic;
using UnityEngine;

namespace LDY.Ending {
    // 크레딧 뒤에 붙는 항목(역할 + 줄들). 예: 배경음악 출처
    [Serializable]
    public sealed class ExtraCredit {
        [Tooltip("역할 (예: 배경음악)")] public string role;
        [Tooltip("이 역할 아래 줄들(이름, 출처, 라이선스 등)")] public string[] lines = Array.Empty<string>();
    }

    // 크레딧 문구 전부 여기서 관리(코드엔 문구 없음). Create Ending Assets 메뉴가 빈 칸만 1회 채움
    // 팀 크레딧 본문은 CreditData(EndingSettings.creditData), extraCredits는 그 뒤에 붙음
    [CreateAssetMenu(menuName = "LDY/Ending/Ending Script", fileName = "EndingScript")]
    public sealed class EndingScript : ScriptableObject {
        [Tooltip("크레딧 창의 제목표시줄")] public string windowTitle;
        [Tooltip("크레딧 맨 위 제목")] public string creditsTitle;
        [Tooltip("CreditData 뒤에 덧붙이는 항목")] public List<ExtraCredit> extraCredits = new List<ExtraCredit>();
        [Tooltip("크레딧 맨 끝 한 줄")] public string thanksLine;
        [Tooltip("오른쪽 아래 건너뛰기 안내")] public string skipHint;
    }
}
