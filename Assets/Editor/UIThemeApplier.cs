#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// TARUH DI FOLDER Assets/Editor.
// Menu: Tools > ITK Drone Mania > UI Tema > ...
// Semua perubahan bisa dibatalkan dengan Ctrl+Z. Font tidak diubah.
// Objek yang namanya mengandung "NoTheme" dilewati.
public static class UIThemeApplier
{
    private const string Menu = "Tools/ITK Drone Mania/UI Tema/";

    // Vector4: x = kiri, y = bawah, z = kanan, w = atas (urutan Unity)
    private static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
    {
        { "UI_Button_Normal", new Vector4(24, 24, 24, 24) },
        { "UI_Button_Highlighted", new Vector4(24, 24, 24, 24) },
        { "UI_Button_Pressed", new Vector4(24, 24, 24, 24) },
        { "UI_Button_Disabled", new Vector4(24, 24, 24, 24) },
        { "UI_Panel", new Vector4(56, 56, 56, 56) },
        { "UI_Header", new Vector4(28, 28, 28, 28) },
        { "UI_Slider_Background", new Vector4(10, 10, 10, 10) },
        { "UI_Slider_Fill", new Vector4(10, 10, 10, 10) },
        { "UI_Toggle_Background", new Vector4(20, 20, 20, 20) },
        { "UI_Arrow_Left", Vector4.zero },
        { "UI_Arrow_Right", Vector4.zero },
        { "UI_Slider_Handle", Vector4.zero },
        { "UI_Toggle_Check", Vector4.zero },
        { "UI_Divider", Vector4.zero },
        { "UI_Title_Glow", Vector4.zero },
        { "UI_Background_Menu", Vector4.zero },
    };

    // ------------------------------------------------------------------
    // Menu
    // ------------------------------------------------------------------

    [MenuItem(Menu + "1. Impor Sprite Tema")]
    public static void ImportSprites()
    {
        List<string> missing = new List<string>();
        int ok = 0;

        foreach (KeyValuePair<string, Vector4> pair in Borders)
        {
            string path = FindTexturePath(pair.Key);
            if (path == null) { missing.Add(pair.Key + ".png"); continue; }

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = pair.Key == "UI_Background_Menu"
                ? TextureImporterCompression.CompressedHQ
                : TextureImporterCompression.Uncompressed;
            importer.spriteBorder = pair.Value;
            importer.SaveAndReimport();
            ok++;
        }

        string msg = ok + " sprite siap dipakai.";
        if (missing.Count > 0) msg += "\n\nBelum ditemukan di Assets:\n- " + string.Join("\n- ", missing);
        EditorUtility.DisplayDialog("UI Tema", msg, "OK");
    }

    [MenuItem(Menu + "2. Terapkan ke Semua Tombol, Slider, dan Toggle di Scene")]
    public static void ApplyControls()
    {
        if (!EnsureSprites()) return;

        int buttons = 0, sliders = 0, toggles = 0;

        foreach (Button b in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (Skip(b.gameObject)) continue;
            StyleButton(b); buttons++;
        }
        foreach (Slider s in Object.FindObjectsByType<Slider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (Skip(s.gameObject)) continue;
            StyleSlider(s); sliders++;
        }
        foreach (Toggle t in Object.FindObjectsByType<Toggle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (Skip(t.gameObject)) continue;
            StyleToggle(t); toggles++;
        }

        MarkDirty();
        EditorUtility.DisplayDialog("UI Tema", buttons + " tombol, " + sliders + " slider, " + toggles + " toggle diberi tema baru.", "OK");
    }

    [MenuItem(Menu + "3. Tambah Background ke Canvas Terpilih")]
    public static void AddBackground()
    {
        if (!EnsureSprites()) return;

        Canvas canvas = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponentInParent<Canvas>() : null;
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("UI Tema", "Pilih dulu objek Canvas (atau anaknya) di Hierarchy.", "OK");
            return;
        }
        canvas = canvas.rootCanvas;

        Transform existing = canvas.transform.Find("UI_Background_Theme");
        GameObject go;
        if (existing != null)
        {
            go = existing.gameObject;
        }
        else
        {
            go = new GameObject("UI_Background_Theme", typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, "Tambah Background");
            go.transform.SetParent(canvas.transform, false);
        }

        go.transform.SetAsFirstSibling();
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

        Image img = go.GetComponent<Image>();
        img.sprite = LoadSprite("UI_Background_Menu");
        img.type = Image.Type.Simple;
        img.preserveAspect = false;
        img.color = Color.white;
        img.raycastTarget = false;   // supaya klik tetap tembus ke tombol

