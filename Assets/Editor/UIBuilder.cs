#if UNITY_EDITOR
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

// Final-project UI redesign. Replaces every stock Unity UI element (flat
// Image boxes, the default LiberationSans font) with the custom art drawn by
// Tools/gen_ui.py: start screen with a logo, briefing and illustrated
// controls; dialogue box with speaker tags; terminal panel; and an end screen
// with a per-ending emblem and run summary. Safe to run repeatedly: anything
// it adds is deleted and rebuilt by name. V2Builder calls it at the end, so
// "Rebuild v2 content" can no longer put the old UI back.
public static class UIBuilder
{
    const string Art = "Assets/Art/UI/";
    const string Spr = Art + "Sprites/";
    static readonly Color Clear = new Color(1, 1, 1, 0);

    [MenuItem("Day 181/Rebuild UI")]
    public static void RebuildMenu()
    {
        Apply();
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[UIBuilder] done");
    }

    public static void Apply()
    {
        ImportSprites();
        var skin = BuildSkin();
        StyleStart(skin);
        StyleDialogue(skin);
        StyleInfo(skin);
        StyleEnd(skin);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    // ------------------------------------------------------------ assets

    static void ImportSprites()
    {
        foreach (var path in Directory.GetFiles(Spr, "*.png"))
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            string n = Path.GetFileNameWithoutExtension(path);
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.mipmapEnabled = false;
            settings.alphaIsTransparency = true;
            settings.filterMode = FilterMode.Bilinear;
            settings.spritePixelsPerUnit = 100;
            ti.SetTextureSettings(settings);
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.spriteBorder = Border(n);
            ti.SaveAndReimport();
        }
    }

    // 9-slice borders (left, bottom, right, top) in pixels, per sprite family.
    static Vector4 Border(string n)
    {
        if (n == "panel_hud") return new Vector4(32, 32, 32, 32);
        if (n.StartsWith("panel_")) return new Vector4(48, 48, 48, 48);
        if (n.StartsWith("btn")) return new Vector4(56, 36, 40, 36);
        if (n.StartsWith("key_")) return new Vector4(24, 24, 24, 24);
        if (n.StartsWith("tab_")) return new Vector4(28, 0, 28, 0);
        if (n == "divider") return new Vector4(220, 0, 220, 0);
        return Vector4.zero;
    }

