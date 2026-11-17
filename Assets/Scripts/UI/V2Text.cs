using TMPro;
using UnityEngine;

// Shared text styling. The overlay material draws on top of world geometry,
// so hints, the objective line and captions can never sink into a wall
// (headset feedback: "the words bleed into the wall"). With the UI skin in
// place this also switches the text to the project font (Space Mono, or
// Rajdhani for headings) instead of TextMesh Pro's default.
public static class V2Text
{
    static Material overlay;
    static bool looked;

    public static void MakeOverlay(TMP_Text text, bool heading = false)
    {
        if (text == null) return;
        var skin = UISkin.Get();
        if (skin != null && skin.bodyOverlay != null) { UISkin.Font(text, heading, true); return; }
        if (!looked) { looked = true; overlay = Resources.Load<Material>("V2/TMPOverlay"); }
        if (overlay != null) text.fontSharedMaterial = overlay;
    }
}
