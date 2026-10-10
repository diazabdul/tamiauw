using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public static class PlaySceneMenu
{
    const int BasePriority = 100;

    [MenuItem("Tools/Maze Rivals/Play Scene/From Bootstrapper (Normal)", priority = BasePriority)]
    static void PlayFromBootstrapper()
    {
        string path = "Assets/Scenes/Bootstrapper.unity";
        if (!File.Exists(path))
        {
            EditorUtility.DisplayDialog("Error", "Bootstrapper scene belum ada. Jalankan Build All dulu.", "OK");
            return;
        }
        PlayScene(path);
    }

    [MenuItem("Tools/Maze Rivals/Play Scene/MainMenu", priority = BasePriority + 1)]
    static void PlayMainMenu()
    {
        PlayScene("Assets/Scenes/MainMenu.unity");
    }

    [MenuItem("Tools/Maze Rivals/Play Scene/Level - Meja Dapur", priority = BasePriority + 10)]
    static void PlayMejaDapur()
    {
        PlayScene("Assets/Scenes/Level_MejaDapur.unity");
    }

    [MenuItem("Tools/Maze Rivals/Play Scene/Level - Wastafel (Greybox)", priority = BasePriority + 12)]
    static void PlayWastafel()
    {
        PlayScene("Assets/Scenes/Level_Wastafel.unity");
    }

    [MenuItem("Tools/Maze Rivals/Play Scene/Sandbox - Obstacle", priority = BasePriority + 11)]
    static void PlaySandbox()
    {
        PlayScene("Assets/Scenes/Sandbox_Obstacle.unity");
    }

    [MenuItem("Tools/Maze Rivals/Play Scene/Controller Test", priority = BasePriority + 20)]
    static void PlayControllerTest()
    {
        PlayScene("Assets/Scenes/ControllerTest.unity");
    }

    [MenuItem("Tools/Maze Rivals/Play Scene/Select Scene...", priority = BasePriority + 50)]
    static void PlaySelectScene()
    {
        string path = EditorUtility.OpenFilePanel("Pilih Scene", "Assets/Scenes", "unity");
        if (string.IsNullOrEmpty(path)) return;

        if (path.StartsWith(System.IO.Path.GetFullPath("Assets")))
            path = "Assets" + path.Substring(System.IO.Path.GetFullPath("Assets").Length);
        else
            path = FileUtil.GetProjectRelativePath(path);

        if (string.IsNullOrEmpty(path))
        {
            EditorUtility.DisplayDialog("Error", "Scene harus berada di dalam project.", "OK");
            return;
        }

        PlayScene(path);
    }

    static void PlayScene(string scenePath)
    {
        if (!File.Exists(scenePath))
        {
            EditorUtility.DisplayDialog("Error", "Scene tidak ditemukan: " + scenePath, "OK");
            return;
        }

        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Error", "Tidak bisa ganti scene saat Play Mode aktif.", "OK");
            return;
        }

        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        EditorSceneManager.OpenScene(scenePath);
        EditorApplication.isPlaying = true;
    }
}