    static Sprite S(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(Spr + n + ".png");

    static TMP_FontAsset MakeFont(string ttf, string name)
    {
        string path = Art + "Fonts/" + name + ".asset";
        var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (fa != null) return fa;
        var font = AssetDatabase.LoadAssetAtPath<Font>(Art + "Fonts/" + ttf);
        fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
        fa.name = name;
        AssetDatabase.CreateAsset(fa, path);
        fa.atlasTextures[0].name = name + " Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        fa.material.name = name + " Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        // Every character the game prints, baked in ahead of time.
        string chars = "";
        for (char c = ' '; c <= '~'; c++) chars += c;
        fa.TryAddCharacters(chars + "·—–…’‘“”×°");
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        return fa;
    }

    static Material OverlayFor(TMP_FontAsset fa, string name)
    {
        string path = "Assets/Resources/V2/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(fa.material); AssetDatabase.CreateAsset(m, path); }
        m.CopyPropertiesFromMaterial(fa.material);
        m.shader = Shader.Find("TextMeshPro/Distance Field Overlay");
        m.renderQueue = 4000;
        EditorUtility.SetDirty(m);
        return m;
    }

    static UISkin BuildSkin()
    {
        string path = "Assets/Resources/UISkin.asset";
        var skin = AssetDatabase.LoadAssetAtPath<UISkin>(path);
        if (skin == null) { skin = ScriptableObject.CreateInstance<UISkin>(); AssetDatabase.CreateAsset(skin, path); }

        skin.panelMain = S("panel_main"); skin.panelDialogue = S("panel_dialogue"); skin.panelHud = S("panel_hud");
        skin.panelWarn = S("panel_warn"); skin.backdrop = S("backdrop"); skin.divider = S("divider");
        skin.tabCyan = S("tab_cyan"); skin.tabAmber = S("tab_amber"); skin.tabRed = S("tab_red");
        skin.btnNormal = S("btn_normal"); skin.btnHover = S("btn_hover"); skin.btnPressed = S("btn_pressed"); skin.btnDisabled = S("btn_disabled");
        skin.btn2Normal = S("btn2_normal"); skin.btn2Hover = S("btn2_hover"); skin.btn2Pressed = S("btn2_pressed"); skin.btn2Disabled = S("btn2_disabled");
        skin.keyNormal = S("key_normal"); skin.keyHover = S("key_hover"); skin.keyPressed = S("key_pressed");
        skin.switchOn = S("switch_on"); skin.switchOff = S("switch_off");
        skin.iconTrigger = S("icon_trigger"); skin.iconStickMove = S("icon_stick_move"); skin.iconStickTurn = S("icon_stick_turn");
        skin.iconObjective = S("icon_objective"); skin.iconLog = S("icon_log"); skin.iconEcho = S("icon_echo");
        skin.iconCrew = S("icon_crew"); skin.iconRadio = S("icon_radio"); skin.iconChevron = S("icon_chevron");
        skin.logo = S("logo_day181"); skin.emblemDay181 = S("emblem_day181"); skin.emblemSealed = S("emblem_sealed");
        skin.emblemLogged = S("emblem_logged"); skin.promptAmber = S("prompt_amber"); skin.promptCyan = S("prompt_cyan");

        skin.headFont = MakeFont("Rajdhani-Bold.ttf", "Rajdhani-Bold SDF");
        skin.bodyFont = MakeFont("SpaceMono-Regular.ttf", "SpaceMono-Regular SDF");
        skin.headOverlay = OverlayFor(skin.headFont, "TMPOverlay_Head");
        skin.bodyOverlay = OverlayFor(skin.bodyFont, "TMPOverlay_Body");

        string imPath = Art + "UIOverlay.mat";
        var im = AssetDatabase.LoadAssetAtPath<Material>(imPath);
        if (im == null) { im = new Material(Shader.Find("Day181/Overlay")); AssetDatabase.CreateAsset(im, imPath); }
        im.renderQueue = 3990;
        EditorUtility.SetDirty(im);
        skin.imageOverlay = im;

        EditorUtility.SetDirty(skin);
        AssetDatabase.SaveAssets();
        return skin;
    }

    // ------------------------------------------------------------ helpers

    static RectTransform Find(string name)
    {
        foreach (var rt in Resources.FindObjectsOfTypeAll<RectTransform>())
            if (rt.name == name && rt.gameObject.scene.IsValid()) return rt;
        return null;
    }

    static void Kill(Transform parent, string name)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
            if (parent.GetChild(i).name == name) Object.DestroyImmediate(parent.GetChild(i).gameObject);
    }

    static RectTransform Node(Transform parent, string name, float x0, float y0, float x1, float y1)
    {
        Kill(parent, name);
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.gameObject.layer = parent.gameObject.layer;
        A(rt, x0, y0, x1, y1);
        return rt;
    }

    static void A(RectTransform rt, float x0, float y0, float x1, float y1)
    {
        rt.anchorMin = new Vector2(x0, y0);
        rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        EditorUtility.SetDirty(rt);
    }

    static Image Img(Transform parent, string name, Sprite sprite, Color color, float x0, float y0, float x1, float y1, bool keepAspect = false)
    {
        var rt = Node(parent, name, x0, y0, x1, y1);
        var img = rt.gameObject.AddComponent<Image>();
        Skin(img, sprite, color, keepAspect);
        return img;
    }

    static void Skin(Image img, Sprite sprite, Color color, bool keepAspect = false)
    {
        img.sprite = sprite;
        img.color = color;
        img.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        img.preserveAspect = keepAspect;
        img.raycastTarget = false;
        EditorUtility.SetDirty(img);
    }

    static TextMeshProUGUI Txt(Transform parent, string name, string text, UISkin skin, bool head, float size, Color color, TextAlignmentOptions align, float x0, float y0, float x1, float y1)
    {
        var rt = Node(parent, name, x0, y0, x1, y1);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        Type(t, skin, head, size, color, align);
        t.text = text;
        return t;
    }

