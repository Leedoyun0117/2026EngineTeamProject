using LDY.Alt.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LDY.Script {
    // 화면 영역 안으로 클램프한 마우스의 월드 좌표.
    // 카메라는 쓸 때마다 확인한다(생성 시점에 못 잡았거나 씬 전환으로 사라졌을 수 있다).
    public class MouseWorldPointer : IPointerSource {
        private readonly Transform _depthReference;
        private Camera _camera;
        private Vector2 _last;

        public MouseWorldPointer(Camera camera, Transform depthReference) {
            _camera = camera;
            _depthReference = depthReference;
            _last = depthReference.position;
        }

        public Vector2 WorldPosition {
            get {
                var mouse = Mouse.current;
                var camera = ResolveCamera();
                if (mouse == null || camera == null)
                    return _last;

                var rect = camera.pixelRect;
                var screen = mouse.position.ReadValue();
                if (!PointerMapper.TryMap(screen.x, screen.y, Screen.width, Screen.height,
                        rect.x, rect.y, rect.width, rect.height, camera.targetTexture != null,
                        out var x, out var y))
                    return _last;

                var depth = camera.WorldToScreenPoint(_depthReference.position).z;
                _last = camera.ScreenToWorldPoint(new Vector3(x, y, depth));
                return _last;
            }
        }

        private Camera ResolveCamera() {
            if (_camera != null && _camera.isActiveAndEnabled)
                return _camera;

            var main = Camera.main;
            if (main != null)
                _camera = main;
            return _camera != null && _camera.isActiveAndEnabled ? _camera : null;
        }
    }
}
