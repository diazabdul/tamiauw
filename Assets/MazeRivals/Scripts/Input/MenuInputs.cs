using System.Collections.Generic;
using UnityEngine;

// Menggabungkan beberapa sumber input menu: sumber pertama yang aktif di frame ini yang dipakai.
public class CompositeMenuInput : IMenuInput
{
    readonly List<IMenuInput> _sources = new List<IMenuInput>();

    public CompositeMenuInput(params IMenuInput[] sources)
    {
        foreach (var s in sources)
        {
            // Referensi komponen Unity yang belum diisi bernilai "null palsu", jadi dicek lewat UnityEngine.Object.
            if (s == null || (s is Object unityObj && unityObj == null)) continue;
            _sources.Add(s);
        }
    }

    public int HorizontalStep
    {
        get
        {
            foreach (var s in _sources)
                if (s.HorizontalStep != 0) return s.HorizontalStep;
            return 0;
        }
    }

    public int VerticalStep
    {
        get
        {
            foreach (var s in _sources)
                if (s.VerticalStep != 0) return s.VerticalStep;
            return 0;
        }
    }

    public bool ConfirmPressed
    {
        get
        {
            foreach (var s in _sources)
                if (s.ConfirmPressed) return true;
            return false;
        }
    }

    public bool BackPressed
    {
        get
        {
            foreach (var s in _sources)
                if (s.BackPressed) return true;
            return false;
        }
    }
}

// Tombol keyboard bersama (bukan milik pemain tertentu): Enter/Space konfirmasi, Esc kembali.
public class SharedKeyboardMenuInput : IMenuInput
{
    public int HorizontalStep => 0;
    public int VerticalStep => 0;
    public bool ConfirmPressed => Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
    public bool BackPressed => Input.GetKeyDown(KeyCode.Escape);
}