    static void Type(TMP_Text t, UISkin skin, bool head, float size, Color color, TextAlignmentOptions align)
    {
        t.font = head ? skin.headFont : skin.bodyFont;
        t.fontSharedMaterial = t.font.material;
        t.fontSize = size;
        t.enableAutoSizing = false;
        t.color = color;
        t.alignment = align;
        t.fontStyle = FontStyles.Normal;
        t.characterSpacing = head ? 6f : 0f;
        t.raycastTarget = false;
        t.outlineWidth = 0f;
        EditorUtility.SetDirty(t);
    }

    static void StyleButton(RectTransform rt, UISkin skin, bool primary, string label)
    {
        var b = rt.GetComponent<Button>();
        var img = rt.GetComponent<Image>();
        Skin(img, primary ? skin.btnNormal : skin.btn2Normal, Color.white);
        img.raycastTarget = true;
        b.targetGraphic = img;
        b.transition = Selectable.Transition.SpriteSwap;
        b.spriteState = new SpriteState
        {
            highlightedSprite = primary ? skin.btnHover : skin.btn2Hover,
            selectedSprite = primary ? skin.btnNormal : skin.btn2Normal,
            pressedSprite = primary ? skin.btnPressed : skin.btn2Pressed,
            disabledSprite = primary ? skin.btnDisabled : skin.btn2Disabled,
        };
        var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
        var fx = rt.GetComponent<UIHoverFX>();
        if (fx == null) fx = rt.gameObject.AddComponent<UIHoverFX>();
        fx.normalLabel = primary ? UISkin.Amber : UISkin.Cyan;
        fx.hoverLabel = UISkin.Ink;
        fx.pressedLabel = new Color32(8, 18, 30, 255);
        var t = rt.GetComponentInChildren<TMP_Text>(true);
        if (t != null)
        {
            Type(t, skin, true, primary ? 54f : 40f, fx.normalLabel, TextAlignmentOptions.Center);
            t.characterSpacing = 8f;
            if (label != null) t.text = label;
            var trt = t.rectTransform;
            A(trt, 0.08f, 0f, 1f, 1f);
        }
        EditorUtility.SetDirty(b);
        EditorUtility.SetDirty(fx);
    }

    // ------------------------------------------------------------ screens

