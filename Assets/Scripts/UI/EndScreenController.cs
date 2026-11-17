using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EndScreenController : MonoBehaviour
{
    public CanvasGroup canvasGroup;
    public Button restartButton;

    void Awake()
    {
        // Diagnostic breadcrumbs, same pattern as ArtifactInteractable's
        // [ArtifactEnding] logs - added after "restart and quit don't
        // work" couldn't be reproduced or confirmed from the last device
        // test (the app was paused ~15s after the ending sequence
        // completed, before there was clear evidence either button was
        // ever actually pressed). Tagged [EndScreen], visible via
        // adb logcat.
        Debug.Log("[EndScreen] Awake - canvasGroup=" + (canvasGroup != null) + " restartButton=" + (restartButton != null));
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }
        if (restartButton != null) restartButton.onClick.AddListener(OnRestart);
    }

    // Which ending text to show depends on the final choice and on how many
    // crew logs the player actually read: what ECHO told them vs. what they
    // found out for themselves.
    public void Show(EndingKind kind)
    {
        string title, body;
        bool informed = StoryState.Informed;
        switch (kind)
        {
            case EndingKind.Day181:
                title = "DAY 181";
                body = "For the five crew, mission Day 181 never ended. They are still inside it, and for twelve seconds, so were you. ECHO has not stopped listening.";
                break;
            case EndingKind.Sealed:
                title = "STATION SEALED";
                body = informed
                    ? "You knew they were still in there, and you sealed it anyway. Maybe that was mercy. ECHO has not spoken since."
                    : "You cut the power and sealed the lab. The transmission stopped. ECHO has not spoken since, and you never learned why.";
                break;
            default:
                title = "COORDINATES LOGGED";
                body = "You logged the station for recovery and left. Whatever happened to the crew on Day 181, you never found out. They left more behind than you read.";
                break;
        }
        var skin = UISkin.Get();
        string stats = "CREW LOGS " + StoryState.LogsFound + "/" + StoryState.TotalLogs;
        var gm = GameManager.Instance;
        if (gm != null && gm.StoryStarted)
        {
            int secs = Mathf.RoundToInt(Time.time - gm.StoryStartTime);
            stats += "   TIME ABOARD " + (secs / 60) + ":" + (secs % 60).ToString("00");
        }
        // The stats get their own line in the redesigned screen; the old one
        // appends them to the body.
        bool hasStatsLine = false;
        foreach (var t in GetComponentsInChildren<TMP_Text>(true))
            if (t.name == "EndStats") { t.text = stats; hasStatsLine = true; }
        if (!hasStatsLine) body += "\n\n<color=#59D9FF>" + stats + "</color>";
        foreach (var t in GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.name == "EndTitle") t.text = title;
            else if (t.name == "EndBody") t.text = body;
            else if (t.name == "EndKicker") t.text = kind == EndingKind.Day181 ? "ENDING  //  YOU STAYED" : kind == EndingKind.Sealed ? "ENDING  //  YOU SEALED IT" : "ENDING  //  YOU LEFT";
        }
        // Emblem and accent colour per ending: gold artifact, red seal, cyan beacon.
        if (skin != null)
        {
            var accent = kind == EndingKind.Day181 ? UISkin.Amber : kind == EndingKind.Sealed ? UISkin.Red : UISkin.Cyan;
            foreach (var img in GetComponentsInChildren<UnityEngine.UI.Image>(true))
                if (img.name == "EndEmblem")
                    img.sprite = kind == EndingKind.Day181 ? skin.emblemDay181 : kind == EndingKind.Sealed ? skin.emblemSealed : skin.emblemLogged;
            foreach (var t in GetComponentsInChildren<TMP_Text>(true))
                if (t.name == "EndTitle" || t.name == "EndKicker") t.color = accent;
            // Log pips: one diamond per crew log, lit if found.
            int i = 0;
            foreach (var img in GetComponentsInChildren<UnityEngine.UI.Image>(true))
                if (img.name.StartsWith("LogPip"))
                {
                    img.color = i < StoryState.LogsFound ? UISkin.Cyan : new Color(0.35f, 0.45f, 0.55f, 0.6f);
                    i++;
                }
        }
        Debug.Log("[EndScreen] ending=" + kind + " logs=" + StoryState.LogsFound);
        Show();
    }

    public void Show()
    {
        Debug.Log("[EndScreen] Show() called at realtime=" + Time.realtimeSinceStartup);
        if (canvasGroup == null) return;
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;
    }

    void OnRestart()
    {
        Debug.Log("[EndScreen] OnRestart clicked at realtime=" + Time.realtimeSinceStartup);
        // LabState.IntroShown is a plain static bool, not scene state - it
        // survives a scene reload on its own (statics only reset on a full
        // domain reload/app relaunch). Without this, restarting after
        // reaching the ending would silently skip ECHO's one-time room
        // intro line on the second playthrough.
        LabState.IntroShown = false;
        StoryState.Reset();
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }
}
