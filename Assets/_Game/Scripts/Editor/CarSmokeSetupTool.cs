#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tạo prefab CarSmokeEffect và gắn vào 3 prefab xe (Car_Small, Car_Medium, Car_Big).
/// </summary>
public static class CarSmokeSetupTool
{
    private const string SmokeTexturePath = "Assets/ImportedAsset/Texture2D/smoke.png";
    private const string SmokeMatPath = "Assets/_Game/Effects/CarSmokeMat.mat";
    private const string SmokePrefabPath = "Assets/_Game/Effects/CarSmokeEffect.prefab";

    [MenuItem("Bus Frenzy/Setup/Add Smoke Effect To Car Prefabs", false, 60)]
    public static void SetupSmokeOnCarPrefabs()
    {
        Material mat = EnsureSmokeMaterial();
        GameObject smokePrefab = EnsureSmokePrefab(mat);
        if (smokePrefab == null)
        {
            Debug.LogError("[CarSmokeSetupTool] Không thể tạo CarSmokeEffect.prefab");
            return;
        }

        AttachToCarPrefab("Assets/_Game/Prefabs/Cars/Car_Small.prefab", smokePrefab, 0.55f);
        AttachToCarPrefab("Assets/_Game/Prefabs/Cars/Car_Medium.prefab", smokePrefab, 0.72f);
        AttachToCarPrefab("Assets/_Game/Prefabs/Cars/Car_Big.prefab", smokePrefab, 0.95f);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[CarSmokeSetupTool] Đã cập nhật CarSmokeEffect chân thực cho Car_Small, Car_Medium, Car_Big!");
    }

    private static Material EnsureSmokeMaterial()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(SmokeMatPath);
        if (mat == null)
        {
            Shader shader = Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, SmokeMatPath);
        }

        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(SmokeTexturePath);
        if (tex != null)
            mat.mainTexture = tex;

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static GameObject EnsureSmokePrefab(Material mat)
    {
        GameObject temp = new GameObject("CarSmokeEffect");
        var ps = temp.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.65f, 1.25f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.30f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.95f, 0.95f, 0.95f, 0.7f),
            new Color(0.82f, 0.82f, 0.84f, 0.55f));
        main.gravityModifier = -0.08f; // Khói nhẹ bay lên từ từ
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 48;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 18f;
        emission.rateOverDistance = 6f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 18f;
        shape.radius = 0.05f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.95f, 0.95f, 0.95f), 0f),
                new GradientColorKey(new Color(0.78f, 0.78f, 0.80f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.75f, 0.12f),
                new GradientAlphaKey(0.45f, 0.55f),
                new GradientAlphaKey(0f, 1f)
            });
        col.color = new ParticleSystem.MinMaxGradient(grad);

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        var curve = new AnimationCurve(
            new Keyframe(0f, 0.45f),
            new Keyframe(0.4f, 0.95f),
            new Keyframe(1f, 1.45f));
        sol.size = new ParticleSystem.MinMaxCurve(1f, curve);

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);

        var limitVel = ps.limitVelocityOverLifetime;
        limitVel.enabled = true;
        limitVel.dampen = 0.25f;
        limitVel.limit = 0.4f;

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.22f;
        noise.frequency = 1.6f;
        noise.scrollSpeed = 0.5f;
        noise.octaveCount = 2;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = mat;
        renderer.sortingLayerName = "Cars";
        renderer.sortingOrder = 0;

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(temp, SmokePrefabPath);
        Object.DestroyImmediate(temp);
        return saved;
    }

    private static void AttachToCarPrefab(string prefabPath, GameObject smokePrefab, float rearOffset)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        if (root == null)
        {
            Debug.LogWarning($"[CarSmokeSetupTool] Không tìm thấy prefab: {prefabPath}");
            return;
        }

        try
        {
            Transform existing = root.transform.Find("CarSmokeEffect");
            if (existing != null)
                Object.DestroyImmediate(existing.gameObject);

            GameObject smokeInstance = PrefabUtility.InstantiatePrefab(smokePrefab, root.transform) as GameObject;
            smokeInstance.name = "CarSmokeEffect";
            smokeInstance.transform.localPosition = Vector3.zero;

            var ps = smokeInstance.GetComponent<ParticleSystem>();
            var car = root.GetComponent<CarControl>();
            if (car != null && ps != null)
            {
                var so = new SerializedObject(car);
                so.FindProperty("smokeParticle").objectReferenceValue = ps;
                so.FindProperty("smokeRearOffset").floatValue = rearOffset;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
#endif
