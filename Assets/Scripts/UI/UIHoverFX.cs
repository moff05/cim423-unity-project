using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Hover feedback for every custom button. The sprite swap (UISkin.StyleButton)
// changes the frame; this adds the rest of the "you can press this" signal:
// the label changes colour, the button grows slightly, a tick plays, and the
// controller buzzes on hover and press. Works with the XR ray because the
// TrackedDeviceGraphicRaycaster sends normal pointer events.
public class UIHoverFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public Color normalLabel = Color.white, hoverLabel = Color.white, pressedLabel = Color.black;
    public float hoverScale = 1.05f;

    TMP_Text[] labels;
    Selectable selectable;
    Vector3 baseScale;
    float targetScale = 1f;
    bool hovered;

    void Awake()
    {
        labels = GetComponentsInChildren<TMP_Text>(true);
        selectable = GetComponent<Selectable>();
        baseScale = transform.localScale;
    }

    bool Live => selectable == null || selectable.IsInteractable();

    public void OnPointerEnter(PointerEventData e)
    {
        if (!Live) return;
        hovered = true;
        targetScale = hoverScale;
        SetLabel(hoverLabel);
        V2Audio.Play2D("LogBlip", 0.18f);
        Buzz(e, 0.15f, 0.03f);
    }

    public void OnPointerExit(PointerEventData e)
    {
        hovered = false;
        targetScale = 1f;
        SetLabel(normalLabel);
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (!Live) return;
        targetScale = 0.97f;
        SetLabel(pressedLabel);
        Buzz(e, 0.4f, 0.06f);
    }

    public void OnPointerUp(PointerEventData e)
    {
        targetScale = hovered ? hoverScale : 1f;
        SetLabel(hovered ? hoverLabel : normalLabel);
    }

    void OnDisable()
    {
        hovered = false;
        targetScale = 1f;
        transform.localScale = baseScale;
        SetLabel(normalLabel);
    }

    void Update()
    {
        float k = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
        transform.localScale = Vector3.Lerp(transform.localScale, baseScale * targetScale, k);
    }

    void SetLabel(Color c)
    {
        if (labels == null) return;
        foreach (var l in labels) if (l != null) l.color = c;
    }

    // Haptic tick on whichever controller is pointing, if it supports it.
    static void Buzz(PointerEventData e, float amplitude, float seconds)
    {
        if (e is UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceEventData td && td.interactor is Component c)
        {
            var player = c.GetComponentInParent<UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics.HapticImpulsePlayer>();
            if (player != null) player.SendHapticImpulse(amplitude, seconds);
        }
    }
}
