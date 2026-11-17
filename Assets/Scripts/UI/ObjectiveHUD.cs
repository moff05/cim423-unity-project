using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Persistent "what do I do next" readout - per direct, repeated feedback
// ("the next item on the list should have a yellow glow or something...
// very obvious what the next thing to do is"). The current step's object
// already pulses gold, but that only helps once you're already looking at
// the right thing. This says it in words, independent of where you're
// looking, and updates automatically as InteractionSequencer advances.
//
// Self-installs at runtime (same "no scene wiring needed" pattern
// TwistHandle already used for its own hint text), so it works without
// touching the scene file.
//
// Uses WorldSpaceUIFollow with continuousFollow=false (snap only when the
// player turns far enough away, not every single frame) rather than a raw
// camera-locked billboard. A HUD element that rigidly chases your head
// every frame is exactly the "the background moves with me" bug already
// found and fixed on DialogueCanvas - this deliberately reuses that same,
// now-correct, non-chasing follow behavior instead of reintroducing it
// here for a different element.
public class ObjectiveHUD : MonoBehaviour
{
    // Created by V2Bootstrap on every scene load (so it survives Restart).

    CanvasGroup canvasGroup;
    TMP_Text text;
    TMP_Text logs;
    string lastShown;
    string lastLine;
    ArtifactInteractable artifact;

    void Awake()
    {
        var canvasGO = new GameObject("ObjectiveHUDCanvas");
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasGroup = canvasGO.AddComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        var rt = canvasGO.GetComponent<RectTransform>();
        // Tall canvas with the text pinned to its top edge: the line sits
        // above the player's eyeline instead of across the middle of it.
        rt.sizeDelta = new Vector2(1100, 760);
        canvasGO.transform.localScale = Vector3.one * 0.0009f;

        var follow = canvasGO.AddComponent<WorldSpaceUIFollow>();
        follow.distance = 1.3f;
        follow.continuousFollow = false;
        follow.repositionAngle = 30f;
        follow.distanceTolerance = 0.5f;

        // Framed plate pinned to the top of the canvas: above the eyeline.
        var skin = UISkin.Get();
        var plateRT = new GameObject("ObjectivePlate", typeof(RectTransform)).GetComponent<RectTransform>();
        plateRT.SetParent(canvasGO.transform, false);
        UISkin.Stretch(plateRT, 0.12f, 0.80f, 0.88f, 1f);
        if (skin != null)
        {
            UISkin.AddImage(plateRT, "Plate", skin.panelHud, new Color(1f, 1f, 1f, 0.95f), overlay: true);
            var icon = UISkin.AddImage(plateRT, "Diamond", skin.iconObjective, UISkin.Amber, overlay: true, sliced: false);
            UISkin.Stretch(icon.rectTransform, 0.03f, 0.22f, 0.12f, 0.78f);
            var tag = new GameObject("Tag", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            tag.transform.SetParent(plateRT, false);
            UISkin.Stretch(tag.rectTransform, 0.15f, 0.60f, 0.97f, 0.93f);
            tag.text = "NEXT OBJECTIVE";
            tag.fontSize = 26f;
            tag.characterSpacing = 10f;
            tag.color = UISkin.Amber;
            tag.alignment = TextAlignmentOptions.Left;
            V2Text.MakeOverlay(tag, true);
            logs = new GameObject("Logs", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            logs.transform.SetParent(plateRT, false);
            UISkin.Stretch(logs.rectTransform, 0.5f, 0.60f, 0.96f, 0.93f);
            logs.fontSize = 24f;
            logs.color = UISkin.Cyan;
            logs.alignment = TextAlignmentOptions.Right;
            V2Text.MakeOverlay(logs);
        }

        var textGO = new GameObject("ObjectiveText");
        textGO.transform.SetParent(plateRT, false);
        text = textGO.AddComponent<TextMeshProUGUI>();
        text.alignment = TextAlignmentOptions.Left;
        text.enableAutoSizing = true;
        text.fontSizeMin = 26f;
        text.fontSizeMax = 38f;
        text.color = UISkin.Ink;
        text.text = "";
        V2Text.MakeOverlay(text);
        if (skin == null) { text.outlineWidth = 0.25f; text.outlineColor = Color.black; }
        UISkin.Stretch(text.rectTransform, 0.15f, 0.10f, 0.97f, 0.60f);

        canvasGroup.alpha = 0f;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.StoryStarted) { canvasGroup.alpha = 0f; return; }

        var seq = InteractionSequencer.Instance;
        string stepId = seq != null ? seq.CurrentStepId : null;

        if (stepId == "artifact")
        {
            if (artifact == null) artifact = FindFirstObjectByType<ArtifactInteractable>(FindObjectsInactive.Include);
            if (artifact != null && artifact.HasTriggered) { canvasGroup.alpha = 0f; return; }
        }

        string desc = seq != null ? seq.CurrentStepDescription : null;
        if (desc == null) { canvasGroup.alpha = 0f; return; }

        canvasGroup.alpha = 1f;
        if (desc != lastShown)
        {
            lastShown = desc;
        }
        string line = UISkin.Get() != null ? desc : "NEXT: " + desc;
        string logLine = StoryState.LogsFound > 0 ? "CREW LOGS " + StoryState.LogsFound + "/" + StoryState.TotalLogs : "";
        if (logs != null) logs.text = logLine;
        else if (logLine.Length > 0) line += "\n<size=70%><color=#59D9FF>" + logLine + "</color></size>";
        if (line != lastLine)
        {
            lastLine = line;
            text.text = line;
        }
    }
}
