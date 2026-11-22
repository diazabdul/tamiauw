using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Menambahkan strip penyapu (oranye + pink + jejak kaki) ke MainMenu_Canvas.prefab yang SUDAH ada dan
// menyambungkannya ke MainMenuFlow. Aman dijalankan berulang: kalau sudah ada, tidak ada yang diubah.
public static class MenuTransitionBuilder
{
    const string PawPath = "Assets/MazeRivals/Art/MenuFX/menu_paw.png";

    [MenuItem("Tools/Maze Rivals/Tambah Transisi Antar Menu", priority = 71)]
    public static void Upgrade()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(MainMenuPrefabBuilder.PrefabPath) == null)
        {
            Debug.LogWarning("MainMenu_Canvas.prefab belum ada. Jalankan builder menu dulu.");
            return;
        }

        var paw = AssetDatabase.LoadAssetAtPath<Sprite>(PawPath);
        GameObject root = PrefabUtility.LoadPrefabContents(MainMenuPrefabBuilder.PrefabPath);
        try
        {
            var flow = root.GetComponent<MainMenuFlow>();
            if (flow == null) { Debug.LogWarning("MainMenuFlow tidak ditemukan di prefab."); return; }

            var so = new SerializedObject(flow);
            var prop = so.FindProperty("sweep");
            if (prop.objectReferenceValue != null || root.transform.Find("TransitionSweep") != null)
            {
                Debug.Log("Prefab menu sudah punya transisi. Tidak ada yang diubah.");
                return;
            }

            var sweep = NewRect("TransitionSweep", root.transform, new Vector2(900f, 2800f), Vector2.zero);
            sweep.localRotation = Quaternion.Euler(0f, 0f, 12f);
            sweep.SetAsLastSibling();

            Bar("Orange", sweep, new Vector2(900f, 2800f), Vector2.zero, UiKit.Orange);
            Bar("Pink", sweep, new Vector2(300f, 2800f), new Vector2(-150f, 0f), UiKit.Pink);
            Bar("Ink", sweep, new Vector2(24f, 2800f), new Vector2(0f, 0f), UiKit.Ink);

            if (paw != null)
                for (int i = 0; i < 5; i++)
                {
                    var rt = NewRect("Paw_" + (i + 1), sweep, new Vector2(170f, 170f), new Vector2(i % 2 == 0 ? 170f : -50f, -800f + i * 400f));
                    rt.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? -15f : 20f);
                    var img = rt.gameObject.AddComponent<Image>();
                    img.sprite = paw;
                    img.color = UiKit.Cream;
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                }

            sweep.gameObject.SetActive(false);
            prop.objectReferenceValue = sweep;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, MainMenuPrefabBuilder.PrefabPath);
            Debug.Log("Prefab menu diperbarui: transisi antar menu (slide, sapuan jejak kaki, kunci input) ditambahkan.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static RectTransform NewRect(string name, Transform parent, Vector2 size, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        return rt;
    }

    static void Bar(string name, Transform parent, Vector2 size, Vector2 pos, Color color)
    {
        var rt = NewRect(name, parent, size, pos);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }
}
