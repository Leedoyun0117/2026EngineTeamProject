using System;
using UnityEngine;

namespace LDY.Script {
    public interface IMenuAction {
        void Execute();
    }

    // 보조 화면 열림, 시작 전환 진행 등 메뉴 실행 차단 상태
    public interface IMenuBlocker {
        bool Blocking { get; }
    }

    public interface IMenuGate {
        bool CanExecute { get; }
    }

    public interface IButtonInput {
        bool Pressed { get; }
    }

    // 쓰는 동안에만 켜 두는 입력
    public interface IToggleableButtonInput : IButtonInput {
        void Enable();
        void Disable();
    }

    // 대상이 자기 강조 방법을 앎(docs/IHighlightable-proposal.md)
    public interface IHighlightable {
        void SetHighlighted(bool highlighted);
    }

    // MenuSelector가 고르고 실행하는 대상. MenuIcon이 구현
    public interface IMenuTarget : IHighlightable {
        bool IsUsable(IMenuGate gate);
        void Execute();
    }

    // 플레이어가 올라서서 고르는 대상
    public interface IStandTarget : IMenuTarget {
        bool IsStoodOn(Collider2D body);
    }

    // 플레이어 발판 방식·커서 hover 방식이 각각 구현
    public interface IMenuTargetFinder {
        IMenuTarget Find();
    }

    // 게임 시작 이후 화면으로 넘어가는 훅.
    public interface ISceneLoader {
        void LoadGameScene();
    }

    public interface ISubScreen {
        void Open();
        void Close();
    }

    // true 반환 = ESC 소비라 화면 안 닫음
    public interface ISubScreenCancelHandler {
        bool HandleCancel();
    }

    public interface IMonitorSpace {
        bool PointerInside { get; }

        // 화면 밖이면 가장자리로 clamp + inside만 false
        Vector2 ScreenToContentWorld(Vector2 screenPosition, out bool inside);
    }

    // 창의 행 이동이 Jump 입력을 대신 쓰는 동안 물리 점프 차단
    public interface IJumpBlock {
        void SetJumpBlocked(bool blocked);
    }

    // 손 오브젝트 등 후속 연출 구독용 확장 지점
    public interface IDeskMouse {
        Vector2 Position { get; }
        event Action<Vector2> Moved;
    }
}