    static void StyleStart(UISkin skin)
    {
        var panel = Find("TerminalPanel");
        if (panel == null) { Debug.LogWarning("[UIBuilder] no TerminalPanel"); return; }
        // Same placement as V2Builder.BuildCockpit: clear of the dashboard.
        var canvasT = panel.GetComponentInParent<Canvas>().transform;
        if (canvasT.parent != null && canvasT.parent.name == "Cockpit")
        {
            canvasT.localPosition = new Vector3(0f, 1.66f, 1.35f);
            canvasT.localScale = Vector3.one * 0.00056f;
            EditorUtility.SetDirty(canvasT);
        }
        A(panel, 0.1f, 0.03f, 0.9f, 0.97f);
        Skin(panel.GetComponent<Image>(), skin.panelMain, Color.white);
        var border = Find("TerminalBorder"); if (border != null) border.gameObject.SetActive(false);
        var oldTitle = Find("TerminalTitle"); if (oldTitle != null) oldTitle.gameObject.SetActive(false);
        var oldHint = Find("ControlsHint"); if (oldHint != null) oldHint.gameObject.SetActive(false);

        // Logo and briefing: who you are and why you are here.
        Img(panel, "Logo", skin.logo, Color.white, 0.06f, 0.865f, 0.94f, 0.975f, true);
        Img(panel, "Divider1", skin.divider, Color.white, 0.06f, 0.852f, 0.94f, 0.862f);
        Txt(panel, "Briefing",
            "You fly salvage with <color=#59D9FF>ECHO</color>, your ship's AI. Today's job: a research station that went silent six months ago with five crew aboard. Strip it for parts. ECHO says it is a routine job.",
            skin, false, 34f, UISkin.Ink, TextAlignmentOptions.Center, 0.06f, 0.765f, 0.94f, 0.85f);

        // How to play, as five illustrated tiles.
        Txt(panel, "HowToLabel", "HOW TO PLAY", skin, true, 34f, UISkin.Amber, TextAlignmentOptions.Center, 0.06f, 0.728f, 0.94f, 0.762f);
        var row = Node(panel, "HowToPlay", 0.05f, 0.585f, 0.95f, 0.725f);
        var tiles = new (Sprite icon, Color col, string label)[]
        {
            (skin.iconTrigger, UISkin.Ink, "TRIGGER\n<size=75%>select and grab</size>"),
            (skin.iconStickMove, UISkin.Ink, "LEFT STICK\n<size=75%>move</size>"),
            (skin.iconStickTurn, UISkin.Ink, "RIGHT STICK\n<size=75%>turn</size>"),
            (skin.iconObjective, UISkin.Amber, "GOLD GLOW\n<size=75%>your next job</size>"),
            (skin.iconLog, UISkin.Cyan, "BLUE GLOW\n<size=75%>optional crew log</size>"),
        };
        for (int i = 0; i < tiles.Length; i++)
        {
            float x0 = i / 5f, x1 = (i + 1) / 5f;
            var tile = Img(row, "Tile" + i, skin.panelHud, new Color(1, 1, 1, 0.9f), x0 + 0.008f, 0f, x1 - 0.008f, 1f);
            Img(tile.transform, "Icon", tiles[i].icon, tiles[i].col, 0.3f, 0.47f, 0.7f, 0.93f, true);
            var l = Txt(tile.transform, "Label", tiles[i].label, skin, true, 36f, tiles[i].col, TextAlignmentOptions.Center, 0.03f, 0.03f, 0.97f, 0.46f);
            l.characterSpacing = 2f;
            l.lineSpacing = -22f;
        }

        // Call sign.
        var sub = Find("TerminalSub");
        if (sub != null)
        {
            sub.gameObject.SetActive(true);
            A(sub, 0.12f, 0.535f, 0.88f, 0.575f);
            var st = sub.GetComponent<TMP_Text>();
            Type(st, skin, true, 34f, UISkin.Amber, TextAlignmentOptions.Center);
            st.text = "ENTER YOUR CALL SIGN";
        }
        var input = Find("CallSignInput");
        if (input != null)
        {
            A(input, 0.2f, 0.465f, 0.8f, 0.53f);
            Skin(input.GetComponent<Image>(), skin.btn2Normal, Color.white);
            input.GetComponent<Image>().raycastTarget = true;
            var field = input.GetComponent<TMP_InputField>();
            field.caretColor = UISkin.Amber;
            field.customCaretColor = true;
            field.selectionColor = new Color(UISkin.Cyan.r, UISkin.Cyan.g, UISkin.Cyan.b, 0.35f);
            if (field.textComponent != null) { Type(field.textComponent, skin, true, 48f, UISkin.Ink, TextAlignmentOptions.Center); field.textComponent.characterSpacing = 12f; }
            if (field.placeholder is TMP_Text ph) { Type(ph, skin, false, 26f, new Color(0.6f, 0.72f, 0.8f, 0.7f), TextAlignmentOptions.Center); ph.text = "use the keys below"; }
            field.fontAsset = skin.headFont;
            EditorUtility.SetDirty(field);
        }
        var keyboard = Find("OnScreenKeyboard");
        if (keyboard != null) A(keyboard, 0.08f, 0.14f, 0.92f, 0.45f);

        // Bottom row: comfort toggles either side of BEGIN.
        var begin = Find("BeginButton");
        if (begin != null) { A(begin, 0.33f, 0.035f, 0.67f, 0.115f); StyleButton(begin, skin, true, "BEGIN"); }
        foreach (var (name, x0, x1) in new[] { ("TurnToggle", 0.04f, 0.31f), ("VignetteToggle", 0.69f, 0.96f) })
        {
            var tg = Find(name);
            if (tg == null) continue;
            A(tg, x0, 0.045f, x1, 0.105f);
            StyleButton(tg, skin, false, null);
            var label = tg.GetComponentInChildren<TMP_Text>(true);
            label.fontSize = 30f;
            label.characterSpacing = 4f;
            label.text = name == "TurnToggle" ? "TURN: SNAP" : "VIGNETTE: OFF";
            A(label.rectTransform, 0.08f, 0f, 0.72f, 1f);
            var sw = Img(tg, "Switch", skin.switchOff, Color.white, 0.72f, 0.2f, 0.94f, 0.8f, true);
            var ctb = tg.GetComponent<ComfortToggleButton>();
            ctb.switchImage = sw;
            EditorUtility.SetDirty(ctb);
        }

        var backdrop = Find("StartBackdrop");
        if (backdrop != null) Skin(backdrop.GetComponent<Image>(), skin.backdrop, Color.white);
    }

