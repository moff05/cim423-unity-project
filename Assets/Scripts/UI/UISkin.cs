using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One place for every custom UI asset: the sprites drawn by Tools/gen_ui.py,
// the two fonts and the draw-on-top materials. The scene's canvases are
// styled once by the editor script UIBuilder; the panels the game builds at
// run time (HUD, captions, hover prompts, keyboard, waypoint) load this from
// Resources/UISkin and style themselves the same way.
[CreateAssetMenu(menuName = "Day 181/UI Skin")]
public class UISkin : ScriptableObject
{
    public static readonly Color Cyan = new Color32(89, 217, 255, 255);
    public static readonly Color Amber = new Color32(255, 184, 64, 255);
    public static readonly Color Red = new Color32(255, 92, 78, 255);
    public static readonly Color Ink = new Color32(235, 247, 255, 255);
    public static readonly Color Muted = new Color32(150, 180, 200, 255);

    [Header("Panels")]
    public Sprite panelMain, panelDialogue, panelHud, panelWarn, backdrop, divider;
    public Sprite tabCyan, tabAmber, tabRed;

    [Header("Buttons (normal / hover / pressed / disabled)")]
    public Sprite btnNormal, btnHover, btnPressed, btnDisabled;
    public Sprite btn2Normal, btn2Hover, btn2Pressed, btn2Disabled;
    public Sprite keyNormal, keyHover, keyPressed;
    public Sprite switchOn, switchOff;

    [Header("Icons")]
    public Sprite iconTrigger, iconStickMove, iconStickTurn, iconObjective, iconLog;
    public Sprite iconEcho, iconCrew, iconRadio, iconChevron;

    [Header("Big art")]
    public Sprite logo, emblemDay181, emblemSealed, emblemLogged, promptAmber, promptCyan;

    [Header("Type")]
    public TMP_FontAsset headFont, bodyFont;
    public Material headOverlay, bodyOverlay, imageOverlay;

    static UISkin cached;
    static bool looked;

    public static UISkin Get()
    {
        if (!looked) { looked = true; cached = Resources.Load<UISkin>("UISkin"); }
        return cached;
    }

    // Applies the project fonts. overlay = draw on top of walls.
    public static void Font(TMP_Text text, bool heading, bool overlay = false)
    {
        var s = Get();
        if (s == null || text == null) return;
        var f = heading ? s.headFont : s.bodyFont;
        if (f != null) text.font = f;
        var m = overlay ? (heading ? s.headOverlay : s.bodyOverlay) : null;
        if (m != null) text.fontSharedMaterial = m;
        else if (f != null) text.fontSharedMaterial = f.material;
    }

    // A sliced Image filling its parent (or the given anchors).
    public static Image AddImage(Transform parent, string name, Sprite sprite, Color color, bool overlay = false, bool sliced = true)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.type = sliced && sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        img.preserveAspect = !sliced;
        img.color = color;
        img.raycastTarget = false;
        if (overlay && Get() != null && Get().imageOverlay != null) img.material = Get().imageOverlay;
        Stretch((RectTransform)go.transform, 0, 0, 1, 1);
        return img;
    }

    public static void Stretch(RectTransform rt, float x0, float y0, float x1, float y1)
    {
        rt.anchorMin = new Vector2(x0, y0);
        rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // Sprite-swap button: a different drawn graphic for hover and press, not
    // just a colour tint, plus the hover sound and nudge from UIHoverFX.
    public static void StyleButton(Button button, bool primary)
    {
        var s = Get();
        if (s == null || button == null) return;
        var img = button.targetGraphic as Image;
        if (img == null) img = button.GetComponent<Image>();
        if (img == null) return;
        img.sprite = primary ? s.btnNormal : s.btn2Normal;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        button.targetGraphic = img;
        button.transition = Selectable.Transition.SpriteSwap;
        button.spriteState = new SpriteState
        {
            highlightedSprite = primary ? s.btnHover : s.btn2Hover,
            selectedSprite = primary ? s.btnNormal : s.btn2Normal,
            pressedSprite = primary ? s.btnPressed : s.btn2Pressed,
            disabledSprite = primary ? s.btnDisabled : s.btn2Disabled,
        };
        if (button.GetComponent<UIHoverFX>() == null) button.gameObject.AddComponent<UIHoverFX>();
        var fx = button.GetComponent<UIHoverFX>();
        fx.normalLabel = primary ? Amber : Cyan;
        fx.hoverLabel = Ink;
        fx.pressedLabel = new Color32(8, 18, 30, 255);
        foreach (var t in button.GetComponentsInChildren<TMP_Text>(true))
        {
            Font(t, true);
            t.color = fx.normalLabel;
            t.characterSpacing = 6f;
        }
    }
}
