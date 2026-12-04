namespace LDY.Spider {
    public interface ISeverable {
        void Sever();
    }

    // 곰덫이 몸에 닿았을 때 죽는 쪽. 다리(ISeverable)를 먼저 찾고, 없을 때만 이쪽을 찾는다.
    public interface ITrapVictim {
        bool CanBeCrushed { get; }
        void Crush();
    }

    public interface IPlayerLocator {
        bool TryGetX(out float x);
        bool TryGetPosition(out float x, out float y);
    }
}
