using System;
using System.Collections.Generic;
using JJB.Script.Player;
using JJB.Script.Player.Interface;
using LDY.Flow;
using LDY.Hud.Adapters;
using LDY.Hud.Core;
using LDY.PlayerLocate;
using LDY.Script;
using TMPro;
using UnityEngine;

namespace LDY.Hud {
    // F키 상호작용 안내("[F] 로프 잡기" / "[F] 놓기"). 씬·프리팹은 건드리지 않는다: 런타임에 스스로 생기고,
    // HUD의 능력 흡수 말풍선(AbsorbTooltip)을 복제해 같은 모양·같은 자리 규칙(대상 위 가운데, 흡수와 겹치면 위로)을 쓴다.
    // 대상 판정은 지빈 JJBPlayerInteract와 같은 원·레이어·IInteract 기준을 읽기만 한다(그 코드는 고치지 않는다).
    [DefaultExecutionOrder(1000)]
    public sealed class InteractPromptDriver : MonoBehaviour {
        private const float LookupInterval = 0.5f;
        private const float StackGap = 2f;

        private static readonly PrivateField<Transform> InteractPoint =
            PrivateField<Transform>.Find(typeof(JJBPlayerInteract), "interactPoint");
        private static readonly PrivateField<LayerMask> InteractLayer =
            PrivateField<LayerMask>.Find(typeof(JJBPlayerInteract), "objectLayer");
        private static readonly PrivateField<float> InteractSize =
            PrivateField<float>.Find(typeof(JJBPlayerInteract), "interactSize");

        private readonly List<Collider2D> _hits = new List<Collider2D>();
        private readonly List<string> _typeNames = new List<string>(4);
        private readonly Dictionary<Type, string> _idleCaption = new Dictionary<Type, string>();
        private GameObject _player;
        private JJBPlayerInteract _interact;
        private PlayerRopeSlot _ropeSlot;
        private PlayerInputLock _lock;
        private PlayerDeath _death;
        private AbsorbPresenter _absorb;
        private UiWorldAnchor _anchor;
        private RectTransform _bubble;
        private TMP_Text _captionLabel;
        private string _shownCaption;
        private float _lookupTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() {
            if (FindFirstObjectByType<InteractPromptDriver>() != null)
                return;

            var go = new GameObject("[LDY InteractPrompt]");
            DontDestroyOnLoad(go);
            go.AddComponent<InteractPromptDriver>();
        }

        private void LateUpdate() {
            Lookup(Time.unscaledDeltaTime);
            if (_anchor == null || _player == null || _interact == null) {
                Hide();
                return;
            }

            var flow = SceneFlow.Instance;
            if (flow == null) {
                Hide();
                return;
            }

            var holding = _ropeSlot != null && _ropeSlot.Slot.IsHolding;
            var target = holding ? null : FindTarget();
            var menu = PauseMenu.Instance;
            var snapshot = new InteractSnapshot(flow.InStage, IsInputLocked(), menu != null && menu.IsOpen,
                flow.IsBusy || flow.StageEnding, TimeFreeze.IsFrozen, target != null, holding);
            if (!InteractPromptRules.ShouldShow(snapshot)) {
                Hide();
                return;
            }

            SetCaption(CaptionFor(target, holding));
            Place();
        }

        private void OnDestroy() {
            if (_anchor != null)
                Destroy(_anchor.gameObject);
        }

        // 플레이어와 HUD(흡수 말풍선)를 느리게 다시 찾는다. 씬이 바뀌면 HUD가 새로 생기므로 복제본도 새로 만든다.
        private void Lookup(float deltaTime) {
            if (_player != null && _interact != null && _anchor != null)
                return;

            _lookupTimer -= deltaTime;
            if (_lookupTimer > 0f)
                return;

            _lookupTimer = LookupInterval;
            if (_player == null || _interact == null) {
                _player = PrimaryPlayerLocator.Find(this);
                _interact = null;
                _lock = null;
                _death = null;
                _ropeSlot = null;
                if (_player != null) {
                    _player.TryGetComponent(out _interact);
                    _player.TryGetComponent(out _ropeSlot);
                }
            }

            if (_anchor == null)
                BuildPrompt();
        }

