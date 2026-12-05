using System.IO;
using UnityEditor;
using UnityEngine;

public static class ApartmentGreyboxBuilder
{
    private const string PrefabPath = "Assets/Prefabs/PF_ApartmentShell.prefab";
    private const string MatFolder = "Assets/Materials/Apartment";

    [MenuItem("Tools/Time Detective/Fix Pink ApartmentShell Materials")]
    public static void FixPinkShellMaterials()
    {
        if (!File.Exists(PrefabPath))
        {
            EditorUtility.DisplayDialog("Prefab Not Found",
                $"Could not find {PrefabPath}.\nMake sure PF_ApartmentShell is inside Assets/Prefabs, or rebuild it first.", "OK");
            return;
        }

        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPath);
        ApplySavedMaterials(prefabRoot);
        PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[ApartmentGreyboxBuilder] Fixed! Saved real materials to Assets/Materials/Apartment and updated PF_ApartmentShell across all scenes.");
    }

    [MenuItem("Tools/Time Detective/Build 5-Room Apartment Shell")]
    public static void BuildApartmentShell()
    {
        GameObject existing = GameObject.Find("ApartmentShell");
        if (existing != null)
            Undo.DestroyObjectImmediate(existing);

        GameObject root = new GameObject("ApartmentShell");
        Undo.RegisterCreatedObjectUndo(root, "Build 5-Room Apartment Shell");

        // 1. Main Floor (12m x 10m) & Ceiling (3m height)
        MakeBox("Floor_Main", root.transform, new Vector3(0f, -0.05f, 0f), new Vector3(12f, 0.1f, 10f));
        MakeBox("Floor_BathroomTiles", root.transform, new Vector3(-0.5f, 0.005f, -3f), new Vector3(2.8f, 0.01f, 3.8f));
        MakeBox("Ceiling", root.transform, new Vector3(0f, 3.05f, 0f), new Vector3(12f, 0.1f, 10f));

        // 2. Outer Walls
        MakeBox("Wall_Outer_North", root.transform, new Vector3(0f, 1.5f, 5f), new Vector3(12.2f, 3f, 0.2f));
        MakeBox("Wall_Outer_South", root.transform, new Vector3(0f, 1.5f, -5f), new Vector3(12.2f, 3f, 0.2f));
        MakeBox("Wall_Outer_West", root.transform, new Vector3(-6f, 1.5f, 0f), new Vector3(0.2f, 3f, 10f));
        MakeBox("Wall_Outer_East", root.transform, new Vector3(6f, 1.5f, 0f), new Vector3(0.2f, 3f, 10f));

        // Front Door
        MakeBox("Prop_FrontDoor", root.transform, new Vector3(-4f, 1.1f, -4.85f), new Vector3(1.1f, 2.2f, 0.12f));

        // 3. Interior Walls
        MakeBox("Wall_Entry_Bath", root.transform, new Vector3(-2f, 1.5f, -3f), new Vector3(0.2f, 3f, 4f));
        MakeBox("Wall_Entry_N_Left", root.transform, new Vector3(-5.25f, 1.5f, -1f), new Vector3(1.5f, 3f, 0.2f));
        MakeBox("Wall_Entry_N_Right", root.transform, new Vector3(-2.5f, 1.5f, -1f), new Vector3(1f, 3f, 0.2f));
        MakeBox("Wall_Entry_N_Header", root.transform, new Vector3(-3.75f, 2.65f, -1f), new Vector3(1.5f, 0.7f, 0.2f));

        MakeBox("Wall_Bath_N_Left", root.transform, new Vector3(-1.6f, 1.5f, -1f), new Vector3(0.8f, 3f, 0.2f));
        MakeBox("Wall_Bath_N_Right", root.transform, new Vector3(0.6f, 1.5f, -1f), new Vector3(0.8f, 3f, 0.2f));
        MakeBox("Wall_Bath_N_Header", root.transform, new Vector3(-0.5f, 2.65f, -1f), new Vector3(1.4f, 0.7f, 0.2f));

        MakeBox("Wall_Spine_South", root.transform, new Vector3(1f, 1.5f, -2.9f), new Vector3(0.2f, 3f, 4.2f));
        MakeBox("Wall_Spine_BedHeader", root.transform, new Vector3(1f, 2.65f, -0.1f), new Vector3(0.2f, 0.7f, 1.4f));
        MakeBox("Wall_Spine_MidPillar", root.transform, new Vector3(1f, 1.5f, 1.2f), new Vector3(0.2f, 3f, 1.2f));
        MakeBox("Wall_Spine_KitHeader", root.transform, new Vector3(1f, 2.65f, 2.7f), new Vector3(0.2f, 0.7f, 1.8f));
        MakeBox("Wall_Spine_North", root.transform, new Vector3(1f, 1.5f, 4.3f), new Vector3(0.2f, 3f, 1.4f));
        MakeBox("Wall_Bed_Kitchen", root.transform, new Vector3(3.5f, 1.5f, 1f), new Vector3(5f, 3f, 0.2f));

        // Constant Landmark: Grandfather Clock
        MakeBox("Landmark_GrandfatherClock", root.transform, new Vector3(-1.5f, 1.15f, 4.55f), new Vector3(0.7f, 2.3f, 0.55f));

        ApplySavedMaterials(root);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = root;
    }

    static void ApplySavedMaterials(GameObject root)
    {
        Material floorMat = GetOrCreateMat("Mat_Floor", new Color(0.32f, 0.27f, 0.22f));
        Material bathFloorMat = GetOrCreateMat("Mat_BathTiles", new Color(0.68f, 0.72f, 0.74f));
        Material wallMat = GetOrCreateMat("Mat_Wall", new Color(0.76f, 0.74f, 0.70f));
        Material ceilingMat = GetOrCreateMat("Mat_Ceiling", new Color(0.86f, 0.86f, 0.84f));
        Material doorMat = GetOrCreateMat("Mat_Door", new Color(0.28f, 0.18f, 0.12f));
        Material clockMat = GetOrCreateMat("Mat_Clock", new Color(0.24f, 0.14f, 0.08f));

        foreach (Renderer rend in root.GetComponentsInChildren<Renderer>(true))
        {
            string n = rend.gameObject.name;
            if (n.Contains("BathroomTiles")) rend.sharedMaterial = bathFloorMat;
            else if (n.Contains("Floor")) rend.sharedMaterial = floorMat;
            else if (n.Contains("Ceiling")) rend.sharedMaterial = ceilingMat;
            else if (n.Contains("Door")) rend.sharedMaterial = doorMat;
            else if (n.Contains("Clock")) rend.sharedMaterial = clockMat;
            else rend.sharedMaterial = wallMat;
        }
    }

    static void MakeBox(string name, Transform parent, Vector3 pos, Vector3 scale)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.position = pos;
        box.transform.localScale = scale;
        box.layer = 0;
    }

    static Material GetOrCreateMat(string matName, Color color)
    {
        if (!Directory.Exists(MatFolder))
            Directory.CreateDirectory(MatFolder);

        string assetPath = $"{MatFolder}/{matName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (mat != null) return mat;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        mat = new Material(shader);
        mat.color = color;
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);

        AssetDatabase.CreateAsset(mat, assetPath);
        return mat;
    }
}