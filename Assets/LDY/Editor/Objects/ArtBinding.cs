using System;
using System.Collections.Generic;
using UnityEngine;

namespace LDY.ObjectsEditor {
    // 프리팹 → 스프라이트 연결 표. Bind Art 메뉴가 읽는다. ownerApproved에 든 팀원 프리팹만 원본을 직접 고친다.
    internal sealed class ArtBinding : ScriptableObject {
        public const string AssetPath = "Assets/LDY/Data/ArtBinding.asset";

        [Serializable]
        public sealed class Entry {
            [Tooltip("그림을 입힐 프리팹(원본)")]
            public GameObject prefab;

            [Tooltip("입힐 스프라이트(애니메이션이면 첫 프레임)")]
            public Sprite sprite;

            [Tooltip("SpriteRenderer가 루트가 아닐 때 루트 기준 자식 경로. 비우면 루트")]
            public string rendererPath;

            [Tooltip("켜면 Sliced로 바꾸고 size는 그대로 둔다(9-slice 그림)")]
            public bool nineSlice;

            [Tooltip("켜면 원래 콜라이더가 옛 스프라이트와 같은 크기였을 때만 새 스프라이트 bounds에 맞춘다")]
            public bool fitCollider = true;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        [Tooltip("원본 프리팹을 직접 고쳐도 되는 팀원 프리팹. 처음엔 비어 있다(소유자 확인 후 채운다)")]
        [SerializeField] private List<GameObject> ownerApproved = new List<GameObject>();

        public List<Entry> Entries => entries;
        public List<GameObject> OwnerApproved => ownerApproved;
    }
}