        private void BuildPrompt() {
            if (_absorb == null)
                _absorb = FindFirstObjectByType<AbsorbPresenter>();
            var source = _absorb != null ? _absorb.Tooltip : null;
            if (source == null)
                return;

            var clone = Instantiate(source.gameObject, source.transform.parent, false);
            clone.name = "InteractPrompt";
            _anchor = clone.GetComponent<UiWorldAnchor>();
            _bubble = clone.transform.childCount > 0 ? clone.transform.GetChild(0) as RectTransform : null;
            _captionLabel = null;
            foreach (var label in clone.GetComponentsInChildren<TMP_Text>(true))
                if (label.name == "Caption")
                    _captionLabel = label;

            var glyph = clone.GetComponentInChildren<KeyGlyphLabel>(true);
            if (glyph != null)
                glyph.Bind(HudKey.Interact);
            _shownCaption = null;
            _anchor.Hide();
        }

        private bool IsInputLocked() {
            if (_lock == null)
                _player.TryGetComponent(out _lock);
            if (_death == null)
                _player.TryGetComponent(out _death);
            return (_lock != null && _lock.Lock.IsLocked) || (_death != null && _death.IsDying);
        }

        // JJBPlayerInteract.FindTarget과 같은 조건: interactPoint 원 안, objectLayer, 부모 쪽 IInteract.
        private Component FindTarget() {
            if (InteractPoint == null || InteractLayer == null || InteractSize == null)
                return null;

            var point = InteractPoint.Read(_interact);
            if (point == null)
                return null;

            var filter = new ContactFilter2D {
                useLayerMask = true,
                layerMask = InteractLayer.Read(_interact),
                useTriggers = Physics2D.queriesHitTriggers
            };
            Physics2D.OverlapCircle(point.position, InteractSize.Read(_interact), filter, _hits);
            foreach (var hit in _hits) {
                if (hit == null)
                    continue;

                if (hit.GetComponentInParent<IInteract>() is Component interactable && interactable != null) {
                    // 점등 전의 스위치처럼 지금은 안내를 숨겨야 하는 대상은 건너뛴다.
                    if (interactable is IInteractGate gate && !gate.PromptAvailable)
                        continue;
                    return interactable;
                }
            }

            return null;
        }

        private string CaptionFor(Component target, bool holding) {
            if (holding || target == null)
                return InteractVerbTable.Resolve(null, holding);

            var type = target.GetType();
            if (_idleCaption.TryGetValue(type, out var cached))
                return cached;

            _typeNames.Clear();
            for (var t = type; t != null && t != typeof(MonoBehaviour); t = t.BaseType)
                _typeNames.Add(t.Name);
            var caption = InteractVerbTable.Resolve(_typeNames, false);
            _idleCaption[type] = caption;
            return caption;
        }

        private void SetCaption(string caption) {
            if (_captionLabel == null || _shownCaption == caption)
                return;

            _shownCaption = caption;
            _captionLabel.text = caption;
        }

        // 플레이어 머리 위 가운데(흡수 말풍선과 같은 규칙: 대상 위 가운데). 흡수 말풍선과 겹치면 그 위로 올린다.
        private void Place() {
            _anchor.ShowAbove(WorldBounds.Of(_player));
            if (_absorb == null || _absorb.Tooltip == null || _bubble == null)
                return;

            var absorbAnchor = _absorb.Tooltip;
            var absorbBubble = absorbAnchor.transform.childCount > 0 ? absorbAnchor.transform.GetChild(0) as RectTransform : null;
            if (!absorbAnchor.gameObject.activeSelf || absorbBubble == null)
                return;

            var mine = (RectTransform)_anchor.transform;
            var other = (RectTransform)absorbAnchor.transform;
            var y = PromptStacker.ResolveY(mine.localPosition.x, mine.localPosition.y, _bubble.rect.width, _bubble.rect.height,
                true, other.localPosition.x, other.localPosition.y, absorbBubble.rect.width, absorbBubble.rect.height, StackGap);
            if (!Mathf.Approximately(y, mine.localPosition.y))
                mine.localPosition = new Vector3(mine.localPosition.x, PixelSnap.Snap(y), 0f);
        }

        private void Hide() {
            if (_anchor != null)
                _anchor.Hide();
        }
    }
}
