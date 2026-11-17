using TMPro;
using UnityEngine;

// The in-world "do this" prompt every interactable shows on hover: a ringed
// reticle (the leading graphic) over a dark label plate, billboarded toward
// the player and drawn on top of walls. Gold for the objective, blue for an
// optional crew log, matching the glow colours on the objects themselves.
// Built at runtime, so no prefab or scene wiring is needed.
public class FloatingHintText : MonoBehaviour
{
    public Transform anchor;
    public float height = 0.45f;
    TextMeshPro text;
    SpriteRenderer ring, plate;
    Transform ringT;
    float shownAt;
    string lastMessage;

    public static FloatingHintText Attach(Transform anchor, float height = 0.45f, float scale = 0.02f, bool optional = false)
    {
        var skin = UISkin.Get();
        var accent = optional ? UISkin.Cyan : UISkin.Amber;

        var go = new GameObject("InteractionHint");
        var hint = go.AddComponent<FloatingHintText>();
        hint.anchor = anchor;
        hint.height = height;
        go.transform.localScale = Vector3.one * scale;

        var textGO = new GameObject("Label");
        textGO.transform.SetParent(go.transform, false);
        hint.text = textGO.AddComponent<TextMeshPro>();
        hint.text.alignment = TextAlignmentOptions.Center;
        hint.text.color = optional ? UISkin.Cyan : UISkin.Ink;
        hint.text.fontSize = 36f;
        hint.text.textWrappingMode = TextWrappingModes.NoWrap;
        hint.text.characterSpacing = 4f;
        hint.text.rectTransform.sizeDelta = new Vector2(40f, 5f);
        V2Text.MakeOverlay(hint.text, true);
        if (hint.text.renderer != null) hint.text.renderer.sortingOrder = 2;

        if (skin != null)
        {
            hint.plate = MakeSprite(go.transform, "Plate", skin.panelHud, new Color(1f, 1f, 1f, 0.92f), 0);
            hint.plate.drawMode = SpriteDrawMode.Sliced;
            hint.plate.transform.localPosition = new Vector3(0f, 0f, 0.05f);

            hint.ring = MakeSprite(go.transform, "Reticle", optional ? skin.promptCyan : skin.promptAmber, Color.white, 1);
            hint.ringT = hint.ring.transform;
            hint.ringT.localPosition = new Vector3(0f, 7.4f, 0f);
            hint.ringT.localScale = Vector3.one * 3.4f;
        }
        else
        {
            hint.text.color = accent;
            hint.text.outlineWidth = 0.2f;
            hint.text.outlineColor = Color.black;
        }

        go.SetActive(false);
        return hint;
    }

    static SpriteRenderer MakeSprite(Transform parent, string name, Sprite sprite, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        var skin = UISkin.Get();
        if (skin != null && skin.imageOverlay != null) sr.sharedMaterial = skin.imageOverlay;
        return sr;
    }

    public void Show(string message)
    {
        if (text == null) return;
        if (!gameObject.activeSelf) shownAt = Time.time;
        gameObject.SetActive(true);
        if (message == lastMessage) return;
        lastMessage = message;
        text.text = message;
        if (plate != null)
        {
            text.ForceMeshUpdate();
            var size = text.GetRenderedValues(false);
            plate.size = new Vector2(Mathf.Max(9f, size.x + 4.5f), 6f);
        }
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null || anchor == null) return;
        transform.position = anchor.position + Vector3.up * height;
        transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position, Vector3.up);
        if (ringT != null)
        {
            // Pops in, then breathes so the eye is drawn to it.
            float t = Time.time - shownAt;
            float pop = Mathf.Clamp01(t / 0.18f);
            float s = 3.4f * (0.6f + 0.4f * pop) * (1f + 0.06f * Mathf.Sin(Time.time * 5f));
            ringT.localScale = Vector3.one * s;
        }
    }
}
