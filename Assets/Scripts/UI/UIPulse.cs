using UnityEngine;

// Gentle breathing alpha on a prompt (the dialogue's "PULL TRIGGER" cue), so
// the eye notices it once the line can be dismissed.
public class UIPulse : MonoBehaviour
{
    public float speed = 3.5f;
    public float min = 0.45f;
    CanvasGroup group;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    void OnEnable() { if (group != null) group.alpha = 1f; }

    void Update()
    {
        group.alpha = Mathf.Lerp(min, 1f, 0.5f + 0.5f * Mathf.Cos(Time.unscaledTime * speed));
    }
}