    static void StyleDialogue(UISkin skin)
    {
        var bar = Find("DialogueBar");
        if (bar == null) return;
        A(bar, 0.1f, 0.03f, 0.9f, 0.33f);
        Skin(bar.GetComponent<Image>(), skin.panelDialogue, Color.white);

        var tab = Img(bar, "SpeakerTab", skin.tabCyan, Color.white, 0.025f, 0.80f, 0.36f, 0.99f);
        tab.transform.SetSiblingIndex(0);
        Img(tab.transform, "SpeakerIcon", skin.iconEcho, new Color32(8, 18, 30, 255), 0.07f, 0.12f, 0.19f, 0.88f, true);
        var speaker = Find("SpeakerText");
        A(speaker, 0.12f, 0.80f, 0.35f, 0.99f);
        var stt = speaker.GetComponent<TMP_Text>();
        Type(stt, skin, true, 44f, new Color32(8, 18, 30, 255), TextAlignmentOptions.Left);
        stt.characterSpacing = 10f;
        speaker.SetAsLastSibling();

        var body = Find("BodyText");
        A(body, 0.045f, 0.13f, 0.955f, 0.76f);
        var bt = body.GetComponent<TMP_Text>();
        Type(bt, skin, false, 38f, UISkin.Ink, TextAlignmentOptions.TopLeft);
        bt.enableAutoSizing = true; bt.fontSizeMin = 24f; bt.fontSizeMax = 38f;
        bt.lineSpacing = 8f;
        bt.text = "";

        var cont = Find("ContinuePrompt");
        if (cont != null)
        {
            cont.anchorMin = cont.anchorMax = new Vector2(0.97f, 0.06f);
            cont.pivot = new Vector2(1f, 0f);
            cont.sizeDelta = new Vector2(420f, 56f);
            cont.anchoredPosition = Vector2.zero;
            var ct = cont.GetComponent<TMP_Text>();
            Type(ct, skin, true, 34f, UISkin.Amber, TextAlignmentOptions.Right);
            ct.text = "PULL TRIGGER";
            ct.characterSpacing = 8f;
            var chev = Img(cont, "Chevron", skin.iconChevron, UISkin.Amber, 1f, 0.05f, 1f, 0.95f, true);
            chev.rectTransform.pivot = new Vector2(0f, 0.5f);
            chev.rectTransform.sizeDelta = new Vector2(50f, 0f);
            chev.rectTransform.anchoredPosition = new Vector2(4f, 0f);
            if (cont.GetComponent<UIPulse>() == null) cont.gameObject.AddComponent<UIPulse>();
        }
    }

    static void StyleInfo(UISkin skin)
    {
        var info = Find("InfoPanel");
        if (info == null) return;
        Skin(info.GetComponent<Image>(), skin.panelMain, Color.white);
        var border = Find("InfoPanel_Border"); if (border != null) border.gameObject.SetActive(false);
        var title = Find("InfoTitle");
        A(title, 0.06f, 0.83f, 0.94f, 0.95f);
        var tt = title.GetComponent<TMP_Text>();
        Type(tt, skin, true, 54f, UISkin.Amber, TextAlignmentOptions.Left);
        tt.characterSpacing = 10f;
        Img(info, "TitleRule", skin.divider, Color.white, 0.06f, 0.80f, 0.94f, 0.82f);
        var body = Find("InfoBody");
        A(body, 0.06f, 0.08f, 0.94f, 0.78f);
        var bt = body.GetComponent<TMP_Text>();
        Type(bt, skin, false, 36f, UISkin.Ink, TextAlignmentOptions.TopLeft);
        bt.enableAutoSizing = true; bt.fontSizeMin = 22f; bt.fontSizeMax = 38f;
        bt.lineSpacing = 10f;
        bt.text = "";
    }

