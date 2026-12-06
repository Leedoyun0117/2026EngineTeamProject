using LDY.Audio;
using LDY.Audio.Core;
using System.Collections.Generic;
using UnityEngine;

public class TriggerBoxBtn_HTY : MonoBehaviour
{
    [SerializeField] private List<GameObject> receiver;
    public int wantInt = 2;
    public string wantTag = "Player";
    public bool reverse = true;

    // 씬에 있는 모든 버튼 인스턴스 목록
    private static readonly HashSet<TriggerBoxBtn_HTY> _allButtons = new HashSet<TriggerBoxBtn_HTY>();
    // 이 버튼 위에 올라와 있는 대상(콜라이더) 목록 (다중 콜라이더 중복 카운트 방지)
    private readonly HashSet<Collider2D> _overlappingColliders = new HashSet<Collider2D>();

    public bool IsPressed => _overlappingColliders.Count > 0;

    private void OnEnable()
    {
        _allButtons.Add(this);
        _overlappingColliders.Clear();
    }

    private void OnDisable()
    {
        _allButtons.Remove(this);
        _overlappingColliders.Clear();
        ChangeActive();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(wantTag)) return;

        bool wasPressed = IsPressed;
        _overlappingColliders.Add(other);

        if (!wasPressed && IsPressed)
        {
            SfxPlayer.Play(SfxKey.ButtonPress);
        }

        ChangeActive();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag(wantTag)) return;

        bool wasPressed = IsPressed;
        _overlappingColliders.Remove(other);

        if (wasPressed && !IsPressed)
        {
            SfxPlayer.Play(SfxKey.ButtonPress);
        }

        ChangeActive();
    }

    public void ChangeActive()
    {
        _overlappingColliders.RemoveWhere(c => c == null || !c.gameObject.activeInHierarchy);

        int pressedCount = 0;
        foreach (var btn in _allButtons)
        {
            if (btn != null && btn.IsPressed)
                pressedCount++;
        }

        foreach (var item in receiver)
        {
            if (item == null) continue;

            if (reverse)
            {
                item.SetActive(pressedCount != wantInt);
            }
            else
            {
                if (pressedCount == wantInt)
                    item.SetActive(false);
            }
        }
    }
}
