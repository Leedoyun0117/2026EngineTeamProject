using UnityEngine;
using UnityEngine.Tilemaps;

namespace LDY.Stage {
    /// <summary>
    /// 투명 블록용 Tilemap에 부착. 에디터에선 반투명 마커 타일 표시,
    /// 플레이 중엔 TilemapRenderer만 꺼서 콜라이더만 남김
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TilemapRenderer))]
    public sealed class HideTilemapRendererAtRuntime : MonoBehaviour {
        private void Awake() {
            GetComponent<TilemapRenderer>().enabled = false;
        }
    }
}
