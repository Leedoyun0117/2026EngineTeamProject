namespace LDY.Hud {
    // 포트가 null이면 해당 요소 끔
    public interface IHudPresenter {
        void Bind(HudPorts ports);
    }

    // HudRoot가 LateUpdate마다 unscaledDeltaTime으로 호출(Alt 중에도 동작)
    public interface IHudTicker {
        void Tick(float deltaTime);
    }

    // 이벤트 없는 팀원 상태를 프레임마다 폴링하는 어댑터
    public interface IHudRefreshable {
        void Refresh();
    }
}