    static void StyleEnd(UISkin skin)
    {
        var title = Find("EndTitle");
        if (title == null) return;
        // Lift the scene's own elements out of any previous EndPanel before it
        // is deleted and rebuilt.
        var canvas = title.GetComponentInParent<Canvas>().transform;
        foreach (var n in new[] { "EndTitle", "EndBody", "RestartButton" }) { var e = Find(n); if (e != null) e.SetParent(canvas, false); }
        var backdrop = Find("EndBackdrop");
        if (backdrop != null) Skin(backdrop.GetComponent<Image>(), skin.backdrop, Color.white);

        var panel = Img(canvas, "EndPanel", skin.panelMain, Color.white, 0.24f, 0.04f, 0.76f, 0.96f);
        panel.transform.SetSiblingIndex(backdrop != null ? backdrop.GetSiblingIndex() + 1 : 0);

        Img(panel.transform, "EndEmblem", skin.emblemSealed, Color.white, 0.38f, 0.70f, 0.62f, 0.96f, true);
        Txt(panel.transform, "EndKicker", "ENDING  //  YOU SEALED IT", skin, false, 26f, UISkin.Red, TextAlignmentOptions.Center, 0.05f, 0.635f, 0.95f, 0.69f);

        title.SetParent(panel.transform, false);
        A(title, 0.05f, 0.52f, 0.95f, 0.64f);
        var tt = title.GetComponent<TMP_Text>();
        Type(tt, skin, true, 96f, UISkin.Red, TextAlignmentOptions.Center);
        tt.characterSpacing = 12f;
        // "COORDINATES LOGGED" is twice as long as "DAY 181": shrink to fit on one line.
        tt.textWrappingMode = TextWrappingModes.NoWrap;
        tt.enableAutoSizing = true; tt.fontSizeMin = 48f; tt.fontSizeMax = 96f;

        Img(panel.transform, "EndRule", skin.divider, Color.white, 0.2f, 0.505f, 0.8f, 0.52f);

        var body = Find("EndBody");
        body.SetParent(panel.transform, false);
        A(body, 0.08f, 0.27f, 0.92f, 0.49f);
        var bt = body.GetComponent<TMP_Text>();
        Type(bt, skin, false, 32f, UISkin.Ink, TextAlignmentOptions.Center);
        bt.enableAutoSizing = true; bt.fontSizeMin = 22f; bt.fontSizeMax = 32f;
        bt.lineSpacing = 6f;

        var stats = Node(panel.transform, "StatsRow", 0.08f, 0.165f, 0.92f, 0.25f);
        Img(stats, "StatsPlate", skin.panelHud, new Color(1, 1, 1, 0.9f), 0f, 0f, 1f, 1f);
        for (int i = 0; i < 5; i++)
            Img(stats, "LogPip" + i, skin.iconObjective, UISkin.Cyan, 0.03f + i * 0.055f, 0.2f, 0.08f + i * 0.055f, 0.8f, true);
        var es = Txt(stats, "EndStats", "CREW LOGS 0/5   TIME ABOARD 0:00", skin, false, 26f, UISkin.Cyan, TextAlignmentOptions.Right, 0.31f, 0f, 0.97f, 1f);
        es.textWrappingMode = TextWrappingModes.NoWrap;
        es.enableAutoSizing = true; es.fontSizeMin = 16f; es.fontSizeMax = 26f;

        var restart = Find("RestartButton");
        restart.SetParent(panel.transform, false);
        A(restart, 0.28f, 0.035f, 0.72f, 0.135f);
        StyleButton(restart, skin, true, "PLAY AGAIN");
    }
}
#endif
