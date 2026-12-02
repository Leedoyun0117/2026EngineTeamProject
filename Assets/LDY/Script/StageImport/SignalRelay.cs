using System.Collections.Generic;
using LDY.StageImport.Core;
using UnityEngine;

namespace LDY.StageImport {
    // 신호 중계. 빈 오브젝트에 붙여 버튼·레버의 door(ButtonBox는 receiver)에 이 오브젝트를 넣는다.
    // 버튼이 이 오브젝트를 끄면(OnDisable) hideOnPress 묶음을 끄고 showOnPress 묶음을 켠다. 다시 켜면(OnEnable) 반대로 돌린다.
    // 이 오브젝트가 두 묶음의 자식이면 안 된다(자기가 꺼질 때 같이 꺼짐). HES 버튼 코드는 건드리지 않는다.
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
            // 씬을 내리거나 끝낼 때 꺼지는 것은 눌림이 아니다.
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
