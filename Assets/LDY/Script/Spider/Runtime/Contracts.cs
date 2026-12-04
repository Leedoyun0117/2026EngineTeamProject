using UnityEngine;

namespace LDY.Spider {
    public interface ISeverable {
        void Sever();
    }

    // 곰덫이 몸에 닿았을 때 죽는 쪽. 다리(ISeverable)를 먼저 찾고, 없을 때만 이쪽을 찾는다.
    public interface ITrapVictim {
        bool CanBeCrushed { get; }
        // 곰덫 트리거가 닿았을 때 이 곰덫으로 부술지 묻는다(예: 벌집은 아래 끝이 곰덫 윗면까지 내려왔을 때만). false면 곰덫은 작동하지 않는다.
        bool AcceptsTrap(Collider2D trapTrigger);
        void Crush();
    }

    public interface IPlayerLocator {
        bool TryGetX(out float x);
        bool TryGetPosition(out float x, out float y);
    }
}
