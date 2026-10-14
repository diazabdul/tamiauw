using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Daftar tombol yang dinavigasi IMenuInput. Sorotan memakai state "Selected" bawaan Button.
public class MenuButtonList
{
    readonly List<Button> _buttons = new List<Button>();
    int _index;

    public int Index => _index;
    public int Count => _buttons.Count;

    public void Set(IEnumerable<Button> buttons, int startIndex = 0)
    {
        _buttons.Clear();
        _buttons.AddRange(buttons);
        _index = 0;
        if (_buttons.Count == 0) return;
        _index = UnityEngine.Mathf.Clamp(startIndex, 0, _buttons.Count - 1);
        if (!IsUsable(_index)) Step(1, true);
        Highlight();
    }

    public void Step(int delta, bool silent = false)
    {
        if (delta == 0 || _buttons.Count == 0) return;
        int before = _index;
        int dir = delta > 0 ? 1 : -1;
        for (int i = 0; i < _buttons.Count; i++)
        {
            _index = (_index + dir + _buttons.Count) % _buttons.Count;
            if (IsUsable(_index)) break;
        }
        Highlight();
        if (!silent && _index != before) Sfx.Play(SfxId.UiMove);
    }

    public void Confirm()
    {
        if (_buttons.Count == 0 || !IsUsable(_index)) return;
        Sfx.Play(SfxId.UiConfirm);
        _buttons[_index].onClick.Invoke();
    }

    public void Highlight()
    {
        if (_buttons.Count == 0 || EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(_buttons[_index].gameObject);
    }

    bool IsUsable(int i) => _buttons[i] != null && _buttons[i].interactable && _buttons[i].gameObject.activeInHierarchy;
}
