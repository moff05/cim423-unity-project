using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Start-screen button that flips one comfort option and shows its state.
public class ComfortToggleButton : MonoBehaviour
{
    public enum Option { TurnMode, Vignette }
    public Option option;
    public TMP_Text label;
    // On/off switch graphic beside the label (set by UIBuilder).
    public Image switchImage;

    void Awake()
    {
        var button = GetComponent<Button>();
        if (button != null) button.onClick.AddListener(Toggle);
        Refresh();
    }

    void Toggle()
    {
        if (option == Option.TurnMode) ComfortSettings.SmoothTurn = !ComfortSettings.SmoothTurn;
        else ComfortSettings.Vignette = !ComfortSettings.Vignette;
        Refresh();
    }

    void Refresh()
    {
        if (switchImage != null && UISkin.Get() != null)
        {
            bool on = option == Option.TurnMode ? ComfortSettings.SmoothTurn : ComfortSettings.Vignette;
            switchImage.sprite = on ? UISkin.Get().switchOn : UISkin.Get().switchOff;
        }
        if (label == null) return;
        label.text = option == Option.TurnMode
            ? "TURN: " + (ComfortSettings.SmoothTurn ? "SMOOTH" : "SNAP")
            : "VIGNETTE: " + (ComfortSettings.Vignette ? "ON" : "OFF");
    }
}
