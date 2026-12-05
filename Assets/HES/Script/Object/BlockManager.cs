using System.Collections.Generic;
using JJB.Script;
using UnityEngine;

namespace HES.Script.Object {
    public class BlockManager : MonoSingleton<BlockManager> {
        [SerializeField] private List<Block> blocks;
        [SerializeField] private List<GameObject> realReceiver;
        
        private void OnRealRun(bool isPressed) {
            foreach (var item in realReceiver) item.SetActive(isPressed);
        }
    }
}