using System.Collections.Generic;
using LDY.StageImport.Core;
using UnityEngine;

namespace LDY.StageImport {
    // 빈 오브젝트에 붙이고 버튼·레버 door(ButtonBox는 receiver)에 이 오브젝트를 넣음
    // 버튼이 끄면(OnDisable) hideOnPress 끔 + showOnPress 켬, 다시 켜면(OnEnable) 반대
    // 주의: 두 묶음의 자식이면 안 됨(자기도 같이 꺼짐). HES 버튼 코드는 수정 안 함
    public sealed class SignalRelay : MonoBehaviour {
        [SerializeField] private List<GameObject> hideOnPress = new List<GameObject>();
        [SerializeField] private List<GameObject> showOnPress = new List<GameObject>();

        private readonly SignalRelayState _state = new SignalRelayState();
        private bool _quitting;

        public IReadOnlyList<GameObject> HideOnPress => hideOnPress;
        public IReadOnlyList<GameObject> ShowOnPress => showOnPress;

        private void OnEnable() {
            if (_state.OnEnabled()) Apply();
        }

        private void OnDisable() {
            // 씬 언로드·종료로 꺼지는 건 눌림 아님
            if (_quitting || !gameObject.scene.isLoaded) return;
            if (_state.OnDisabled()) Apply();
        }

        private void OnApplicationQuit() => _quitting = true;

        private void Apply() {
            foreach (var group in hideOnPress)
                if (group != null)
                    group.SetActive(_state.HideGroupsActive);
            foreach (var group in showOnPress)
                if (group != null)
                    group.SetActive(_state.ShowGroupsActive);
        }
    }
}
