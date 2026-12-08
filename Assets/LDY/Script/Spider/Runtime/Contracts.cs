using UnityEngine;

namespace LDY.Spider {
    public interface ISeverable {
        void Sever();
    }

    // 다리(ISeverable)를 먼저 찾고 없을 때만 이쪽
    public interface ITrapVictim {
        bool CanBeCrushed { get; }
        // 예: 벌집은 아래 끝이 곰덫 윗면까지 내려왔을 때만 true. false면 곰덫 미작동
        bool AcceptsTrap(Collider2D trapTrigger);
        void Crush();
    }

    public interface IPlayerLocator {
        bool TryGetX(out float x);
        bool TryGetPosition(out float x, out float y);
    }
}
