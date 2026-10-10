using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

// Level uji untuk mekanik environment. Visual memakai primitif sebagai placeholder.
public class SceneBuilderSandbox
{
    const string ScenePath = "Assets/Scenes/Sandbox_Obstacle.unity";
    const string MatDir = "Assets/MazeRivals/Materials";
    const float SurfaceY = 0.1f;

    [MenuItem("Tools/Maze Rivals/Build Sandbox - Obstacle", priority = 22)]
    static void Build()
    {
        if (!Directory.Exists(MatDir)) Directory.CreateDirectory(MatDir);

        SceneBuilderLevel.ScaffoldLevelScene(ScenePath, "Sandbox Obstacle");

        var scene = EditorSceneManager.GetActiveScene();
        GameObject pivotGO = GameObject.Find("MejaPivot");
        if (pivotGO == null)
        {
            Debug.LogError("MejaPivot tidak ditemukan setelah scaffold.");
            return;
        }
        Transform pivot = pivotGO.transform;

        GameObject env = new GameObject("Environment");
        env.transform.SetParent(pivot, false);

        // Zona permukaan
        CreateZone(env.transform, "Madu", ZoneType.Sticky, ZoneShape.Circle,
            new Vector2(6f, 0f), 1.8f, Vector2.zero, 0f, 5f, new Color(0.9f, 0.6f, 0.1f));
        CreateZone(env.transform, "Minyak", ZoneType.Slippery, ZoneShape.Circle,
            new Vector2(1f, 2.8f), 2f, Vector2.zero, 0f, 0f, new Color(0.3f, 0.6f, 1f));
        CreateZone(env.transform, "BoostPad", ZoneType.BoostPad, ZoneShape.Box,
            new Vector2(-3f, -3f), 0f, new Vector2(2.5f, 2f), -90f, 6f, new Color(0.2f, 0.9f, 0.3f));
        CreateZone(env.transform, "Kipas", ZoneType.Fan, ZoneShape.Box,
            new Vector2(-6f, 1.5f), 0f, new Vector2(3f, 3f), 0f, 7f, new Color(0.8f, 0.8f, 0.9f));

        // Bumper
        CreateBumper(env.transform, "Bumper_1", new Vector2(3.5f, -2.5f), 0.7f, 9f);
        CreateBumper(env.transform, "Bumper_2", new Vector2(-1f, 0.2f), 0.7f, 9f);
        CreateBumper(env.transform, "Bumper_3", new Vector2(-8f, -3.2f), 0.7f, 9f);

        // Lubang
        CreateHole(env.transform, "Lubang_1", new Vector2(-8.5f, 3f), 1f);

        EditorSceneManager.SaveScene(scene);
        AssetDatabase.Refresh();
        Debug.Log("Sandbox Obstacle dibuat di " + ScenePath + ". Jalankan Generate Lighting sebelum bermain.");
    }

    public static void CreateZone(Transform parent, string name, ZoneType type, ZoneShape shape,
        Vector2 pos, float radius, Vector2 size, float yaw, float strength, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(pos.x, SurfaceY, pos.y);
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

        var zone = go.AddComponent<TablePlaneZone>();
        zone.type = type;
        zone.shape = shape;
        zone.radius = radius;
        zone.size = size;
        zone.strength = strength;

        Material mat = GetOrCreateMaterial(MatDir + "/Sandbox_" + name + ".mat", color);

        GameObject visual;
        if (shape == ZoneShape.Circle)
        {
            visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            visual.transform.localScale = new Vector3(radius * 2f, 0.02f, radius * 2f);
        }
        else
        {
            visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.transform.localScale = new Vector3(size.x, 0.04f, size.y);
        }
        PrepareVisual(visual, go.transform, new Vector3(0f, 0.02f, 0f), mat);

        if (type == ZoneType.BoostPad || type == ZoneType.Fan)
        {
            GameObject arrow = GameObject.CreatePrimitive(PrimitiveType.Cube);
            arrow.name = "Arrow";
            arrow.transform.localScale = new Vector3(0.4f, 0.05f, 1.2f);
            Material arrowMat = GetOrCreateMaterial(MatDir + "/Sandbox_Arrow.mat", Color.white);
            PrepareVisual(arrow, go.transform, new Vector3(0f, 0.05f, -0.2f), arrowMat);

            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Cube);
            head.name = "ArrowHead";
            head.transform.localScale = new Vector3(0.9f, 0.05f, 0.35f);
            PrepareVisual(head, go.transform, new Vector3(0f, 0.05f, 0.55f), arrowMat);
        }
    }

    public static void CreateBumper(Transform parent, string name, Vector2 pos, float radius, float strength)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(pos.x, SurfaceY, pos.y);

        var bumper = go.AddComponent<TableBumper>();
        bumper.radius = radius;
        bumper.strength = strength;

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        visual.transform.localScale = new Vector3(radius * 2f, 0.3f, radius * 2f);
        PrepareVisual(visual, go.transform, new Vector3(0f, 0.3f, 0f),
            GetOrCreateMaterial(MatDir + "/Sandbox_Bumper.mat", new Color(1f, 0.3f, 0.55f)));
        bumper.visual = visual.transform;
    }

    public static void CreateHole(Transform parent, string name, Vector2 pos, float radius)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(pos.x, SurfaceY, pos.y);
        go.AddComponent<TableHole>().radius = radius;

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        visual.transform.localScale = new Vector3(radius * 2f, 0.02f, radius * 2f);
        PrepareVisual(visual, go.transform, new Vector3(0f, 0.02f, 0f),
            GetOrCreateMaterial(MatDir + "/Sandbox_Lubang.mat", new Color(0.05f, 0.05f, 0.05f)));
    }

    public static void PrepareVisual(GameObject visual, Transform parent, Vector3 localPos, Material mat)
    {
        Object.DestroyImmediate(visual.GetComponent<Collider>());
        visual.transform.SetParent(parent, false);
        visual.transform.localPosition = localPos;
        visual.transform.localRotation = Quaternion.identity;
        visual.GetComponent<Renderer>().sharedMaterial = mat;
        if (visual.name.StartsWith("Cube") || visual.name.StartsWith("Cylinder"))
            visual.name = "Visual";
    }

    public static Material GetOrCreateMaterial(string path, Color color)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            mat.color = color;
            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }
}
