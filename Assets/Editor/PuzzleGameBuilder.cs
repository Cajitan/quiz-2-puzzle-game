using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class PuzzleGameBuilder
{
    private const string MatsDir = "Assets/Mats";
    private const string PrefabDir = "Assets/Prefab";
    private const string WallPrefabDir = "Assets/Prefab/Wall/Walls";
    private const string ScenesDir = "Assets/Scenes";
    private const string UiDir = "Assets/UI";

    // Consistent 4x4 maze grid coordinates matching the original Scene_1 layout
    private static readonly float[] XWall = { -10.80f, -5.40f, 0.25f, 5.55f, 10.85f };
    private static readonly float[] ZWall = { -12.10f, -6.05f, 0.05f, 5.92f, 11.88f };

    private static float CellX(int col) => (XWall[col] + XWall[col + 1]) * 0.5f;
    private static float CellZ(int row) => (ZWall[row] + ZWall[row + 1]) * 0.5f;

    [MenuItem("Tools/Puzzle Game/Rebuild All 3 Levels")]
    public static void BuildAll()
    {
        EnsureDirectories();

        Sprite roundedSprite = CreateOrUpdateRoundedSprite();
        Sprite solidSprite = CreateOrUpdateSolidSprite();
        TMP_FontAsset fontAsset = LoadDefaultTMPFont();

        MaterialPalette palette = BuildMaterials();
        PrefabLibrary prefabs = BuildPrefabs(palette, roundedSprite, solidSprite, fontAsset);

        BuildLevel1(palette, prefabs, "Assets/Scenes/Level_1.unity");
        BuildLevel1(palette, prefabs, "Assets/Scenes/Scene_1.unity");
        BuildLevel2(palette, prefabs, "Assets/Scenes/Level_2.unity");
        BuildLevel3(palette, prefabs, "Assets/Scenes/Level_3.unity");

        UpdateBuildSettings();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string previewDir = Environment.GetEnvironmentVariable("PUZZLE_PREVIEW_DIR");
        if (!string.IsNullOrEmpty(previewDir))
        {
            RenderPreviews(previewDir);
        }

        // Leave Level_1 open
        EditorSceneManager.OpenScene("Assets/Scenes/Level_1.unity", OpenSceneMode.Single);
        Debug.Log("[PuzzleGameBuilder] Successfully built all 3 levels, prefabs, materials, UI, and Build Settings.");
    }

    private static void EnsureDirectories()
    {
        string[] dirs = { MatsDir, PrefabDir, WallPrefabDir, ScenesDir, UiDir };
        foreach (string d in dirs)
        {
            if (!Directory.Exists(d))
            {
                Directory.CreateDirectory(d);
            }
        }
        AssetDatabase.Refresh();
    }

    private static TMP_FontAsset LoadDefaultTMPFont()
    {
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (font == null)
        {
            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            if (guids.Length > 0)
            {
                font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
        }
        return font;
    }

    private static Sprite CreateOrUpdateRoundedSprite()
    {
        string path = $"{UiDir}/RoundedRect.png";
        int size = 64;
        float radius = 14f;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(radius - x, 0f, x - (size - 1 - radius));
                float dy = Mathf.Max(radius - y, 0f, y - (size - 1 - radius));
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius + 0.5f - dist);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = new Vector4(16, 16, 16, 16);
            importer.filterMode = FilterMode.Bilinear;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Sprite CreateOrUpdateSolidSprite()
    {
        string path = $"{UiDir}/SolidWhite.png";
        Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[16 * 16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private class MaterialPalette
    {
        // Existing material assets (upgraded in place)
        public Material bottom;
        public Material ground;
        public Material wall;
        public Material wallPillar;
        public Material endGoal;
        public Material redHazard;
        public Material yellowHazard;
        public Material neonHazard;

        // Additional visual polish materials
        public Material metalDark;
        public Material playerBody;
        public Material playerWhite;
        public Material playerVisor;
        public Material playerGlow;
        public Material goalGlow;
        public Material startPad;

        // Per-level floor / wall trim themes
        public Material floorL1A, floorL1B, trimL1, bgL1;
        public Material floorL2A, floorL2B, wallL2, pillarL2, trimL2, bgL2;
        public Material floorL3A, floorL3B, wallL3, pillarL3, trimL3, bgL3;
    }

    private static Material CreateOrUpdateMaterial(
        string assetPath,
        Color baseColor,
        float metallic = 0.1f,
        float smoothness = 0.5f,
        Color? emission = null)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        Shader standard = Shader.Find("Standard");
        if (mat == null)
        {
            mat = new Material(standard);
            AssetDatabase.CreateAsset(mat, assetPath);
        }
        else
        {
            mat.shader = standard;
        }

        mat.SetColor("_Color", baseColor);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Glossiness", smoothness);

        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
        }

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static MaterialPalette BuildMaterials()
    {
        var p = new MaterialPalette();

        // Upgrade existing materials while keeping their filenames & GUIDs
        p.bottom = CreateOrUpdateMaterial($"{MatsDir}/bottom.mat", Hex("#0B1120"), 0.05f, 0.25f);
        p.ground = CreateOrUpdateMaterial($"{MatsDir}/Ground.mat", Hex("#1E293B"), 0.08f, 0.42f);
        p.wall = CreateOrUpdateMaterial($"{MatsDir}/wall.mat", Hex("#334155"), 0.15f, 0.50f);
        p.wallPillar = CreateOrUpdateMaterial($"{MatsDir}/wall 1.mat", Hex("#1E293B"), 0.25f, 0.62f);

        // Gameplay-critical colors (vivid, clean, high-contrast!)
        p.endGoal = CreateOrUpdateMaterial($"{MatsDir}/end.mat", Hex("#10B981"), 0.15f, 0.72f, Hex("#22C55E") * 1.15f);
        p.redHazard = CreateOrUpdateMaterial($"{MatsDir}/Rotate.mat", Hex("#EF233C"), 0.20f, 0.68f, Hex("#FF1E42") * 0.9f);
        p.yellowHazard = CreateOrUpdateMaterial($"{MatsDir}/Spikes.mat", Hex("#FACC15"), 0.18f, 0.68f, Hex("#F59E0B") * 0.65f);
        p.neonHazard = CreateOrUpdateMaterial($"{MatsDir}/neon.mat", Hex("#E879F9"), 0.10f, 0.85f, Hex("#E020FF") * 1.65f);

        // Shared sleek accents
        p.metalDark = CreateOrUpdateMaterial($"{MatsDir}/MetalDark.mat", Hex("#0F172A"), 0.55f, 0.70f);
        p.playerBody = CreateOrUpdateMaterial($"{MatsDir}/PlayerBody.mat", Hex("#2563EB"), 0.25f, 0.75f, Hex("#1D4ED8") * 0.2f);
        p.playerWhite = CreateOrUpdateMaterial($"{MatsDir}/PlayerWhite.mat", Hex("#F8FAFC"), 0.12f, 0.70f);
        p.playerVisor = CreateOrUpdateMaterial($"{MatsDir}/PlayerVisor.mat", Hex("#0B1220"), 0.60f, 0.92f);
        p.playerGlow = CreateOrUpdateMaterial($"{MatsDir}/PlayerGlow.mat", Hex("#38BDF8"), 0.10f, 0.90f, Hex("#38BDF8") * 1.8f);
        p.goalGlow = CreateOrUpdateMaterial($"{MatsDir}/GoalGlow.mat", Hex("#34D399"), 0.10f, 0.85f, Hex("#10B981") * 1.55f);
        p.startPad = CreateOrUpdateMaterial($"{MatsDir}/StartPad.mat", Hex("#38BDF8"), 0.15f, 0.75f, Hex("#0EA5E9") * 0.85f);

        // Level 1 Theme: Neon Foundry (Mid-Slate Checkerboard + Ice Cyan Trim)
        p.floorL1A = CreateOrUpdateMaterial($"{MatsDir}/Floor_L1_A.mat", Hex("#7C8EA6"), 0.08f, 0.45f);
        p.floorL1B = CreateOrUpdateMaterial($"{MatsDir}/Floor_L1_B.mat", Hex("#63758D"), 0.08f, 0.45f);
        p.trimL1 = CreateOrUpdateMaterial($"{MatsDir}/Trim_L1.mat", Hex("#38BDF8"), 0.15f, 0.80f, Hex("#0EA5E9") * 0.65f);
        p.bgL1 = CreateOrUpdateMaterial($"{MatsDir}/Bg_L1.mat", Hex("#0F172A"), 0.0f, 0.2f);

        // Level 2 Theme: Solar Vault (Deep Teal-Slate Floor + Vibrant Teal-Mint Trim — distinct from yellow hazards!)
        p.floorL2A = CreateOrUpdateMaterial($"{MatsDir}/Floor_L2_A.mat", Hex("#5C868E"), 0.08f, 0.45f);
        p.floorL2B = CreateOrUpdateMaterial($"{MatsDir}/Floor_L2_B.mat", Hex("#476D75"), 0.08f, 0.45f);
        p.wallL2 = CreateOrUpdateMaterial($"{MatsDir}/Wall_L2.mat", Hex("#1E3A4C"), 0.18f, 0.55f);
        p.pillarL2 = CreateOrUpdateMaterial($"{MatsDir}/Pillar_L2.mat", Hex("#132736"), 0.28f, 0.65f);
        p.trimL2 = CreateOrUpdateMaterial($"{MatsDir}/Trim_L2.mat", Hex("#2DD4BF"), 0.20f, 0.80f, Hex("#14B8A6") * 0.65f);
        p.bgL2 = CreateOrUpdateMaterial($"{MatsDir}/Bg_L2.mat", Hex("#091C24"), 0.0f, 0.2f);

        // Level 3 Theme: Prism Core (Indigo-Lavender Slate Floor + Electric Blue Trim)
        p.floorL3A = CreateOrUpdateMaterial($"{MatsDir}/Floor_L3_A.mat", Hex("#766B9E"), 0.08f, 0.48f);
        p.floorL3B = CreateOrUpdateMaterial($"{MatsDir}/Floor_L3_B.mat", Hex("#5E5485"), 0.08f, 0.48f);
        p.wallL3 = CreateOrUpdateMaterial($"{MatsDir}/Wall_L3.mat", Hex("#2E2459"), 0.22f, 0.58f);
        p.pillarL3 = CreateOrUpdateMaterial($"{MatsDir}/Pillar_L3.mat", Hex("#1B1438"), 0.30f, 0.68f);
        p.trimL3 = CreateOrUpdateMaterial($"{MatsDir}/Trim_L3.mat", Hex("#818CF8"), 0.20f, 0.85f, Hex("#6366F1") * 0.75f);
        p.bgL3 = CreateOrUpdateMaterial($"{MatsDir}/Bg_L3.mat", Hex("#100B22"), 0.0f, 0.2f);

        return p;
    }

    private class PrefabLibrary
    {
        public GameObject player;
        public GameObject endPoint;
        public GameObject rotateHazard;
        public GameObject spikesHazard;
        public GameObject neonWall;
        public GameObject neonBoundary;
        public GameObject redBlock;
        public GameObject yellowBlock;
        public GameObject startPad;
        public GameObject longWall;
        public GameObject singleWall;
        public GameObject gameCanvas;
    }

    private static PrefabLibrary BuildPrefabs(
        MaterialPalette pal,
        Sprite roundedSprite,
        Sprite solidSprite,
        TMP_FontAsset fontAsset)
    {
        var lib = new PrefabLibrary();
        lib.player = BuildPlayerPrefab(pal);
        lib.endPoint = BuildEndPointPrefab(pal);
        lib.rotateHazard = BuildRotatePrefab(pal);
        lib.spikesHazard = BuildSpikesPrefab(pal);
        lib.neonWall = BuildNeonWallPrefab(pal);
        lib.neonBoundary = BuildNeonBoundaryPrefab(pal);
        lib.redBlock = BuildHazardBlockPrefab(pal, "Red Block", $"{PrefabDir}/Red Block.prefab", pal.redHazard, HazardObstacle.HazardType.RedObstacle);
        lib.yellowBlock = BuildHazardBlockPrefab(pal, "Yellow Block", $"{PrefabDir}/Yellow Block.prefab", pal.yellowHazard, HazardObstacle.HazardType.YellowObstacle);
        lib.startPad = BuildStartPadPrefab(pal);
        lib.longWall = BuildLongWallPrefab(pal);
        lib.singleWall = BuildSingleWallPrefab(pal);
        lib.gameCanvas = BuildGameCanvasPrefab(roundedSprite, solidSprite, fontAsset);
        return lib;
    }

    private static GameObject CreateVisualPrimitive(
        PrimitiveType type,
        string name,
        Transform parent,
        Vector3 localPos,
        Vector3 localScale,
        Material mat,
        Vector3? localEuler = null)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        if (localEuler.HasValue)
            go.transform.localEulerAngles = localEuler.Value;

        Collider col = go.GetComponent<Collider>();
        if (col != null)
            UnityEngine.Object.DestroyImmediate(col);

        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (mr != null && mat != null)
            mr.sharedMaterial = mat;

        return go;
    }

    private static GameObject BuildPlayerPrefab(MaterialPalette pal)
    {
        // Stylized modern Hover-Bot character replacing the basic white box
        GameObject root = new GameObject("Player");
        root.tag = "Player";

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.size = new Vector3(0.82f, 1.15f, 0.82f);
        box.center = new Vector3(0f, 0.05f, 0f);
        box.isTrigger = false;

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;

        PlayerController controller = root.AddComponent<PlayerController>();
        controller.moveSpeed = 7.2f;
        controller.turnSpeed = 14f;
        controller.hoverAmplitude = 0.055f;
        controller.hoverFrequency = 3.5f;
        controller.moveTiltAngle = 9f;

        GameObject visual = new GameObject("CharacterModel");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = Vector3.zero;
        controller.visualModel = visual.transform;

        // Glowing hover ring base
        CreateVisualPrimitive(PrimitiveType.Cylinder, "HoverRing", visual.transform,
            new Vector3(0f, -0.44f, 0f), new Vector3(0.76f, 0.05f, 0.76f), pal.playerGlow);
        CreateVisualPrimitive(PrimitiveType.Cylinder, "BasePlate", visual.transform,
            new Vector3(0f, -0.36f, 0f), new Vector3(0.62f, 0.08f, 0.62f), pal.metalDark);

        // Cobalt blue sleek torso capsule
        CreateVisualPrimitive(PrimitiveType.Capsule, "Torso", visual.transform,
            new Vector3(0f, -0.02f, 0f), new Vector3(0.64f, 0.44f, 0.58f), pal.playerBody);

        // Crisp white armor collar / shoulder trim
        CreateVisualPrimitive(PrimitiveType.Cylinder, "Collar", visual.transform,
            new Vector3(0f, 0.24f, 0f), new Vector3(0.66f, 0.07f, 0.60f), pal.playerWhite);

        // Glowing chest energy core
        CreateVisualPrimitive(PrimitiveType.Cube, "ChestCore", visual.transform,
            new Vector3(0f, 0.02f, 0.29f), new Vector3(0.24f, 0.16f, 0.08f), pal.playerGlow);

        // Left & right stylized hover arms / pods
        CreateVisualPrimitive(PrimitiveType.Capsule, "LeftArm", visual.transform,
            new Vector3(-0.43f, -0.02f, 0f), new Vector3(0.20f, 0.26f, 0.20f), pal.playerWhite, new Vector3(0f, 0f, 12f));
        CreateVisualPrimitive(PrimitiveType.Capsule, "RightArm", visual.transform,
            new Vector3(0.43f, -0.02f, 0f), new Vector3(0.20f, 0.26f, 0.20f), pal.playerWhite, new Vector3(0f, 0f, -12f));

        // Rounded white helmet head
        CreateVisualPrimitive(PrimitiveType.Sphere, "Head", visual.transform,
            new Vector3(0f, 0.56f, 0f), new Vector3(0.68f, 0.56f, 0.66f), pal.playerWhite);

        // Glossy dark visor facing +Z
        CreateVisualPrimitive(PrimitiveType.Cube, "Visor", visual.transform,
            new Vector3(0f, 0.57f, 0.25f), new Vector3(0.48f, 0.22f, 0.20f), pal.playerVisor);

        // Two bright glowing cyan robot eyes
        CreateVisualPrimitive(PrimitiveType.Sphere, "EyeLeft", visual.transform,
            new Vector3(-0.12f, 0.58f, 0.35f), new Vector3(0.11f, 0.11f, 0.06f), pal.playerGlow);
        CreateVisualPrimitive(PrimitiveType.Sphere, "EyeRight", visual.transform,
            new Vector3(0.12f, 0.58f, 0.35f), new Vector3(0.11f, 0.11f, 0.06f), pal.playerGlow);

        // Cute antenna with glowing orb tip
        CreateVisualPrimitive(PrimitiveType.Cylinder, "AntennaStem", visual.transform,
            new Vector3(0f, 0.90f, -0.04f), new Vector3(0.05f, 0.14f, 0.05f), pal.metalDark);
        CreateVisualPrimitive(PrimitiveType.Sphere, "AntennaTip", visual.transform,
            new Vector3(0f, 1.05f, -0.04f), new Vector3(0.15f, 0.15f, 0.15f), pal.playerGlow);

        // Backpack thruster accents on back (-Z)
        CreateVisualPrimitive(PrimitiveType.Cube, "Jetpack", visual.transform,
            new Vector3(0f, 0.05f, -0.32f), new Vector3(0.36f, 0.34f, 0.16f), pal.metalDark);
        CreateVisualPrimitive(PrimitiveType.Cylinder, "ThrusterL", visual.transform,
            new Vector3(-0.10f, -0.14f, -0.34f), new Vector3(0.10f, 0.08f, 0.10f), pal.playerGlow);
        CreateVisualPrimitive(PrimitiveType.Cylinder, "ThrusterR", visual.transform,
            new Vector3(0.10f, -0.14f, -0.34f), new Vector3(0.10f, 0.08f, 0.10f), pal.playerGlow);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Player.prefab");
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject BuildEndPointPrefab(MaterialPalette pal)
    {
        // Clearly visible glowing green destination zone with rotating diamond beacon & light
        GameObject root = new GameObject("End Point");

        BoxCollider trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(2.4f, 2.2f, 2.4f);
        trigger.center = new Vector3(0f, 0.6f, 0f);

        EndObject endScript = root.AddComponent<EndObject>();

        // Outer dark trim base
        CreateVisualPrimitive(PrimitiveType.Cube, "GoalFrame", root.transform,
            new Vector3(0f, -0.42f, 0f), new Vector3(2.7f, 0.16f, 2.7f), pal.metalDark);

        // Bright glowing green destination pad
        CreateVisualPrimitive(PrimitiveType.Cube, "GoalPad", root.transform,
            new Vector3(0f, -0.34f, 0f), new Vector3(2.35f, 0.14f, 2.35f), pal.endGoal);

        // 4 corner glowing emerald posts
        float c = 1.15f;
        Vector3[] corners =
        {
            new Vector3(-c, 0.45f, -c),
            new Vector3( c, 0.45f, -c),
            new Vector3(-c, 0.45f,  c),
            new Vector3( c, 0.45f,  c)
        };
        for (int i = 0; i < corners.Length; i++)
        {
            CreateVisualPrimitive(PrimitiveType.Cylinder, $"GoalPost_{i}", root.transform,
                corners[i], new Vector3(0.18f, 0.85f, 0.18f), pal.metalDark);
            CreateVisualPrimitive(PrimitiveType.Sphere, $"GoalCap_{i}", root.transform,
                corners[i] + new Vector3(0f, 0.88f, 0f), new Vector3(0.28f, 0.28f, 0.28f), pal.goalGlow);
        }

        // Top glowing border rails
        CreateVisualPrimitive(PrimitiveType.Cube, "TopRailN", root.transform,
            new Vector3(0f, 1.32f, c), new Vector3(2.3f, 0.10f, 0.10f), pal.goalGlow);
        CreateVisualPrimitive(PrimitiveType.Cube, "TopRailS", root.transform,
            new Vector3(0f, 1.32f, -c), new Vector3(2.3f, 0.10f, 0.10f), pal.goalGlow);
        CreateVisualPrimitive(PrimitiveType.Cube, "TopRailE", root.transform,
            new Vector3(c, 1.32f, 0f), new Vector3(0.10f, 0.10f, 2.3f), pal.goalGlow);
        CreateVisualPrimitive(PrimitiveType.Cube, "TopRailW", root.transform,
            new Vector3(-c, 1.32f, 0f), new Vector3(0.10f, 0.10f, 2.3f), pal.goalGlow);

        // Floating rotating green diamond beacon in center
        GameObject beacon = CreateVisualPrimitive(PrimitiveType.Cube, "GoalBeacon", root.transform,
            new Vector3(0f, 1.45f, 0f), new Vector3(0.72f, 0.72f, 0.72f), pal.goalGlow, new Vector3(45f, 0f, 45f));
        endScript.beaconVisual = beacon.transform;

        // Soft emerald point light for unmistakable visual focus
        GameObject lightObj = new GameObject("GoalLight");
        lightObj.transform.SetParent(root.transform, false);
        lightObj.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        Light pointLight = lightObj.AddComponent<Light>();
        pointLight.type = LightType.Point;
        pointLight.color = Hex("#22C55E");
        pointLight.intensity = 2.8f;
        pointLight.range = 7.5f;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/End Point.prefab");
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject BuildRotatePrefab(MaterialPalette pal)
    {
        // Upgraded Red Rotating Moving Obstacle
        GameObject root = new GameObject("Rotate");

        BoxCollider trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(0.55f, 1.9f, 2.25f);
        trigger.center = Vector3.zero;

        MovingObstacle mover = root.AddComponent<MovingObstacle>();
        mover.movementDirection = MovingObstacle.MovementDirection.LeftRight;
        mover.moveDistance = 2.6f;
        mover.moveSpeed = 2.0f;
        mover.rotationSpeed = 180f;
        mover.rayColor = Color.red;

        // Dark metallic central core cylinder
        CreateVisualPrimitive(PrimitiveType.Cylinder, "Hub", root.transform,
            Vector3.zero, new Vector3(0.65f, 1.0f, 0.65f), pal.metalDark);

        // Main vivid crimson hazard blade
        CreateVisualPrimitive(PrimitiveType.Cube, "RedBlade", root.transform,
            Vector3.zero, new Vector3(0.45f, 1.75f, 2.20f), pal.redHazard);

        // Top & bottom metallic caps + glowing red center core
        CreateVisualPrimitive(PrimitiveType.Cylinder, "TopCap", root.transform,
            new Vector3(0f, 0.96f, 0f), new Vector3(0.55f, 0.08f, 0.55f), pal.redHazard);
        CreateVisualPrimitive(PrimitiveType.Cube, "AccentTrim", root.transform,
            Vector3.zero, new Vector3(0.54f, 0.25f, 2.30f), pal.metalDark);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Rotate.prefab");
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject BuildSpikesPrefab(MaterialPalette pal)
    {
        // Upgraded Yellow Moving Spikes (single clean trigger collider on root!)
        GameObject root = new GameObject("Spikes");

        BoxCollider trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(4.6f, 1.1f, 0.55f);
        trigger.center = Vector3.zero;

        MovingSpikes spikes = root.AddComponent<MovingSpikes>();
        spikes.moveDistance = 2.0f;
        spikes.moveSpeed = 1.9f;
        spikes.startMovingUp = false;

        // Dark mechanical base rail
        CreateVisualPrimitive(PrimitiveType.Cube, "BaseBar", root.transform,
            new Vector3(0f, -0.35f, 0f), new Vector3(4.6f, 0.30f, 0.50f), pal.metalDark);

        // Row of bright yellow diamond/blade teeth
        int toothCount = 7;
        for (int i = 0; i < toothCount; i++)
        {
            float t = (float)i / (toothCount - 1);
            float x = Mathf.Lerp(-1.95f, 1.95f, t);
            CreateVisualPrimitive(PrimitiveType.Cube, $"YellowSpike_{i}", root.transform,
                new Vector3(x, 0.05f, 0f), new Vector3(0.42f, 0.82f, 0.36f), pal.yellowHazard, new Vector3(0f, 0f, 45f));
        }

        // Bright yellow top spine bar
        CreateVisualPrimitive(PrimitiveType.Cube, "YellowCore", root.transform,
            new Vector3(0f, -0.10f, 0f), new Vector3(4.5f, 0.45f, 0.24f), pal.yellowHazard);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Spikes.prefab");
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject BuildNeonWallPrefab(MaterialPalette pal)
    {
        // Upgraded pulsing Neon Light Barrier with end emitter posts & 3 vivid neon beams
        GameObject root = new GameObject("Neon Wall");

        BoxCollider trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(0.35f, 1.85f, 4.9f);
        trigger.center = Vector3.zero;

        DisappearingWall dw = root.AddComponent<DisappearingWall>();
        dw.minVisibleTime = 1.6f;
        dw.maxVisibleTime = 2.4f;
        dw.minInvisibleTime = 1.5f;
        dw.maxInvisibleTime = 2.2f;
        dw.useFixedTiming = true;

        // Emitter posts at both ends (always visible so player knows where the barrier activates)
        CreateVisualPrimitive(PrimitiveType.Cylinder, "PostNorth", root.transform,
            new Vector3(0f, 0f, 2.42f), new Vector3(0.32f, 0.95f, 0.32f), pal.metalDark);
        CreateVisualPrimitive(PrimitiveType.Cylinder, "PostSouth", root.transform,
            new Vector3(0f, 0f, -2.42f), new Vector3(0.32f, 0.95f, 0.32f), pal.metalDark);
        CreateVisualPrimitive(PrimitiveType.Sphere, "CapNorth", root.transform,
            new Vector3(0f, 0.96f, 2.42f), new Vector3(0.28f, 0.28f, 0.28f), pal.neonHazard);
        CreateVisualPrimitive(PrimitiveType.Sphere, "CapSouth", root.transform,
            new Vector3(0f, 0.96f, -2.42f), new Vector3(0.28f, 0.28f, 0.28f), pal.neonHazard);

        // 3 horizontal glowing neon laser beams spanning Z
        float[] beamYs = { -0.52f, 0.0f, 0.52f };
        Renderer[] renderers = new Renderer[3];
        for (int i = 0; i < 3; i++)
        {
            GameObject beam = CreateVisualPrimitive(PrimitiveType.Cylinder, $"NeonBeam_{i}", root.transform,
                new Vector3(0f, beamYs[i], 0f), new Vector3(0.14f, 2.42f, 0.14f), pal.neonHazard, new Vector3(90f, 0f, 0f));
            renderers[i] = beam.GetComponent<Renderer>();
        }

        dw.wallRenderers = renderers;
        dw.wallColliders = new Collider[] { trigger };

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Neon Wall.prefab");
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject BuildNeonBoundaryPrefab(MaterialPalette pal)
    {
        // Glowing dangerous neon boundary line rail (instant Game Over on touch!)
        GameObject root = new GameObject("Neon Boundary");

        BoxCollider trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(4.6f, 1.0f, 0.26f);
        trigger.center = new Vector3(0f, 0.35f, 0f);

        HazardObstacle hazard = root.AddComponent<HazardObstacle>();
        hazard.hazardType = HazardObstacle.HazardType.NeonBoundary;

        // Glowing neon energy strip + dark end nodes
        CreateVisualPrimitive(PrimitiveType.Cube, "NeonRailMain", root.transform,
            new Vector3(0f, 0.30f, 0f), new Vector3(4.5f, 0.26f, 0.24f), pal.neonHazard);
        CreateVisualPrimitive(PrimitiveType.Cube, "NeonRailTop", root.transform,
            new Vector3(0f, 0.78f, 0f), new Vector3(4.5f, 0.14f, 0.16f), pal.neonHazard);
        CreateVisualPrimitive(PrimitiveType.Cylinder, "NodeLeft", root.transform,
            new Vector3(-2.28f, 0.42f, 0f), new Vector3(0.24f, 0.42f, 0.24f), pal.metalDark);
        CreateVisualPrimitive(PrimitiveType.Cylinder, "NodeRight", root.transform,
            new Vector3(2.28f, 0.42f, 0f), new Vector3(0.24f, 0.42f, 0.24f), pal.metalDark);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Neon Boundary.prefab");
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject BuildHazardBlockPrefab(
        MaterialPalette pal,
        string name,
        string path,
        Material hazardMat,
        HazardObstacle.HazardType type)
    {
        GameObject root = new GameObject(name);

        BoxCollider trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(1.45f, 1.5f, 1.45f);
        trigger.center = new Vector3(0f, 0.2f, 0f);

        HazardObstacle hazard = root.AddComponent<HazardObstacle>();
        hazard.hazardType = type;
        hazard.enablePulseScale = true;
        hazard.pulseSpeed = 3.2f;
        hazard.pulseAmount = 0.03f;

        CreateVisualPrimitive(PrimitiveType.Cube, "Pedestal", root.transform,
            new Vector3(0f, -0.35f, 0f), new Vector3(1.55f, 0.24f, 1.55f), pal.metalDark);
        CreateVisualPrimitive(PrimitiveType.Cube, "HazardCore", root.transform,
            new Vector3(0f, 0.28f, 0f), new Vector3(1.30f, 1.10f, 1.30f), hazardMat);
        CreateVisualPrimitive(PrimitiveType.Cube, "TopCap", root.transform,
            new Vector3(0f, 0.90f, 0f), new Vector3(0.82f, 0.18f, 0.82f), pal.metalDark);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject BuildStartPadPrefab(MaterialPalette pal)
    {
        GameObject root = new GameObject("Start Pad");
        CreateVisualPrimitive(PrimitiveType.Cube, "StartFrame", root.transform,
            new Vector3(0f, 0f, 0f), new Vector3(2.3f, 0.08f, 2.3f), pal.metalDark);
        CreateVisualPrimitive(PrimitiveType.Cube, "StartCore", root.transform,
            new Vector3(0f, 0.03f, 0f), new Vector3(1.85f, 0.06f, 1.85f), pal.startPad);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Start Pad.prefab");
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject BuildLongWallPrefab(MaterialPalette pal)
    {
        GameObject root = new GameObject("Long Wall");

        BoxCollider col = root.AddComponent<BoxCollider>();
        col.isTrigger = false;
        col.size = new Vector3(5.0f, 2.3f, 0.72f);
        col.center = new Vector3(0f, 0.58f, 0f);

        CreateVisualPrimitive(PrimitiveType.Cube, "WallBody", root.transform,
            new Vector3(0f, 0.55f, 0f), new Vector3(5.0f, 2.0f, 0.70f), pal.wall);
        CreateVisualPrimitive(PrimitiveType.Cube, "WallTrim", root.transform,
            new Vector3(0f, 1.59f, 0f), new Vector3(4.92f, 0.10f, 0.76f), pal.trimL1);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{WallPrefabDir}/Long Wall.prefab");
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject BuildSingleWallPrefab(MaterialPalette pal)
    {
        GameObject root = new GameObject("Single Wall");

        BoxCollider col = root.AddComponent<BoxCollider>();
        col.isTrigger = false;
        col.size = new Vector3(1.0f, 2.3f, 1.0f);
        col.center = new Vector3(0f, 0.58f, 0f);

        CreateVisualPrimitive(PrimitiveType.Cube, "PillarBody", root.transform,
            new Vector3(0f, 0.68f, 0f), new Vector3(1.04f, 2.36f, 1.04f), pal.wallPillar);
        CreateVisualPrimitive(PrimitiveType.Cube, "PillarCap", root.transform,
            new Vector3(0f, 1.90f, 0f), new Vector3(1.12f, 0.12f, 1.12f), pal.trimL1);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{WallPrefabDir}/Single Wall.prefab");
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject BuildGameCanvasPrefab(
        Sprite roundedSprite,
        Sprite solidSprite,
        TMP_FontAsset fontAsset)
    {
        GameObject canvasObj = new GameObject("Canvas");
        canvasObj.layer = 5;

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        GameHUD hud = canvasObj.AddComponent<GameHUD>();
        LevelTimer timer = canvasObj.AddComponent<LevelTimer>();
        timer.timeLimit = 120f;
        timer.gameHUD = hud;

        // === TOP-LEFT MODERN TIMER & LEVEL HUD CARD ===
        GameObject timerCard = CreateUiImage("TimerCard", canvasObj.transform, roundedSprite, new Color(0.06f, 0.09f, 0.17f, 0.88f), Image.Type.Sliced);
        RectTransform cardRect = timerCard.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0f, 1f);
        cardRect.anchorMax = new Vector2(0f, 1f);
        cardRect.pivot = new Vector2(0f, 1f);
        cardRect.anchoredPosition = new Vector2(36f, -32f);
        cardRect.sizeDelta = new Vector2(340f, 152f);
        hud.timerCardRect = cardRect;

        // Glowing left vertical accent bar
        GameObject accentObj = CreateUiImage("AccentBar", timerCard.transform, roundedSprite, Hex("#22D3EE"), Image.Type.Sliced);
        RectTransform accentRect = accentObj.GetComponent<RectTransform>();
        accentRect.anchorMin = new Vector2(0f, 0f);
        accentRect.anchorMax = new Vector2(0f, 1f);
        accentRect.pivot = new Vector2(0f, 0.5f);
        accentRect.anchoredPosition = new Vector2(12f, 0f);
        accentRect.sizeDelta = new Vector2(10f, -24f);
        hud.timerAccentBar = accentObj.GetComponent<Image>();

        // Level badge text (top row inside card)
        TMP_Text levelBadge = CreateUiText("LevelBadgeText", timerCard.transform, fontAsset, "LEVEL 1 / 3", 20f, FontStyles.Bold, Hex("#38BDF8"), TextAlignmentOptions.Left);
        RectTransform badgeRect = levelBadge.GetComponent<RectTransform>();
        badgeRect.anchorMin = new Vector2(0f, 1f);
        badgeRect.anchorMax = new Vector2(1f, 1f);
        badgeRect.pivot = new Vector2(0f, 1f);
        badgeRect.anchoredPosition = new Vector2(36f, -14f);
        badgeRect.sizeDelta = new Vector2(-48f, 28f);
        hud.levelBadgeText = levelBadge;

        // Level subtitle right-aligned on top row
        TMP_Text levelTitle = CreateUiText("LevelTitleText", timerCard.transform, fontAsset, "NEON FOUNDRY", 16f, FontStyles.Bold, new Color(0.75f, 0.82f, 0.92f, 0.9f), TextAlignmentOptions.Right);
        RectTransform titleRect = levelTitle.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(1f, 1f);
        titleRect.anchoredPosition = new Vector2(-18f, -15f);
        titleRect.sizeDelta = new Vector2(-48f, 26f);
        hud.levelTitleText = levelTitle;

        // Small TIME REMAINING label
        TMP_Text timeLabel = CreateUiText("TimeLabel", timerCard.transform, fontAsset, "TIME LEFT", 14f, FontStyles.Bold, new Color(0.60f, 0.69f, 0.80f, 1f), TextAlignmentOptions.Left);
        RectTransform tlRect = timeLabel.GetComponent<RectTransform>();
        tlRect.anchorMin = new Vector2(0f, 1f);
        tlRect.anchorMax = new Vector2(0f, 1f);
        tlRect.pivot = new Vector2(0f, 1f);
        tlRect.anchoredPosition = new Vector2(36f, -48f);
        tlRect.sizeDelta = new Vector2(120f, 22f);

        // Large bold countdown text
        TMP_Text timerTxt = CreateUiText("Timer", timerCard.transform, fontAsset, "02:00", 52f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
        RectTransform timerTxtRect = timerTxt.GetComponent<RectTransform>();
        timerTxtRect.anchorMin = new Vector2(0f, 1f);
        timerTxtRect.anchorMax = new Vector2(1f, 1f);
        timerTxtRect.pivot = new Vector2(0f, 1f);
        timerTxtRect.anchoredPosition = new Vector2(36f, -64f);
        timerTxtRect.sizeDelta = new Vector2(-50f, 56f);
        hud.timerText = timerTxt;
        timer.timerText = timerTxt;

        // Progress bar background track
        GameObject barBg = CreateUiImage("TimerBarBg", timerCard.transform, roundedSprite, new Color(1f, 1f, 1f, 0.14f), Image.Type.Sliced);
        RectTransform barBgRect = barBg.GetComponent<RectTransform>();
        barBgRect.anchorMin = new Vector2(0f, 0f);
        barBgRect.anchorMax = new Vector2(1f, 0f);
        barBgRect.pivot = new Vector2(0.5f, 0f);
        barBgRect.anchoredPosition = new Vector2(10f, 16f);
        barBgRect.sizeDelta = new Vector2(-54f, 14f);

        // Progress bar animated fill
        GameObject barFill = CreateUiImage("TimerBarFill", barBg.transform, solidSprite, Hex("#22D3EE"), Image.Type.Filled);
        Image fillImg = barFill.GetComponent<Image>();
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImg.fillAmount = 1f;
        RectTransform fillRect = barFill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        hud.timerFillBar = fillImg;

        // === BOTTOM-CENTER CLEAN CONTROLS / LEGEND PILL ===
        GameObject hintBar = CreateUiImage("ControlsHint", canvasObj.transform, roundedSprite, new Color(0.06f, 0.09f, 0.17f, 0.82f), Image.Type.Sliced);
        RectTransform hintRect = hintBar.GetComponent<RectTransform>();
        hintRect.anchorMin = new Vector2(0.5f, 0f);
        hintRect.anchorMax = new Vector2(0.5f, 0f);
        hintRect.pivot = new Vector2(0.5f, 0f);
        hintRect.anchoredPosition = new Vector2(0f, 18f);
        hintRect.sizeDelta = new Vector2(920f, 42f);

        TMP_Text hintText = CreateUiText(
            "ControlsHintText",
            hintBar.transform,
            fontAsset,
            "WASD / ARROWS to Move   |   Avoid Red, Yellow & Neon Hazards   |   Reach the Green Goal",
            17f,
            FontStyles.Bold,
            new Color(0.90f, 0.94f, 1f, 0.96f),
            TextAlignmentOptions.Center);
        StretchFull(hintText.GetComponent<RectTransform>());

        // === GAME OVER OVERLAY PANEL ===
        GameObject gameOverOverlay = CreateFullScreenOverlay("GameOverPanel", canvasObj.transform, new Color(0.04f, 0.05f, 0.10f, 0.78f));
        GameObject goCard = CreateCenteredModalCard("GameOverCard", gameOverOverlay.transform, roundedSprite, new Vector2(600f, 360f), new Color(0.09f, 0.12f, 0.22f, 0.97f), Hex("#F43F5E"));

        TMP_Text goTitle = CreateUiText("GameOverTitle", goCard.transform, fontAsset, "GAME OVER", 54f, FontStyles.Bold, Hex("#FB7185"), TextAlignmentOptions.Center);
        SetAnchored(goTitle.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(540f, 70f));

        TMP_Text goReason = CreateUiText("GameOverReason", goCard.transform, fontAsset, "You hit a dangerous obstacle!", 25f, FontStyles.Normal, new Color(0.88f, 0.92f, 0.98f, 1f), TextAlignmentOptions.Center);
        SetAnchored(goReason.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -155f), new Vector2(520f, 70f));

        Button restartBtn = CreateActionButton("RestartButton", goCard.transform, roundedSprite, fontAsset, "RESTART LEVEL", Hex("#EF4444"), Hex("#DC2626"), new Vector2(0f, 64f), new Vector2(290f, 68f));

        hud.gameOverPanel = gameOverOverlay;
        hud.gameOverTitleText = goTitle;
        hud.gameOverReasonText = goReason;
        hud.restartButton = restartBtn;
        gameOverOverlay.SetActive(false);

        // === LEVEL COMPLETE OVERLAY PANEL ===
        GameObject lvlCompleteOverlay = CreateFullScreenOverlay("LevelCompletePanel", canvasObj.transform, new Color(0.03f, 0.09f, 0.08f, 0.72f));
        GameObject lcCard = CreateCenteredModalCard("LevelCompleteCard", lvlCompleteOverlay.transform, roundedSprite, new Vector2(620f, 300f), new Color(0.07f, 0.15f, 0.16f, 0.97f), Hex("#10B981"));

        TMP_Text lcTitle = CreateUiText("LevelCompleteTitle", lcCard.transform, fontAsset, "LEVEL 1 COMPLETED!", 46f, FontStyles.Bold, Hex("#34D399"), TextAlignmentOptions.Center);
        SetAnchored(lcTitle.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(560f, 70f));

        TMP_Text lcSub = CreateUiText("LevelCompleteSubtitle", lcCard.transform, fontAsset, "You Win! Loading Next Level...", 25f, FontStyles.Normal, new Color(0.88f, 0.98f, 0.95f, 1f), TextAlignmentOptions.Center);
        SetAnchored(lcSub.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -38f), new Vector2(540f, 95f));

        hud.levelCompletePanel = lvlCompleteOverlay;
        hud.levelCompleteTitleText = lcTitle;
        hud.levelCompleteSubtitleText = lcSub;
        lvlCompleteOverlay.SetActive(false);

        // === FINAL VICTORY (CONGRATULATIONS) OVERLAY PANEL ===
        GameObject gameCompleteOverlay = CreateFullScreenOverlay("GameCompletePanel", canvasObj.transform, new Color(0.04f, 0.06f, 0.14f, 0.82f));
        GameObject gcCard = CreateCenteredModalCard("GameCompleteCard", gameCompleteOverlay.transform, roundedSprite, new Vector2(680f, 400f), new Color(0.09f, 0.12f, 0.25f, 0.98f), Hex("#FACC15"));

        TMP_Text gcTitle = CreateUiText("GameCompleteTitle", gcCard.transform, fontAsset, "CONGRATULATIONS!", 50f, FontStyles.Bold, Hex("#FDE047"), TextAlignmentOptions.Center);
        SetAnchored(gcTitle.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -82f), new Vector2(620f, 70f));

        TMP_Text gcSub = CreateUiText("GameCompleteSubtitle", gcCard.transform, fontAsset, "Game Completed! You conquered all 3 puzzle levels!", 25f, FontStyles.Normal, new Color(0.92f, 0.95f, 1f, 1f), TextAlignmentOptions.Center);
        SetAnchored(gcSub.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -172f), new Vector2(600f, 95f));

        Button playAgainBtn = CreateActionButton("PlayAgainButton", gcCard.transform, roundedSprite, fontAsset, "PLAY AGAIN", Hex("#10B981"), Hex("#059669"), new Vector2(-130f, 70f), new Vector2(235f, 66f));
        Button replayLvl3Btn = CreateActionButton("ReplayLevelButton", gcCard.transform, roundedSprite, fontAsset, "REPLAY LVL 3", Hex("#3B82F6"), Hex("#2563EB"), new Vector2(130f, 70f), new Vector2(235f, 66f));

        hud.gameCompletePanel = gameCompleteOverlay;
        hud.gameCompleteTitleText = gcTitle;
        hud.gameCompleteSubtitleText = gcSub;
        hud.playAgainButton = playAgainBtn;
        hud.replayLevelButton = replayLvl3Btn;
        gameCompleteOverlay.SetActive(false);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(canvasObj, $"{PrefabDir}/GameCanvas.prefab");
        UnityEngine.Object.DestroyImmediate(canvasObj);
        return prefab;
    }

    private static GameObject CreateUiImage(string name, Transform parent, Sprite sprite, Color color, Image.Type type)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.layer = 5;
        obj.transform.SetParent(parent, false);
        Image img = obj.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.type = type;
        return obj;
    }

    private static TMP_Text CreateUiText(
        string name,
        Transform parent,
        TMP_FontAsset font,
        string content,
        float fontSize,
        FontStyles style,
        Color color,
        TextAlignmentOptions alignment)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        obj.layer = 5;
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI txt = obj.GetComponent<TextMeshProUGUI>();
        if (font != null) txt.font = font;
        txt.text = content;
        txt.fontSize = fontSize;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = alignment;
        txt.textWrappingMode = TextWrappingModes.Normal;
        return txt;
    }

    private static GameObject CreateFullScreenOverlay(string name, Transform parent, Color backdropColor)
    {
        GameObject overlay = CreateUiImage(name, parent, null, backdropColor, Image.Type.Simple);
        StretchFull(overlay.GetComponent<RectTransform>());
        return overlay;
    }

    private static GameObject CreateCenteredModalCard(
        string name,
        Transform parent,
        Sprite roundedSprite,
        Vector2 size,
        Color bgColor,
        Color topBarColor)
    {
        GameObject card = CreateUiImage(name, parent, roundedSprite, bgColor, Image.Type.Sliced);
        RectTransform rt = card.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;

        GameObject topBar = CreateUiImage("TopAccent", card.transform, roundedSprite, topBarColor, Image.Type.Sliced);
        RectTransform tbRect = topBar.GetComponent<RectTransform>();
        tbRect.anchorMin = new Vector2(0f, 1f);
        tbRect.anchorMax = new Vector2(1f, 1f);
        tbRect.pivot = new Vector2(0.5f, 1f);
        tbRect.anchoredPosition = new Vector2(0f, 0f);
        tbRect.sizeDelta = new Vector2(-40f, 10f);

        return card;
    }

    private static Button CreateActionButton(
        string name,
        Transform parent,
        Sprite roundedSprite,
        TMP_FontAsset font,
        string label,
        Color normalColor,
        Color pressedColor,
        Vector2 bottomOffset,
        Vector2 size)
    {
        GameObject btnObj = CreateUiImage(name, parent, roundedSprite, normalColor, Image.Type.Sliced);
        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = bottomOffset;
        rt.sizeDelta = size;

        Button btn = btnObj.AddComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
        colors.pressedColor = pressedColor;
        colors.selectedColor = Color.white;
        btn.colors = colors;

        TMP_Text txt = CreateUiText("Label", btnObj.transform, font, label, 24f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        StretchFull(txt.GetComponent<RectTransform>());

        return btn;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void SetAnchored(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    // =========================================================================
    // SHARED LEVEL FOUNDATION BUILDER
    // =========================================================================

    private class LevelTheme
    {
        public int levelNumber;
        public string levelTitle;
        public string nextSceneName;
        public bool isFinalLevel;
        public Color cameraBg;
        public Color ambientSky;
        public Color ambientEquator;
        public Color ambientGround;
        public Color sunColor;
        public float sunIntensity;
        public Vector3 sunEuler;
        public Material floorA;
        public Material floorB;
        public Material wallMat;
        public Material pillarMat;
        public Material trimMat;
        public Material backdropMat;
    }

    private static Scene CreateBaseLevelScene(
        LevelTheme theme,
        MaterialPalette pal,
        PrefabLibrary prefabs,
        out Transform wallsRoot,
        out Transform obstaclesRoot,
        out GameManager gm)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Lighting & Atmosphere
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = theme.ambientSky;
        RenderSettings.ambientEquatorColor = theme.ambientEquator;
        RenderSettings.ambientGroundColor = theme.ambientGround;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = theme.cameraBg;
        RenderSettings.fogStartDistance = 42f;
        RenderSettings.fogEndDistance = 95f;

        // Main Camera (angled top-down framing the entire 4x4 arena cleanly)
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = theme.cameraBg;
        cam.fieldOfView = 55f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 200f;
        camObj.AddComponent<AudioListener>();
        camObj.transform.position = new Vector3(0.05f, 30.8f, -17.4f);
        camObj.transform.eulerAngles = new Vector3(60.5f, 0f, 0f);

        // Primary Key Directional Light
        GameObject sunObj = new GameObject("Directional Light");
        Light sun = sunObj.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = theme.sunColor;
        sun.intensity = theme.sunIntensity;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.55f;
        sunObj.transform.position = new Vector3(0f, 15f, 0f);
        sunObj.transform.eulerAngles = theme.sunEuler;

        // Subtle Cool/Warm Rim Fill Light (no shadows, adds depth to 3D shapes)
        GameObject fillObj = new GameObject("Fill Light");
        Light fill = fillObj.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = theme.ambientSky;
        fill.intensity = 0.40f;
        fill.shadows = LightShadows.None;
        fillObj.transform.eulerAngles = new Vector3(35f, 145f, 0f);

        // Environment Container
        GameObject envRoot = new GameObject("Environment");

        // Deep backdrop plane below arena
        GameObject backdrop = CreateVisualPrimitive(PrimitiveType.Plane, "BackdropPlane", envRoot.transform,
            new Vector3(0f, -6.5f, 0f), new Vector3(30f, 1f, 30f), theme.backdropMat);
        backdrop.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Arena Base platform (y top surface at y = 0.5, matching original Scene_1!)
        GameObject baseObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        baseObj.name = "Base";
        baseObj.transform.SetParent(envRoot.transform, false);
        baseObj.transform.position = new Vector3(0.02f, 0f, -0.10f);
        baseObj.transform.localScale = new Vector3(24.2f, 1.0f, 26.5f);
        baseObj.GetComponent<MeshRenderer>().sharedMaterial = pal.metalDark;

        // Decorative glowing under-rim framing the floating puzzle arena
        CreateVisualPrimitive(PrimitiveType.Cube, "ArenaOuterTrim", envRoot.transform,
            new Vector3(0.02f, -0.52f, -0.10f), new Vector3(25.2f, 0.22f, 27.5f), theme.trimMat);

        // Clean 4x4 checkerboard tile overlay on top of Base (y = 0.505)
        GameObject tilesRoot = new GameObject("FloorTiles");
        tilesRoot.transform.SetParent(envRoot.transform, false);
        for (int c = 0; c < 4; c++)
        {
            for (int r = 0; r < 4; r++)
            {
                float w = (XWall[c + 1] - XWall[c]) - 0.16f;
                float d = (ZWall[r + 1] - ZWall[r]) - 0.16f;
                Material tileMat = ((c + r) % 2 == 0) ? theme.floorA : theme.floorB;
                GameObject tile = CreateVisualPrimitive(PrimitiveType.Cube, $"Tile_{c}_{r}", tilesRoot.transform,
                    new Vector3(CellX(c), 0.505f, CellZ(r)), new Vector3(w, 0.04f, d), tileMat);
                tile.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // Walls & Obstacles containers
        GameObject wallsObj = new GameObject("Walls");
        wallsRoot = wallsObj.transform;

        GameObject obsObj = new GameObject("Obstacles");
        obstaclesRoot = obsObj.transform;

        // Canvas HUD + Timer
        GameObject canvasInst = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.gameCanvas);
        canvasInst.name = "Canvas";

        // EventSystem (essential for clicking Restart & Play Again buttons!)
        GameObject esObj = new GameObject("EventSystem");
        esObj.AddComponent<EventSystem>();
        esObj.AddComponent<StandaloneInputModule>();

        // GameManager
        GameObject gmObj = new GameObject("GameManager");
        gm = gmObj.AddComponent<GameManager>();
        gm.levelNumber = theme.levelNumber;
        gm.totalLevels = 3;
        gm.levelTitle = theme.levelTitle;
        gm.nextSceneName = theme.nextSceneName;
        gm.firstSceneName = "Level_1";
        gm.isFinalLevel = theme.isFinalLevel;
        gm.nextLevelDelay = 2.0f;
        gm.levelTimer = canvasInst.GetComponent<LevelTimer>();
        gm.gameHUD = canvasInst.GetComponent<GameHUD>();
        if (gm.gameHUD != null)
        {
            gm.gameHUD.SetLevelInfo(theme.levelNumber, 3, theme.levelTitle);
        }

        return scene;
    }

    private static void BuildGridWalls(
        Transform wallsRoot,
        PrefabLibrary prefabs,
        LevelTheme theme,
        bool[,] vWalls, // [5 cols, 4 rows]: vertical wall at XWall[c], spanning row r
        bool[,] hWalls) // [4 cols, 5 rows]: horizontal wall at ZWall[r], spanning col c
    {
        // Place corner/intersection pillars wherever at least one adjacent wall exists
        for (int c = 0; c < 5; c++)
        {
            for (int r = 0; r < 5; r++)
            {
                bool hasAdj =
                    (r < 4 && vWalls[c, r]) ||
                    (r > 0 && vWalls[c, r - 1]) ||
                    (c < 4 && hWalls[c, r]) ||
                    (c > 0 && hWalls[c - 1, r]);

                if (!hasAdj) continue;

                GameObject pillar = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.singleWall, wallsRoot);
                pillar.name = $"Single Wall ({c},{r})";
                pillar.transform.position = new Vector3(XWall[c], 0.97f, ZWall[r]);
                ApplyWallTheme(pillar, theme.pillarMat, theme.trimMat);
            }
        }

        // Place vertical walls (along Z)
        for (int c = 0; c < 5; c++)
        {
            for (int r = 0; r < 4; r++)
            {
                if (!vWalls[c, r]) continue;

                GameObject w = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.longWall, wallsRoot);
                w.name = $"Long Wall V({c},{r})";
                float zSpan = ZWall[r + 1] - ZWall[r];
                w.transform.position = new Vector3(XWall[c], 0.91f, CellZ(r));
                w.transform.eulerAngles = new Vector3(0f, -90f, 0f);
                w.transform.localScale = new Vector3(zSpan / 5.0f, 1f, 1f);
                ApplyWallTheme(w, theme.wallMat, theme.trimMat);
            }
        }

        // Place horizontal walls (along X)
        for (int c = 0; c < 4; c++)
        {
            for (int r = 0; r < 5; r++)
            {
                if (!hWalls[c, r]) continue;

                GameObject w = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.longWall, wallsRoot);
                w.name = $"Long Wall H({c},{r})";
                float xSpan = XWall[c + 1] - XWall[c];
                w.transform.position = new Vector3(CellX(c), 0.91f, ZWall[r]);
                w.transform.eulerAngles = Vector3.zero;
                w.transform.localScale = new Vector3(xSpan / 5.0f, 1f, 1f);
                ApplyWallTheme(w, theme.wallMat, theme.trimMat);
            }
        }
    }

    private static void ApplyWallTheme(GameObject wallObj, Material bodyMat, Material trimMat)
    {
        foreach (MeshRenderer mr in wallObj.GetComponentsInChildren<MeshRenderer>())
        {
            if (mr.gameObject.name.Contains("Trim") || mr.gameObject.name.Contains("Cap"))
                mr.sharedMaterial = trimMat;
            else
                mr.sharedMaterial = bodyMat;
        }
    }

    private static void PlacePlayerAndGoal(
        PrefabLibrary prefabs,
        GameManager gm,
        Vector3 playerPos,
        Vector3 goalPos)
    {
        GameObject startPad = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.startPad);
        startPad.name = "Start Pad";
        startPad.transform.position = new Vector3(playerPos.x, 0.52f, playerPos.z);

        GameObject playerInst = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.player);
        playerInst.name = "Player";
        playerInst.transform.position = playerPos;
        gm.player = playerInst.GetComponent<PlayerController>();

        GameObject endInst = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.endPoint);
        endInst.name = "End Point";
        endInst.transform.position = goalPos;
    }

    private static void PlaceRotate(
        Transform parent,
        PrefabLibrary prefabs,
        string name,
        Vector3 pos,
        MovingObstacle.MovementDirection dir,
        float dist,
        float speed,
        float rotSpeed,
        float phaseOffset = 0f)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.rotateHazard, parent);
        go.name = name;
        go.transform.position = pos;
        MovingObstacle m = go.GetComponent<MovingObstacle>();
        m.movementDirection = dir;
        m.moveDistance = dist;
        m.moveSpeed = speed;
        m.rotationSpeed = rotSpeed;
        m.phaseOffset = phaseOffset;
    }

    private static void PlaceSpikes(
        Transform parent,
        PrefabLibrary prefabs,
        string name,
        Vector3 pos,
        float rotY,
        float moveDistance,
        float moveSpeed,
        bool startMovingUp,
        float phaseOffset = 0f)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.spikesHazard, parent);
        go.name = name;
        go.transform.position = pos;
        go.transform.eulerAngles = new Vector3(0f, rotY, 0f);
        MovingSpikes ms = go.GetComponent<MovingSpikes>();
        ms.moveDistance = moveDistance;
        ms.moveSpeed = moveSpeed;
        ms.startMovingUp = startMovingUp;
        ms.phaseOffset = phaseOffset;
    }

    private static void PlaceNeonWall(
        Transform parent,
        PrefabLibrary prefabs,
        string name,
        Vector3 pos,
        float rotY,
        float visibleTime,
        float invisibleTime,
        float startDelay = 0f)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.neonWall, parent);
        go.name = name;
        go.transform.position = pos;
        go.transform.eulerAngles = new Vector3(0f, rotY, 0f);
        DisappearingWall dw = go.GetComponent<DisappearingWall>();
        dw.useFixedTiming = true;
        dw.minVisibleTime = visibleTime;
        dw.maxVisibleTime = visibleTime;
        dw.minInvisibleTime = invisibleTime;
        dw.maxInvisibleTime = invisibleTime;
        dw.startDelay = startDelay;
    }

    private static void PlaceNeonBoundary(
        Transform parent,
        PrefabLibrary prefabs,
        string name,
        Vector3 pos,
        float rotY,
        float lengthScale = 1f)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.neonBoundary, parent);
        go.name = name;
        go.transform.position = pos;
        go.transform.eulerAngles = new Vector3(0f, rotY, 0f);
        go.transform.localScale = new Vector3(lengthScale, 1f, 1f);
    }

    private static void PlaceBlock(Transform parent, GameObject prefab, string name, Vector3 pos)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.position = pos;
    }

    private static void PlaceDecorativePrism(Transform parent, Vector3 pos, Material bodyMat, Material glowMat)
    {
        GameObject deco = new GameObject("DecorativePrism");
        deco.transform.SetParent(parent, false);
        deco.transform.position = pos;
        CreateVisualPrimitive(PrimitiveType.Cube, "Base", deco.transform, new Vector3(0f, 0.35f, 0f), new Vector3(2.2f, 0.7f, 2.2f), bodyMat);
        CreateVisualPrimitive(PrimitiveType.Cube, "Core", deco.transform, new Vector3(0f, 1.45f, 0f), new Vector3(1.1f, 1.5f, 1.1f), glowMat, new Vector3(0f, 45f, 0f));
    }

    private static void InitOuterPerimeter(out bool[,] vWalls, out bool[,] hWalls)
    {
        vWalls = new bool[5, 4];
        hWalls = new bool[4, 5];
        for (int r = 0; r < 4; r++)
        {
            vWalls[0, r] = true;
            vWalls[4, r] = true;
        }
        for (int c = 0; c < 4; c++)
        {
            hWalls[c, 0] = true;
            hWalls[c, 4] = true;
        }
    }

    // =========================================================================
    // LEVEL 1: NEON FOUNDRY (Builds directly upon original Scene_1 maze!)
    // =========================================================================
    private static void BuildLevel1(MaterialPalette pal, PrefabLibrary prefabs, string savePath)
    {
        var theme = new LevelTheme
        {
            levelNumber = 1,
            levelTitle = "Neon Foundry",
            nextSceneName = "Level_2",
            isFinalLevel = false,
            cameraBg = Hex("#0B1120"),
            ambientSky = Hex("#7DD3FC"),
            ambientEquator = Hex("#334155"),
            ambientGround = Hex("#0F172A"),
            sunColor = Hex("#FFF7ED"),
            sunIntensity = 1.05f,
            sunEuler = new Vector3(52f, -32f, 0f),
            floorA = pal.floorL1A,
            floorB = pal.floorL1B,
            wallMat = pal.wall,
            pillarMat = pal.wallPillar,
            trimMat = pal.trimL1,
            backdropMat = pal.bgL1
        };

        Scene scene = CreateBaseLevelScene(theme, pal, prefabs, out Transform wallsRoot, out Transform obsRoot, out GameManager gm);

        // Exact Scene_1 internal wall topology preserved!
        InitOuterPerimeter(out bool[,] vWalls, out bool[,] hWalls);
        vWalls[3, 0] = true; // Long Wall (16) between (2,0) and (3,0)
        vWalls[2, 1] = true; // Long Wall (20) between (1,1) and (2,1)
        vWalls[1, 2] = true; // Long Wall (23) between (0,2) and (1,2)

        hWalls[1, 1] = true; // Long Wall (21) between (1,0) and (1,1)
        hWalls[0, 2] = true; // Long Wall (22) between (0,1) and (0,2)
        hWalls[2, 2] = true; // Long Wall (17) between (2,1) and (2,2)
        hWalls[3, 2] = true; // Long Wall (18) between (3,1) and (3,2)
        hWalls[1, 3] = true; // Long Wall (24) between (1,2) and (1,3)
        hWalls[2, 3] = true; // Long Wall (25) between (2,2) and (2,3)

        BuildGridWalls(wallsRoot, prefabs, theme, vWalls, hWalls);

        // Player at original bottom-right start, Green Goal at original left-mid end point
        PlacePlayerAndGoal(prefabs, gm,
            new Vector3(CellX(3), 1.08f, CellZ(0)),
            new Vector3(CellX(0), 1.03f, CellZ(2)));

        // Red Moving Rotating Obstacles (upgraded from Scene_1)
        PlaceRotate(obsRoot, prefabs, "Rotate_1", new Vector3(5.46f, 1.40f, CellZ(1)), MovingObstacle.MovementDirection.LeftRight, 2.3f, 2.0f, 180f, 0f);
        PlaceRotate(obsRoot, prefabs, "Rotate_2", new Vector3(CellX(0), 1.40f, -5.8f), MovingObstacle.MovementDirection.FrontBack, 2.3f, 1.9f, 170f, 0.7f);
        PlaceRotate(obsRoot, prefabs, "Rotate_3", new Vector3(3.9f, 1.40f, CellZ(3)), MovingObstacle.MovementDirection.LeftRight, 2.4f, 2.1f, 190f, 1.2f);

        // Yellow Moving Spikes (upgraded from Scene_1)
        PlaceSpikes(obsRoot, prefabs, "Spikes_1", new Vector3(CellX(3), 1.02f, ZWall[3]), 0f, 2.0f, 1.7f, false, 0f);
        PlaceSpikes(obsRoot, prefabs, "Spikes_2", new Vector3(CellX(0), 1.02f, ZWall[3]), 0f, 2.0f, 1.7f, false, 0.9f);

        // Yellow Static Hazard Block accent tucked safely off-center in (2,2)
        PlaceBlock(obsRoot, prefabs.yellowBlock, "YellowBlock_1", new Vector3(CellX(2), 1.02f, CellZ(2) + 1.35f));

        // Neon Disappearing Light Barriers (upgraded from Scene_1)
        PlaceNeonWall(obsRoot, prefabs, "NeonWall_1", new Vector3(XWall[1] + 2.8f, 1.45f, CellZ(0)), 0f, 1.6f, 1.8f, 0.0f);
        PlaceNeonWall(obsRoot, prefabs, "NeonWall_2", new Vector3(CellX(1), 1.45f, ZWall[2]), 90f, 1.6f, 1.8f, 0.6f);
        PlaceNeonWall(obsRoot, prefabs, "NeonWall_3", new Vector3(CellX(1), 1.45f, CellZ(3)), 0f, 1.6f, 1.8f, 1.1f);

        // Neon Dangerous Boundary Lines lining key perimeter inner edges (touching triggers Game Over!)
        PlaceNeonBoundary(obsRoot, prefabs, "NeonBoundary_South1", new Vector3(CellX(1), 0.55f, ZWall[0] + 0.62f), 0f, 0.92f);
        PlaceNeonBoundary(obsRoot, prefabs, "NeonBoundary_South2", new Vector3(CellX(2), 0.55f, ZWall[0] + 0.62f), 0f, 0.92f);
        PlaceNeonBoundary(obsRoot, prefabs, "NeonBoundary_North1", new Vector3(CellX(1), 0.55f, ZWall[4] - 0.62f), 0f, 0.92f);
        PlaceNeonBoundary(obsRoot, prefabs, "NeonBoundary_North2", new Vector3(CellX(2), 0.55f, ZWall[4] - 0.62f), 0f, 0.92f);
        PlaceNeonBoundary(obsRoot, prefabs, "NeonBoundary_EastMid", new Vector3(XWall[4] - 0.62f, 0.55f, CellZ(2)), 90f, 0.95f);

        EditorSceneManager.SaveScene(scene, savePath);
    }

    // =========================================================================
    // LEVEL 2: SOLAR VAULT (Unique serpentine maze, bottom-left to top-right!)
    // =========================================================================
    private static void BuildLevel2(MaterialPalette pal, PrefabLibrary prefabs, string savePath)
    {
        var theme = new LevelTheme
        {
            levelNumber = 2,
            levelTitle = "Solar Vault",
            nextSceneName = "Level_3",
            isFinalLevel = false,
            cameraBg = Hex("#081C24"),
            ambientSky = Hex("#99F6E4"),
            ambientEquator = Hex("#1E3A4C"),
            ambientGround = Hex("#0B1F2A"),
            sunColor = Hex("#F0FDFA"),
            sunIntensity = 1.08f,
            sunEuler = new Vector3(48f, 35f, 0f),
            floorA = pal.floorL2A,
            floorB = pal.floorL2B,
            wallMat = pal.wallL2,
            pillarMat = pal.pillarL2,
            trimMat = pal.trimL2,
            backdropMat = pal.bgL2
        };

        Scene scene = CreateBaseLevelScene(theme, pal, prefabs, out Transform wallsRoot, out Transform obsRoot, out GameManager gm);

        // Verified solvable path:
        // (0,0) -> (0,1) -> (0,2) -> (1,2) -> (1,1) -> (1,0) -> (2,0) -> (3,0) -> (3,1) -> (2,1) -> (2,2) -> (2,3) -> (3,3) GOAL
        InitOuterPerimeter(out bool[,] vWalls, out bool[,] hWalls);
        vWalls[1, 0] = true;
        vWalls[1, 1] = true;
        vWalls[1, 3] = true;
        vWalls[2, 1] = true;
        vWalls[2, 2] = true;
        vWalls[2, 3] = true;
        vWalls[3, 2] = true;

        hWalls[2, 1] = true;
        hWalls[3, 2] = true;
        hWalls[0, 3] = true;
        hWalls[1, 3] = true;
        hWalls[3, 3] = true;

        BuildGridWalls(wallsRoot, prefabs, theme, vWalls, hWalls);

        // Decorative prism towers in the walled-off top-left cells (0,3), (1,3), and (3,2)
        PlaceDecorativePrism(obsRoot, new Vector3(CellX(0), 0.52f, CellZ(3)), pal.pillarL2, pal.trimL2);
        PlaceDecorativePrism(obsRoot, new Vector3(CellX(1), 0.52f, CellZ(3)), pal.pillarL2, pal.trimL2);
        PlaceDecorativePrism(obsRoot, new Vector3(CellX(3), 0.52f, CellZ(2)), pal.pillarL2, pal.trimL2);

        PlacePlayerAndGoal(prefabs, gm,
            new Vector3(CellX(0), 1.08f, CellZ(0)),
            new Vector3(CellX(3), 1.03f, CellZ(3)));

        // Red Obstacles (moving/rotating + static red hazard block)
        PlaceRotate(obsRoot, prefabs, "Rotate_L2_1", new Vector3(CellX(0), 1.40f, CellZ(1)), MovingObstacle.MovementDirection.LeftRight, 1.55f, 2.2f, 200f, 0f);
        PlaceRotate(obsRoot, prefabs, "Rotate_L2_2", new Vector3(CellX(1), 1.40f, CellZ(1)), MovingObstacle.MovementDirection.FrontBack, 2.2f, 2.1f, -200f, 0.5f);
        PlaceRotate(obsRoot, prefabs, "Rotate_L2_3", new Vector3(CellX(2), 1.40f, CellZ(2)), MovingObstacle.MovementDirection.LeftRight, 1.55f, 2.3f, 210f, 1.0f);
        PlaceBlock(obsRoot, prefabs.redBlock, "RedBlock_L2_1", new Vector3(CellX(2), 1.02f, CellZ(0) - 1.35f));

        // Yellow Obstacles (moving spikes + yellow hazard block)
        PlaceSpikes(obsRoot, prefabs, "Spikes_L2_1", new Vector3(CellX(0), 1.02f, ZWall[2]), 0f, 2.0f, 1.9f, false, 0f);
        PlaceSpikes(obsRoot, prefabs, "Spikes_L2_2", new Vector3(CellX(3), 1.02f, ZWall[1]), 0f, 2.0f, 1.9f, false, 0.8f);
        PlaceBlock(obsRoot, prefabs.yellowBlock, "YellowBlock_L2_1", new Vector3(CellX(1), 1.02f, CellZ(0) - 1.45f));

        // Neon Disappearing Light Barriers
        PlaceNeonWall(obsRoot, prefabs, "NeonWall_L2_1", new Vector3(XWall[1], 1.45f, CellZ(2)), 0f, 1.5f, 1.7f, 0.0f);
        PlaceNeonWall(obsRoot, prefabs, "NeonWall_L2_2", new Vector3(XWall[2], 1.45f, CellZ(0)), 0f, 1.5f, 1.7f, 0.7f);
        PlaceNeonWall(obsRoot, prefabs, "NeonWall_L2_3", new Vector3(XWall[3], 1.45f, CellZ(3)), 0f, 1.5f, 1.7f, 1.2f);

        // Neon Dangerous Boundary Lines along outer & corridor edges
        PlaceNeonBoundary(obsRoot, prefabs, "NeonBoundary_L2_W1", new Vector3(XWall[0] + 0.62f, 0.55f, CellZ(1)), 90f, 0.95f);
        PlaceNeonBoundary(obsRoot, prefabs, "NeonBoundary_L2_W2", new Vector3(XWall[0] + 0.62f, 0.55f, CellZ(2)), 90f, 0.95f);
        PlaceNeonBoundary(obsRoot, prefabs, "NeonBoundary_L2_S", new Vector3(CellX(3), 0.55f, ZWall[0] + 0.62f), 0f, 0.92f);
        PlaceNeonBoundary(obsRoot, prefabs, "NeonBoundary_L2_E", new Vector3(XWall[4] - 0.62f, 0.55f, CellZ(1)), 90f, 0.95f);
        PlaceNeonBoundary(obsRoot, prefabs, "NeonBoundary_L2_N", new Vector3(CellX(2), 0.55f, ZWall[4] - 0.62f), 0f, 0.92f);

        EditorSceneManager.SaveScene(scene, savePath);
    }

    // =========================================================================
    // LEVEL 3: PRISM CORE (Spiral-to-Center Gauntlet!)
    // =========================================================================
    private static void BuildLevel3(MaterialPalette pal, PrefabLibrary prefabs, string savePath)
    {
        var theme = new LevelTheme
        {
            levelNumber = 3,
            levelTitle = "Prism Core",
            nextSceneName = "",
            isFinalLevel = true,
            cameraBg = Hex("#0E0A20"),
            ambientSky = Hex("#C4B5FD"),
            ambientEquator = Hex("#2E2459"),
            ambientGround = Hex("#120D26"),
            sunColor = Hex("#EEF2FF"),
            sunIntensity = 1.10f,
            sunEuler = new Vector3(54f, -45f, 0f),
            floorA = pal.floorL3A,
            floorB = pal.floorL3B,
            wallMat = pal.wallL3,
            pillarMat = pal.pillarL3,
            trimMat = pal.trimL3,
            backdropMat = pal.bgL3
        };

        Scene scene = CreateBaseLevelScene(theme, pal, prefabs, out Transform wallsRoot, out Transform obsRoot, out GameManager gm);

        // Verified solvable spiral path into the central Prism Core:
        // (0,0) -> (1,0) -> (2,0) -> (3,0) -> (3,1) -> (3,2) -> (3,3) -> (2,3) -> (1,3) -> (1,2) -> (2,2) GOAL
        InitOuterPerimeter(out bool[,] vWalls, out bool[,] hWalls);
        vWalls[1, 1] = true;
        vWalls[1, 2] = true;
        vWalls[1, 3] = true;
        vWalls[2, 1] = true;
        vWalls[3, 1] = true;
        vWalls[3, 2] = true;

        hWalls[0, 1] = true;
        hWalls[1, 1] = true;
        hWalls[2, 1] = true;
        hWalls[0, 2] = true;
        hWalls[1, 2] = true;
        hWalls[2, 2] = true;
        hWalls[0, 3] = true;
        hWalls[2, 3] = true;

        BuildGridWalls(wallsRoot, prefabs, theme, vWalls, hWalls);

        // Decorative prism core monuments inside the walled-off showcase chambers
        PlaceDecorativePrism(obsRoot, new Vector3(CellX(0), 0.52f, CellZ(1)), pal.pillarL3, pal.trimL3);
        PlaceDecorativePrism(obsRoot, new Vector3(CellX(0), 0.52f, CellZ(2)), pal.pillarL3, pal.trimL3);
        PlaceDecorativePrism(obsRoot, new Vector3(CellX(0), 0.52f, CellZ(3)), pal.pillarL3, pal.trimL3);
        PlaceDecorativePrism(obsRoot, new Vector3(CellX(1), 0.52f, CellZ(1)), pal.pillarL3, pal.trimL3);
        PlaceDecorativePrism(obsRoot, new Vector3(CellX(2), 0.52f, CellZ(1)), pal.pillarL3, pal.trimL3);

        PlacePlayerAndGoal(prefabs, gm,
            new Vector3(CellX(0), 1.08f, CellZ(0)),
            new Vector3(CellX(2), 1.03f, CellZ(2)));

        // Red Obstacles (high-energy synchronized sweepers + hazard block)
        PlaceRotate(obsRoot, prefabs, "Rotate_L3_1", new Vector3(CellX(2), 1.40f, CellZ(0)), MovingObstacle.MovementDirection.FrontBack, 1.55f, 2.4f, 220f, 0.0f);
        PlaceRotate(obsRoot, prefabs, "Rotate_L3_2", new Vector3(CellX(3), 1.40f, CellZ(2)), MovingObstacle.MovementDirection.LeftRight, 1.55f, 2.5f, -230f, 0.6f);
        PlaceRotate(obsRoot, prefabs, "Rotate_L3_3", new Vector3(CellX(2), 1.40f, CellZ(3)), MovingObstacle.MovementDirection.FrontBack, 1.55f, 2.4f, 220f, 1.1f);
        PlaceBlock(obsRoot, prefabs.redBlock, "RedBlock_L3_1", new Vector3(CellX(3) + 1.35f, 1.02f, CellZ(0) - 1.35f));

        // Yellow Obstacles (staggered rising spikes + corner hazard block)
        PlaceSpikes(obsRoot, prefabs, "Spikes_L3_1", new Vector3(CellX(1), 1.02f, CellZ(0)), 90f, 2.0f, 2.0f, false, 0.0f);
        PlaceSpikes(obsRoot, prefabs, "Spikes_L3_2", new Vector3(CellX(3), 1.02f, ZWall[1]), 0f, 2.0f, 2.0f, false, 0.7f);
        PlaceSpikes(obsRoot, prefabs, "Spikes_L3_3", new Vector3(CellX(1), 1.02f, ZWall[3]), 0f, 2.0f, 2.0f, false, 1.3f);
        PlaceBlock(obsRoot, prefabs.yellowBlock, "YellowBlock_L3_1", new Vector3(CellX(1) - 1.35f, 1.02f, CellZ(3) + 1.35f));

        // Neon Disappearing Light Barriers guarding key transitions & final core entry
        PlaceNeonWall(obsRoot, prefabs, "NeonWall_L3_1", new Vector3(XWall[3], 1.45f, CellZ(0)), 0f, 1.45f, 1.65f, 0.0f);
        PlaceNeonWall(obsRoot, prefabs, "NeonWall_L3_2", new Vector3(CellX(3), 1.45f, ZWall[3]), 90f, 1.45f, 1.65f, 0.6f);
        PlaceNeonWall(obsRoot, prefabs, "NeonWall_L3_3", new Vector3(XWall[2], 1.45f, CellZ(2)), 0f, 1.45f, 1.65f, 1.1f);

        // Neon Dangerous Boundary Lines framing the gauntlet corridors
        PlaceNeonBoundary(obsRoot, prefabs, "NeonBoundary_L3_S1", new Vector3(CellX(1), 0.55f, ZWall[0] + 0.62f), 0f, 0.92f);
        PlaceNeonBoundary(obsRoot, prefabs, "NeonBoundary_L3_S2", new Vector3(CellX(2), 0.55f, ZWall[0] + 0.62f), 0f, 0.92f);
        PlaceNeonBoundary(obsRoot, prefabs, "NeonBoundary_L3_E1", new Vector3(XWall[4] - 0.62f, 0.55f, CellZ(1)), 90f, 0.95f);
        PlaceNeonBoundary(obsRoot, prefabs, "NeonBoundary_L3_E2", new Vector3(XWall[4] - 0.62f, 0.55f, CellZ(2)), 90f, 0.95f);
        PlaceNeonBoundary(obsRoot, prefabs, "NeonBoundary_L3_N1", new Vector3(CellX(2), 0.55f, ZWall[4] - 0.62f), 0f, 0.92f);
        PlaceNeonBoundary(obsRoot, prefabs, "NeonBoundary_L3_N2", new Vector3(CellX(3), 0.55f, ZWall[4] - 0.62f), 0f, 0.92f);

        EditorSceneManager.SaveScene(scene, savePath);
    }

    private static void UpdateBuildSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/Level_1.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Level_2.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Level_3.unity", true),
        };
    }

    private static void RenderPreviews(string outDir)
    {
        Directory.CreateDirectory(outDir);
        string[] scenes = { "Level_1", "Level_2", "Level_3" };
        foreach (string s in scenes)
        {
            EditorSceneManager.OpenScene($"Assets/Scenes/{s}.unity", OpenSceneMode.Single);
            Camera cam = Camera.main;
            if (cam == null) continue;

            // Temporarily switch Canvas to ScreenSpaceCamera so it renders in the preview screenshot too!
            Canvas canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
            RenderMode prevMode = RenderMode.ScreenSpaceOverlay;
            Camera prevCam = null;
            float prevPlane = 100f;
            if (canvas != null)
            {
                prevMode = canvas.renderMode;
                prevCam = canvas.worldCamera;
                prevPlane = canvas.planeDistance;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
            }

            CaptureCameraToPng(cam, Path.Combine(outDir, $"{s}_view.png"), 1280, 720);

            if (s == "Level_1")
            {
                // Close-up of the upgraded player character
                PlayerController player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
                if (player != null)
                {
                    if (canvas != null) canvas.enabled = false;
                    GameObject closeCamObj = new GameObject("PreviewCloseCam");
                    Camera closeCam = closeCamObj.AddComponent<Camera>();
                    closeCam.clearFlags = CameraClearFlags.SolidColor;
                    closeCam.backgroundColor = cam.backgroundColor;
                    closeCam.fieldOfView = 42f;
                    closeCam.transform.position = player.transform.position + new Vector3(1.9f, 1.7f, 2.3f);
                    closeCam.transform.LookAt(player.transform.position + new Vector3(0f, 0.25f, 0f));
                    CaptureCameraToPng(closeCam, Path.Combine(outDir, "Player_closeup.png"), 800, 600);
                    UnityEngine.Object.DestroyImmediate(closeCamObj);
                    if (canvas != null) canvas.enabled = true;
                }
            }

            if (canvas != null)
            {
                canvas.renderMode = prevMode;
                canvas.worldCamera = prevCam;
                canvas.planeDistance = prevPlane;
            }
        }
    }

    private static void CaptureCameraToPng(Camera cam, string filePath, int width, int height)
    {
        RenderTexture rt = new RenderTexture(width, height, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();
        File.WriteAllBytes(filePath, tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(tex);
    }

    private static Color Hex(string hex)
    {
        if (ColorUtility.TryParseHtmlString(hex, out Color c))
            return c;
        return Color.white;
    }
}
