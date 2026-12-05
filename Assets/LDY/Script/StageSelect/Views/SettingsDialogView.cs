using System;
using System.Collections.Generic;
using LDY.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.StageSelect {
    // 설정.ini 창: 음량 3개 + 화면 모드. 값은 바로 적용·저장된다(타이틀 설정창과 같은 저장소).
    public sealed class SettingsDialogView : MonoBehaviour {
        private const float Width = 264f;
        private const float Height = 174f;
        private const float LabelWidth = 64f;
        private const float RowLeft = 12f;
        private const float RowTop = 26f;
        private const float RowStep = 22f;
        private const float SliderWidth = 140f;

        private readonly Dictionary<VolumeKind, (Slider slider, TextMeshProUGUI value)> _rows =
            new Dictionary<VolumeKind, (Slider, TextMeshProUGUI)>();

        // 키보드로 고르는 줄: 전체 음량, 배경음, 효과음, 화면 모드, 타이머 표시, 닫기 버튼
        public const int FocusCount = 6;
        private const int ScreenRow = 3;
        private const int TimerRow = 4;
        private const int CloseRow = 5;
        private const float VolumeKeyStep = 0.1f;

        private readonly Image[] _marks = new Image[FocusCount];
        private readonly TextMeshProUGUI[] _focusLabels = new TextMeshProUGUI[FocusCount];
        private readonly VolumeKind[] _rowKinds = { VolumeKind.Master, VolumeKind.Bgm, VolumeKind.Sfx };

        private UiSkin _skin;
        private IStageSelectSettings _settings;
        private GameObject _root;
        private Image _fullScreen;
        private Image _windowed;
        private Image _timerOn;
        private Image _timerOff;
        private TextMeshProUGUI _okCaption;
        private UiFactory _factory;
        private RectTransform _window;
        private int _focus = -1;

        public bool IsOpen => _root != null && _root.activeSelf;
        public event Action Closed;

        // 키보드 포커스 줄(-1이면 표시 없음). 마우스만 쓰는 선택 화면은 부르지 않아 모양이 그대로다.
        public int Focus => _focus;

        public void SetFocus(int index) {
            _focus = index < 0 ? -1 : Mathf.Min(index, FocusCount - 1);
            for (var i = 0; i < FocusCount; i++) {
                if (_marks[i] == null) continue;
                var on = i == _focus;
                _marks[i].color = on ? _skin.selection : Color.clear;
                if (_focusLabels[i] != null) _focusLabels[i].color = on ? _skin.selectionText : _skin.text;
            }
        }

        public void MoveFocus(int direction) =>
            SetFocus((_focus + direction + FocusCount * 2) % FocusCount);

        // 왼쪽(-1)/오른쪽(+1). 음량 줄은 한 칸(10%), 화면 모드 줄은 전체 화면/창 모드 전환
        public void AdjustFocused(int direction) {
            if (_focus >= 0 && _focus < _rowKinds.Length) {
                var slider = _rows[_rowKinds[_focus]].slider;
                slider.value = Mathf.Clamp01(Mathf.Round(slider.value / VolumeKeyStep) * VolumeKeyStep +
                                             Mathf.Sign(direction) * VolumeKeyStep);
            }
            else if (_focus == ScreenRow) {
                SetScreenMode(direction > 0 ? false : true);
            }
            else if (_focus == TimerRow) {
                SetTimerShown(direction < 0); // 왼쪽 = 켜기, 오른쪽 = 끄기 (화면 모드 줄과 같은 배치)
            }
        }

        // Enter. 화면 모드·타이머 줄은 전환, 닫기 줄은 닫는다.
        public void ActivateFocused() {
            if (_focus == ScreenRow) SetScreenMode(_settings.IsFullScreen ? false : true);
            else if (_focus == TimerRow) SetTimerShown(!_settings.ShowStageTimer);
            else if (_focus == CloseRow) Close();
        }

        public void SetCloseCaption(string caption) {
            if (_okCaption != null) _okCaption.text = caption;
        }

        // 닫힘 알림 없이 숨긴다(바깥이 창 순서를 직접 관리할 때)
        public void Hide() {
            if (_root != null) _root.SetActive(false);
        }

        public void Build(UiFactory ui, IStageSelectSettings settings) {
            _skin = ui.Skin;
            _settings = settings;
            var blocker = ui.Solid("Blocker", transform, new Color(0f, 0f, 0f, 0.15f));
            blocker.raycastTarget = true;
            UiFactory.Stretch(blocker.rectTransform);
            _root = blocker.gameObject;

            var window = ui.Panel("Window", blocker.transform).rectTransform;
            window.anchorMin = window.anchorMax = window.pivot = new Vector2(0.5f, 0.5f);
            window.sizeDelta = new Vector2(Width, Height);
            window.gameObject.AddComponent<UiSlideIn>(); // 창이 열릴 때마다 위에서 내려온다
            _factory = ui;
            _window = window;
            BuildTitle(ui, window);

            AddVolume(ui, window, VolumeKind.Master, StageSelectText.MasterVolume, 0);
            AddVolume(ui, window, VolumeKind.Bgm, StageSelectText.BgmVolume, 1);
            AddVolume(ui, window, VolumeKind.Sfx, StageSelectText.SfxVolume, 2);
            AddScreenMode(ui, window, RowTop + RowStep * 3);
            AddTimerMode(ui, window, RowTop + RowStep * 4);

            var okMark = ui.Solid("Mark_Ok", window, Color.clear);
            _marks[CloseRow] = okMark;
            var ok = ui.NewButton("Ok", window, StageSelectText.Ok);
            _okCaption = ok.GetComponentInChildren<TextMeshProUGUI>();
            _focusLabels[CloseRow] = _okCaption;
            var okRect = (RectTransform)ok.transform;
            okRect.anchorMin = okRect.anchorMax = okRect.pivot = new Vector2(0.5f, 0f);
            okRect.anchoredPosition = new Vector2(0f, 8f);
            okRect.sizeDelta = new Vector2(64f, 18f);
            ok.onClick.AddListener(Close);
            // 닫기 버튼 뒤에 깔리는 포커스 바탕: 버튼보다 2px씩 크게
            UiFactory.Place(okMark.rectTransform, Width * 0.5f - 34f, Height - 8f - 18f - 2f, 68f, 22f);

            _root.SetActive(false);
        }

        // 왼쪽 아래에 버튼 하나를 더한다(선택 화면의 "조작 가이드"). 마우스 전용이라 키보드 포커스 줄(FocusCount)은 그대로다.
        // 부르지 않으면(일시정지 메뉴의 설정 창) 버튼이 없다. Build 뒤에 한 번만 부른다.
        public void AddExtraButton(string name, string caption, Action onClick) {
            if (_factory == null || _window == null || _window.Find(name) != null) return;
            var button = _factory.NewButton(name, _window, caption);
            UiFactory.Place((RectTransform)button.transform, 8f, Height - 8f - 18f, 72f, 18f);
            button.onClick.AddListener(() => onClick?.Invoke());
        }

        public void Open() {
            foreach (var pair in _rows) pair.Value.slider.SetValueWithoutNotify(_settings.GetVolume(pair.Key));
            foreach (var pair in _rows) ShowValue(pair.Key);
            ShowScreenMode();
            ShowTimerMode(_settings.ShowStageTimer);
            _root.SetActive(true);
        }

        public void Close() {
            if (!IsOpen) return;
            _root.SetActive(false);
            Closed?.Invoke();
        }

        private void BuildTitle(UiFactory ui, RectTransform window) {
            var bar = ui.WindowTitleBar(window, StageSelectText.SettingsTitle, out _);
            ui.TitleButton(bar.transform, WindowChrome.TitleButton.Close).onClick.AddListener(Close);
        }

        private void AddVolume(UiFactory ui, RectTransform window, VolumeKind kind, string label, int row) {
            var y = RowTop + row * RowStep;
            var mark = ui.Solid("Mark_" + kind, window, Color.clear);
            UiFactory.Place(mark.rectTransform, RowLeft - 2f, y - 1f, LabelWidth + 2f, 16f);
            _marks[row] = mark;
            var labelText = ui.NewText("Label_" + kind, window, label);
            UiFactory.Place(labelText.rectTransform, RowLeft, y, LabelWidth, 14f);
            _focusLabels[row] = labelText;

            var track = ui.Sunken("Slider_" + kind, window);
            track.raycastTarget = true;
            UiFactory.Place(track.rectTransform, RowLeft + LabelWidth, y + 2f, SliderWidth, 10f);
            var slider = track.gameObject.AddComponent<Slider>();
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.transition = Selectable.Transition.None;

            var fillArea = UiFactory.Stretch(UiFactory.Rect("FillArea", track.transform), 2f, 2f, 2f, 2f);
            var fill = ui.Solid("Fill", fillArea, _skin.selection);
            UiFactory.Stretch(fill.rectTransform);
            slider.fillRect = fill.rectTransform;

            var handleArea = UiFactory.Stretch(UiFactory.Rect("HandleArea", track.transform), 3f, 0f, 3f, 0f);
            var handle = ui.NewImage("Handle", handleArea, _skin.button, _skin.face);
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(6f, 4f);
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;

            var value = ui.NewText("Value_" + kind, window, "", null, TextAlignmentOptions.Right);
            UiFactory.Place(value.rectTransform, RowLeft + LabelWidth + SliderWidth + 4f, y, 32f, 14f);
            _rows[kind] = (slider, value);
            slider.onValueChanged.AddListener(v => {
                _settings.SetVolume(kind, v);
                ShowValue(kind);
            });
        }

        private void AddScreenMode(UiFactory ui, RectTransform window, float y) {
            var mark = ui.Solid("Mark_Screen", window, Color.clear);
            UiFactory.Place(mark.rectTransform, RowLeft - 2f, y + 1f, LabelWidth + 2f, 16f);
            _marks[ScreenRow] = mark;
            var labelText = ui.NewText("Label_Screen", window, StageSelectText.ScreenMode);
            UiFactory.Place(labelText.rectTransform, RowLeft, y + 2f, LabelWidth, 14f);
            _focusLabels[ScreenRow] = labelText;
            _fullScreen = ModeButton(ui, window, StageSelectText.FullScreen, RowLeft + LabelWidth, y,
                () => SetScreenMode(true));
            _windowed = ModeButton(ui, window, StageSelectText.Windowed, RowLeft + LabelWidth + 72f, y,
                () => SetScreenMode(false));
        }

        private void AddTimerMode(UiFactory ui, RectTransform window, float y) {
            var mark = ui.Solid("Mark_Timer", window, Color.clear);
            UiFactory.Place(mark.rectTransform, RowLeft - 2f, y + 1f, LabelWidth + 2f, 16f);
            _marks[TimerRow] = mark;
            var labelText = ui.NewText("Label_Timer", window, StageSelectText.StageTimer);
            UiFactory.Place(labelText.rectTransform, RowLeft, y + 2f, LabelWidth, 14f);
            _focusLabels[TimerRow] = labelText;
            _timerOn = ModeButton(ui, window, StageSelectText.TimerOn, RowLeft + LabelWidth, y, () => SetTimerShown(true));
            _timerOff = ModeButton(ui, window, StageSelectText.TimerOff, RowLeft + LabelWidth + 72f, y,
                () => SetTimerShown(false));
        }

        private Image ModeButton(UiFactory ui, RectTransform window, string caption, float x, float y, Action onClick) {
            var button = ui.NewButton("Mode_" + caption, window, caption);
            UiFactory.Place((RectTransform)button.transform, x, y, 68f, 18f);
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => onClick());
            return button.GetComponent<Image>();
        }

        private void SetScreenMode(bool fullScreen) {
            _settings.SetFullScreen(fullScreen);
            ShowScreenMode(fullScreen);
        }

        private void SetTimerShown(bool shown) {
            _settings.SetShowStageTimer(shown);
            ShowTimerMode(shown);
        }

        private void ShowTimerMode(bool shown) {
            _timerOn.sprite = shown ? _skin.buttonPressed : _skin.button;
            _timerOff.sprite = shown ? _skin.button : _skin.buttonPressed;
        }

        private void ShowValue(VolumeKind kind) {
            var (slider, value) = _rows[kind];
            value.text = Mathf.RoundToInt(slider.value * 100f) + "%";
        }

        private void ShowScreenMode() => ShowScreenMode(_settings.IsFullScreen);

        // 화면 모드 변경은 다음 프레임에 반영돼서 누른 값으로 바로 표시한다.
        private void ShowScreenMode(bool fullScreen) {
            _fullScreen.sprite = fullScreen ? _skin.buttonPressed : _skin.button;
            _windowed.sprite = fullScreen ? _skin.button : _skin.buttonPressed;
        }
    }
}
