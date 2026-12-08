using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public static class LoadingBuilder
{
    private const string FontPath = "Assets/Fonts/SpecialElite-Regular SDF.asset";
    private const int WarmupColumns = 4;
    private const float WarmupDistance = 1f;
    private const float WarmupSpacing = 0.06f;

    private static readonly string[] ExtraMaterialPaths =
    {
        "Assets/Materials/GhostDissolve.mat",
        "Assets/Materials/RitualDissolve.mat",
        "Assets/Materials/RitualCorruption.mat"
    };

    private static readonly Color Pale = new(0.85f, 0.8f, 0.7f);

    [MenuItem("Tenebrosus/Build Loading Screen")]
    private static void BuildLoadingScreen()
    {
        GameObject root = new("Loading Screen", typeof(RectTransform));
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        CanvasGroup group = root.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        Image background = Create<Image>("Background", root.transform, Vector2.zero, Vector2.one);
        background.color = Color.black;

        Image bar = Create<Image>("Bar", root.transform, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.08f));
        bar.rectTransform.sizeDelta = new Vector2(0f, 4f);
        bar.color = new Color(1f, 1f, 1f, 0.08f);
        Image fill = Create<Image>("Fill", bar.transform, Vector2.zero, new Vector2(0f, 1f));
        fill.color = Pale;

        TextMeshProUGUI label = Create<TextMeshProUGUI>("Label", root.transform, new Vector2(0.08f, 0.1f),
            new Vector2(0.92f, 0.2f));
        label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        label.fontSize = 32f;
        label.color = Pale;
        label.alignment = TextAlignmentOptions.BottomLeft;
        label.text = "Loading scene";

        LoadingScreen loadingScreen = root.AddComponent<LoadingScreen>();
        SerializedObject serialized = new(loadingScreen);
        serialized.FindProperty("group").objectReferenceValue = group;
        serialized.FindProperty("label").objectReferenceValue = label;
        serialized.FindProperty("fill").objectReferenceValue = fill.rectTransform;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Undo.RegisterCreatedObjectUndo(root, "Build Loading Screen");

        MainMenu mainMenu = Object.FindAnyObjectByType<MainMenu>();
        SerializedObject menuSerialized = new(mainMenu);
        menuSerialized.FindProperty("loadingScreen").objectReferenceValue = loadingScreen;
        menuSerialized.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(root.scene);
    }

    [MenuItem("Tenebrosus/Build Shader Warmup")]
    private static void BuildShaderWarmup()
    {
        Camera camera = Camera.main;
        GameObject root = new("Shader Warmup");
        root.transform.SetParent(camera.transform, false);
        root.transform.localPosition = Vector3.forward * WarmupDistance;

        int count = WarmupColumns * WarmupColumns;
        MeshRenderer[] slots = new MeshRenderer[count];
        for (int i = 0; i < count; i++)
        {
            GameObject slot = GameObject.CreatePrimitive(PrimitiveType.Quad);
            slot.name = $"Slot {i}";
            Object.DestroyImmediate(slot.GetComponent<Collider>());
            slot.transform.SetParent(root.transform, false);
            Vector2 offset = new Vector2(i % WarmupColumns, i / WarmupColumns) -
                             Vector2.one * ((WarmupColumns - 1) * 0.5f);
            slot.transform.localPosition = new Vector3(offset.x, offset.y, 0f) * WarmupSpacing;
            slot.transform.localScale = Vector3.one * (WarmupSpacing * 0.9f);
            MeshRenderer slotRenderer = slot.GetComponent<MeshRenderer>();
            slotRenderer.sharedMaterial = null;
            slotRenderer.shadowCastingMode = ShadowCastingMode.Off;
            slotRenderer.enabled = false;
            slots[i] = slotRenderer;
        }

        ShaderWarmup warmup = root.AddComponent<ShaderWarmup>();
        SerializedObject serialized = new(warmup);
        SetArray(serialized.FindProperty("slots"), slots);
        Material[] extras = new Material[ExtraMaterialPaths.Length];
        for (int i = 0; i < extras.Length; i++)
            extras[i] = AssetDatabase.LoadAssetAtPath<Material>(ExtraMaterialPaths[i]);
        SetArray(serialized.FindProperty("extraMaterials"), extras);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        Undo.RegisterCreatedObjectUndo(root, "Build Shader Warmup");
        EditorSceneManager.MarkSceneDirty(root.scene);
    }

    private static T Create<T>(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax) where T : Graphic
    {
        GameObject child = new(name, typeof(RectTransform));
        child.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)child.transform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        T graphic = child.AddComponent<T>();
        graphic.raycastTarget = false;
        return graphic;
    }

    private static void SetArray(SerializedProperty property, Object[] values)
    {
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }
}
