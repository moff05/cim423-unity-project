using System.Collections;
using TMPro;
using UnityEngine;

public class DialogueUI : MonoBehaviour
{
    public static DialogueUI Instance { get; private set; }

    public CanvasGroup canvasGroup;
    public TMP_Text speakerText;
    public TMP_Text bodyText;
    public GameObject continuePrompt;
    // Built by UIBuilder; found by name so no extra scene wiring is needed.
    UnityEngine.UI.Image speakerIcon, speakerTab;


    void Awake()
    {
        Instance = this;
        if (canvasGroup != null) canvasGroup.alpha = 0f;
        foreach (var img in GetComponentsInChildren<UnityEngine.UI.Image>(true))
        {
            if (img.name == "SpeakerIcon") speakerIcon = img;
            else if (img.name == "SpeakerTab") speakerTab = img;
        }
    }

    // Every line is player-paced: it waits for a trigger click and never
    // auto-dismisses. holdDuration is kept for call-site compatibility but
    // ignored. Lines queue instead of replacing each other, so a line fired
    // by an interaction (door opening, zone entry) can't cut the previous
    // one off before it has been read.
    bool showing;
    int pending;
    // True while a line is on screen or queued behind one.
    public bool IsBusy => showing || pending > 0;

    void OnDisable() { showing = false; pending = 0; }

    public void Show(string speaker, string text, float holdDuration = 4f)
    {
        string raw = speaker;
        if (GameManager.Instance != null) { speaker = GameManager.Instance.Format(speaker); text = GameManager.Instance.Format(text); }
        StartCoroutine(ShowUntilInputRoutine(raw, speaker, text));
    }

    public IEnumerator ShowAndWait(string speaker, string text, float holdDuration = 4f)
    {
        yield return ShowAndWaitForInput(speaker, text);
    }

    public IEnumerator ShowAndWaitForInput(string speaker, string text)
    {
        string raw = speaker;
        if (GameManager.Instance != null) { speaker = GameManager.Instance.Format(speaker); text = GameManager.Instance.Format(text); }
        yield return StartCoroutine(ShowUntilInputRoutine(raw, speaker, text));
    }

    IEnumerator ShowUntilInputRoutine(string rawFor, string speaker, string text)
    {
        pending++;
        while (showing) yield return null;
        pending--;
        showing = true;

        ApplyStyle(rawFor);
        if (speakerText != null) speakerText.text = UISkin.Get() != null ? speaker.ToUpperInvariant() : speaker;
        if (bodyText != null) bodyText.text = text;
        V2Audio.Play2D("CommBlip", 0.55f);
        yield return Fade(1f, 0.2f);

        // Input is ignored for a minimum read time (scaled by length) so the
        // click that triggered this line, or a fast double-click, can't
        // skip it before it can be read.
        // Long enough that a stray double-click cannot skip a line, short
        // enough that waiting for the prompt does not drag (headset feedback).
        yield return new WaitForSeconds(Mathf.Clamp(text.Length * 0.008f, 0.5f, 1.3f));
        if (continuePrompt != null) continuePrompt.SetActive(true);

        while (!AdvanceInput.WasPressedThisFrame())
            yield return null;

        if (continuePrompt != null) continuePrompt.SetActive(false);
        yield return Fade(0f, 0.25f);
        showing = false;
    }

    // Who is talking decides the icon and the colour of the name tag:
    // ECHO (the station AI) in cyan, the player in amber, crew logs with a
    // datapad, and plain narration with no tag at all.
    void ApplyStyle(string rawSpeaker)
    {
        var skin = UISkin.Get();
        if (skin == null || speakerIcon == null) return;
        bool none = string.IsNullOrEmpty(rawSpeaker);
        speakerIcon.enabled = !none;
        if (speakerTab != null) speakerTab.enabled = !none;
        if (none) return;
        bool player = rawSpeaker.Contains("{PlayerName}");
        bool log = rawSpeaker.ToUpperInvariant().Contains("LOG");
        speakerIcon.sprite = player ? skin.iconCrew : log ? skin.iconLog : rawSpeaker == "ECHO" ? skin.iconEcho : skin.iconRadio;
        // The icon sits on the coloured tab, so it stays dark; the tab colour
        // tells you who is talking.
        speakerIcon.color = new Color32(8, 18, 30, 255);
        if (speakerTab != null) speakerTab.sprite = player ? skin.tabAmber : skin.tabCyan;
    }

    IEnumerator Fade(float target, float time)
    {
        if (canvasGroup == null) yield break;
        float start = canvasGroup.alpha;
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(start, target, t / time);
            yield return null;
        }
        canvasGroup.alpha = target;
    }
}