        MarkDirty();
        Selection.activeGameObject = go;
    }

    [MenuItem(Menu + "4. Gaya Panel pada Objek Terpilih")]
    public static void ApplyPanelToSelection()
    {
        if (!EnsureSprites()) return;
        ApplySliced(Selection.gameObjects, "UI_Panel", "Gaya Panel");
    }

    [MenuItem(Menu + "5. Gaya Header pada Objek Terpilih")]
    public static void ApplyHeaderToSelection()
    {
        if (!EnsureSprites()) return;
        ApplySliced(Selection.gameObjects, "UI_Header", "Gaya Header");
    }

    [MenuItem(Menu + "6. Tambah Cahaya di Belakang Teks Judul Terpilih")]
    public static void AddTitleGlow()
    {
        if (!EnsureSprites()) return;

        int count = 0;
        foreach (GameObject go in Selection.gameObjects)
        {
            TMP_Text text = go.GetComponent<TMP_Text>();
            if (text == null) continue;

            RectTransform tr = text.rectTransform;
            Transform parent = tr.parent;
            if (parent == null) continue;

            Transform old = parent.Find("UI_TitleGlow_" + go.name);
            GameObject glow = old != null ? old.gameObject : new GameObject("UI_TitleGlow_" + go.name, typeof(RectTransform), typeof(Image));
            if (old == null)
            {
                Undo.RegisterCreatedObjectUndo(glow, "Tambah Cahaya Judul");
                glow.transform.SetParent(parent, false);
            }

            RectTransform r = glow.GetComponent<RectTransform>();
            r.anchorMin = tr.anchorMin; r.anchorMax = tr.anchorMax; r.pivot = tr.pivot;
            r.offsetMin = tr.offsetMin - new Vector2(260f, 90f);
            r.offsetMax = tr.offsetMax + new Vector2(260f, 90f);

            Image img = glow.GetComponent<Image>();
            img.sprite = LoadSprite("UI_Title_Glow");
            img.type = Image.Type.Simple;
            img.raycastTarget = false;
            img.color = Color.white;

            glow.transform.SetSiblingIndex(tr.GetSiblingIndex());   // tepat di belakang teks
            count++;
        }

        MarkDirty();
        if (count == 0) EditorUtility.DisplayDialog("UI Tema", "Pilih objek teks (TextMeshPro) judul di Hierarchy.", "OK");
    }

    [MenuItem(Menu + "0. Terapkan Semuanya (Canvas terpilih = diberi background)")]
    public static void ApplyAll()
    {
        ImportSpritesSilently();
        if (!EnsureSprites()) return;

        ApplyControls();

        // semua Image bernama "background" di dalam objek berawalan/berakhiran "container" atau "panel"
        List<GameObject> panels = new List<GameObject>();
        foreach (Image img in Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (Skip(img.gameObject)) continue;
            if (img.name.ToLowerInvariant() != "background") continue;
            if (img.name == "UI_Background_Theme") continue;
            if (HasAncestorNamed(img.transform, "container") || HasAncestorNamed(img.transform, "panel"))
            {
                panels.Add(img.gameObject);
            }
        }
        ApplySliced(panels.ToArray(), "UI_Panel", "Gaya Panel");

        if (Selection.activeGameObject != null && Selection.activeGameObject.GetComponentInParent<Canvas>() != null)
        {
            AddBackground();
        }
    }

    // ------------------------------------------------------------------
    // Gaya per jenis kontrol
    // ------------------------------------------------------------------

    private static void StyleButton(Button btn)
    {
        Image img = btn.targetGraphic as Image;
        if (img == null) img = btn.GetComponent<Image>();
        if (img == null) return;

        Undo.RecordObject(img, "Tema UI");
        Undo.RecordObject(btn, "Tema UI");

        string lower = btn.name.ToLowerInvariant();
        bool isArrow = lower.Contains("arrow") || lower.Contains("panah");

        if (isArrow)
        {
            bool left = lower.Contains("left") || lower.Contains("kiri");
            img.sprite = LoadSprite(left ? "UI_Arrow_Left" : "UI_Arrow_Right");
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.color = Color.white;

            btn.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.75f, 1f, 1f, 1f);
            cb.pressedColor = new Color(0.45f, 0.80f, 0.90f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(1f, 1f, 1f, 0.3f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
        }
        else
        {
            img.sprite = LoadSprite("UI_Button_Normal");
            img.type = Image.Type.Sliced;
            img.fillCenter = true;
            img.color = Color.white;

            btn.transition = Selectable.Transition.SpriteSwap;
            SpriteState state = new SpriteState();
            state.highlightedSprite = LoadSprite("UI_Button_Highlighted");
            state.selectedSprite = LoadSprite("UI_Button_Highlighted");
            state.pressedSprite = LoadSprite("UI_Button_Pressed");
            state.disabledSprite = LoadSprite("UI_Button_Disabled");
            btn.spriteState = state;

            foreach (TMP_Text t in btn.GetComponentsInChildren<TMP_Text>(true))
            {
                Undo.RecordObject(t, "Tema UI");
                t.color = new Color(0.88f, 0.98f, 1f, 1f);
                EditorUtility.SetDirty(t);
            }
        }

        EditorUtility.SetDirty(img);
        EditorUtility.SetDirty(btn);
    }

    private static void StyleSlider(Slider slider)
    {
        Transform bgT = slider.transform.Find("Background");
        Image bg = bgT != null ? bgT.GetComponent<Image>() : null;
        Image fill = slider.fillRect != null ? slider.fillRect.GetComponent<Image>() : null;
        Image handle = slider.handleRect != null ? slider.handleRect.GetComponent<Image>() : null;

        SetSliced(bg, "UI_Slider_Background");
        SetSliced(fill, "UI_Slider_Fill");

        if (handle != null)
        {
            Undo.RecordObject(handle, "Tema UI");
            handle.sprite = LoadSprite("UI_Slider_Handle");
            handle.type = Image.Type.Simple;
            handle.preserveAspect = true;
            handle.color = Color.white;
            EditorUtility.SetDirty(handle);
        }
    }

    private static void StyleToggle(Toggle toggle)
    {
        Image bg = toggle.targetGraphic as Image;
        Image check = toggle.graphic as Image;

        SetSliced(bg, "UI_Toggle_Background");

        if (check != null)
        {
            Undo.RecordObject(check, "Tema UI");
            check.sprite = LoadSprite("UI_Toggle_Check");
            check.type = Image.Type.Simple;
            check.preserveAspect = true;
            check.color = Color.white;
            EditorUtility.SetDirty(check);
        }

        foreach (TMP_Text t in toggle.GetComponentsInChildren<TMP_Text>(true))
        {
            Undo.RecordObject(t, "Tema UI");
            t.color = new Color(0.88f, 0.98f, 1f, 1f);
            EditorUtility.SetDirty(t);
        }
    }

    private static void ApplySliced(GameObject[] targets, string spriteName, string undoName)
    {
        int count = 0;
        Sprite sprite = LoadSprite(spriteName);

        foreach (GameObject go in targets)
        {
            if (go == null || Skip(go)) continue;

            Image img = go.GetComponent<Image>();
            if (img == null) img = Undo.AddComponent<Image>(go);

            Undo.RecordObject(img, undoName);
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.fillCenter = true;
            img.color = Color.white;
            EditorUtility.SetDirty(img);
            count++;
        }

        MarkDirty();
        if (count == 0) EditorUtility.DisplayDialog("UI Tema", "Tidak ada objek yang diubah. Pilih objek UI (misalnya 'background') di Hierarchy dulu.", "OK");
    }

    private static void SetSliced(Image img, string spriteName)
    {
        if (img == null) return;
        Undo.RecordObject(img, "Tema UI");
        img.sprite = LoadSprite(spriteName);
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        EditorUtility.SetDirty(img);
    }

    // ------------------------------------------------------------------
    // Pembantu
    // ------------------------------------------------------------------

    private static bool Skip(GameObject go)
    {
        return go.name.Contains("NoTheme");
    }

    private static bool HasAncestorNamed(Transform t, string part)
    {
        for (Transform p = t.parent; p != null; p = p.parent)
        {
            if (p.name.ToLowerInvariant().Contains(part)) return true;
        }
        return false;
    }

    private static void MarkDirty()
    {
        EditorSceneManager.MarkAllScenesDirty();
    }

    private static string FindTexturePath(string name)
    {
        foreach (string guid in AssetDatabase.FindAssets(name + " t:Texture2D"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == name) return path;
        }
        return null;
    }

    private static Sprite LoadSprite(string name)
    {
        string path = FindTexturePath(name);
        return path == null ? null : AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void ImportSpritesSilently()
    {
        foreach (KeyValuePair<string, Vector4> pair in Borders)
        {
            string path = FindTexturePath(pair.Key);
            if (path == null) continue;
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            if (importer.textureType == TextureImporterType.Sprite && importer.spriteBorder == pair.Value) continue;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = pair.Key == "UI_Background_Menu"
                ? TextureImporterCompression.CompressedHQ
                : TextureImporterCompression.Uncompressed;
            importer.spriteBorder = pair.Value;
            importer.SaveAndReimport();
        }
    }

    // Pastikan semua sprite sudah ada dan berjenis Sprite sebelum dipakai
    private static bool EnsureSprites()
    {
        ImportSpritesSilently();

        List<string> missing = new List<string>();
        foreach (string name in Borders.Keys)
        {
            if (LoadSprite(name) == null) missing.Add(name + ".png");
        }

        if (missing.Count > 0)
        {
            EditorUtility.DisplayDialog("UI Tema",
                "Sprite berikut belum ditemukan di Assets:\n- " + string.Join("\n- ", missing) +
                "\n\nSalin folder Sprites dari paket ke dalam Assets (misalnya Assets/UI/Theme), lalu coba lagi.", "OK");
            return false;
        }
        return true;
    }
}
#endif
