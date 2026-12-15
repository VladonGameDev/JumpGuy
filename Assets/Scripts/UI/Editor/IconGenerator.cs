using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class IconGenerator
{
    private const string OutputFolder = "Assets/UI/Icons";
    private const int IconSize = 512;
    private const int IconPadding = 24;
    private const float IconYaw = 18f;
    private const float IconPitch = 12f;
    private static readonly Vector3 IconOrigin = new Vector3(100000f, 100000f, 100000f);

    private struct IconSource
    {
        public string modelPath;
        public string iconName;
        public float modelScale;

        public IconSource(string modelPath, string iconName, float modelScale)
        {
            this.modelPath = modelPath;
            this.iconName = iconName;
            this.modelScale = modelScale;
        }
    }

    private static readonly IconSource[] Sources = new IconSource[]
    {
        new IconSource("Assets/Models/Coins/Coin1.obj", "Chip", 1f),
        new IconSource("Assets/Models/Coins/Coin2.obj", "RareChip", 1f),
        new IconSource("Assets/Models/LootBox/Loot_Box1.obj", "LootBox1", 0.5f),
        new IconSource("Assets/Models/LootBox/Loot_Box2.obj", "LootBox2", 0.5f),
        new IconSource("Assets/Models/LootBox/Loot_Box3.obj", "LootBox3", 0.5f),
        new IconSource("Assets/Models/LootBox/Loot_Box4.obj", "LootBox4", 0.5f)
    };

    private struct IconStats
    {
        public int minX;
        public int minY;
        public int maxX;
        public int maxY;
        public float coverage;

        public bool FitsWithPadding(int size, int pad)
        {
            if (maxX < minX || maxY < minY) return false;
            return minX >= pad && minY >= pad && maxX <= size - 1 - pad && maxY <= size - 1 - pad;
        }
    }

    [MenuItem("JumpGuy/UI/Generate 3D Icons")]
    public static void GenerateIcons()
    {
        EnsureFolder(OutputFolder);
        string absoluteFolder = Path.Combine(Application.dataPath, "UI", "Icons");

        UnityEngine.Rendering.AmbientMode bakMode = RenderSettings.ambientMode;
        Color bakAmbient = RenderSettings.ambientLight;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.46f, 0.46f, 0.52f, 1f);

        GameObject cameraObject = new GameObject("__IconCamera");
        cameraObject.hideFlags = HideFlags.HideAndDontSave;
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
        camera.orthographic = true;
        camera.enabled = false;
        camera.allowHDR = false;
        camera.allowMSAA = true;
        camera.rect = new Rect(0f, 0f, 1f, 1f);
        camera.nearClipPlane = 0.01f;
        camera.farClipPlane = 200f;

        GameObject lightObject = new GameObject("__IconLight");
        lightObject.hideFlags = HideFlags.HideAndDontSave;
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        light.cullingMask = ~0;
        lightObject.transform.position = IconOrigin + new Vector3(0f, 0f, -40f);
        lightObject.transform.rotation = Quaternion.Euler(14f + IconPitch, IconYaw + 26f, 0f);

        float[] margins = new float[] { 1.08f, 1.14f, 1.20f, 1.28f, 1.38f, 1.52f, 1.70f, 1.95f, 2.30f, 2.80f };

        foreach (IconSource source in Sources)
        {
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(source.modelPath);
            if (modelAsset == null)
            {
                Debug.LogWarning("[IconGenerator] model missing: " + source.modelPath);
                continue;
            }

            byte[] chosen = null;
            string report = "none";

            foreach (float margin in margins)
            {
                IconStats stats;
                byte[] png = RenderModel(modelAsset, source.modelScale, camera, margin, out stats);
                if (png == null) continue;

                chosen = png;
                report = "margin=" + margin.ToString("F2") + " bbox=(" + stats.minX + "," + stats.minY + ")-(" + stats.maxX + "," + stats.maxY + ") cover=" + stats.coverage.ToString("P1");

                if (stats.FitsWithPadding(IconSize, IconPadding) && stats.coverage >= 0.05f) break;
            }

            if (chosen == null)
            {
                Debug.LogWarning("[IconGenerator] render failed: " + source.modelPath);
                continue;
            }

            File.WriteAllBytes(Path.Combine(absoluteFolder, source.iconName + ".png"), chosen);
            Debug.Log("[IconGenerator] " + source.iconName + " <- " + source.modelPath + " " + report);
        }

        RenderSettings.ambientMode = bakMode;
        RenderSettings.ambientLight = bakAmbient;
        Object.DestroyImmediate(cameraObject);
        Object.DestroyImmediate(lightObject);

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        foreach (IconSource source in Sources)
        {
            string path = OutputFolder + "/" + source.iconName + ".png";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[IconGenerator] done: " + Sources.Length + " icons in " + OutputFolder);
    }

    private static byte[] RenderModel(GameObject source, float modelScale, Camera camera, float margin, out IconStats stats)
    {
        stats = new IconStats();
        stats.minX = IconSize;
        stats.minY = IconSize;
        stats.maxX = -1;
        stats.maxY = -1;

        GameObject instance = (GameObject)Object.Instantiate(source);
        instance.hideFlags = HideFlags.HideAndDontSave;
        instance.transform.position = IconOrigin;
        instance.transform.rotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one * modelScale;

        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            Object.DestroyImmediate(instance);
            return null;
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

        float extent = Mathf.Max(bounds.extents.x, Mathf.Max(bounds.extents.y, bounds.extents.z));
        camera.orthographicSize = Mathf.Max(0.0001f, extent) * margin;
        camera.aspect = 1f;

        Vector3 viewDirection = Quaternion.Euler(IconPitch, IconYaw, 0f) * Vector3.back;
        camera.transform.position = bounds.center + viewDirection * 40f;
        camera.transform.rotation = Quaternion.LookRotation(-viewDirection, Vector3.up);

        RenderTexture target = RenderTexture.GetTemporary(IconSize, IconSize, 24, RenderTextureFormat.ARGB32);
        RenderTexture previous = RenderTexture.active;
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;

        Texture2D texture = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
        texture.ReadPixels(new Rect(0f, 0f, IconSize, IconSize), 0, 0);
        texture.Apply();

        RenderTexture.active = previous;
        camera.targetTexture = null;
        RenderTexture.ReleaseTemporary(target);
        Object.DestroyImmediate(instance);

        Color32[] pixels = texture.GetPixels32();
        int opaque = 0;

        for (int y = 0; y < IconSize; y++)
        {
            for (int x = 0; x < IconSize; x++)
            {
                if (pixels[y * IconSize + x].a <= 8) continue;
                opaque++;
                if (x < stats.minX) stats.minX = x;
                if (x > stats.maxX) stats.maxX = x;
                if (y < stats.minY) stats.minY = y;
                if (y > stats.maxY) stats.maxY = y;
            }
        }

        stats.coverage = (float)opaque / (IconSize * IconSize);

        byte[] png = texture.EncodeToPNG();
        Object.DestroyImmediate(texture);
        return png;
    }

    [MenuItem("JumpGuy/UI/Report Generated Icons")]
    public static void ReportIcons()
    {
        List<string> missing = new List<string>();

        foreach (IconSource source in Sources)
        {
            string path = OutputFolder + "/" + source.iconName + ".png";
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) missing.Add(path);
        }

        if (missing.Count == 0)
        {
            Debug.Log("[IconGenerator] all " + Sources.Length + " icons present");
            return;
        }

        Debug.LogWarning("[IconGenerator] missing: " + string.Join(", ", missing.ToArray()));
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        int slash = path.LastIndexOf('/');
        if (slash <= 0) return;

        string parent = path.Substring(0, slash);
        string child = path.Substring(slash + 1);

        EnsureFolder(parent);
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
    }
}
