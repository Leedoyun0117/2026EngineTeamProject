using System;
using System.Collections.Generic;
using UnityEngine;

namespace LDY.KeyGuide {
    [Serializable]
    public sealed class KeyGuideSlide {
        public string title;
        [TextArea(2, 5)] public string description;

        [Tooltip("키 모양 상자로 보일 글자들 (예: A, D, Space)")]
        public List<string> keyLabels = new List<string>();

        [Tooltip("비워 두면 그림 칸을 숨긴다. 나중에 그림만 끼우면 된다.")]
        public Sprite picture;
    }

    // 첫 실행 키 가이드의 내용과 화면 문구. 코드에는 문구가 없다.
    // Resources/LDY/KeyGuide/KeyGuideData.asset (메뉴 LDY/Title/Key Guide Setup (Apply)가 만든다)
    [CreateAssetMenu(menuName = "LDY/Title/KeyGuideData", fileName = "KeyGuideData")]
    public sealed class KeyGuideData : ScriptableObject {
        public const string ResourcePath = "LDY/KeyGuide/KeyGuideData";

        [Header("창")] public string windowTitle;
        public string closeCaption;

        [Tooltip("처음 실행 때, 끝까지 보기 전에 보이는 안내")] public string firstRunHint;

        [Tooltip("처음 실행 때, 마지막 장에서 보이는 안내")] public string firstRunEndHint;

        [Tooltip("설정 창에서 다시 열었을 때 보이는 안내")] public string reviewHint;

        [Header("슬라이드")] public List<KeyGuideSlide> slides = new List<KeyGuideSlide>();

        public int Count => slides != null ? slides.Count : 0;
    }
}
