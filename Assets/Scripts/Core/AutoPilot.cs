#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Editor-only "player" for recording the walkthrough video. Drives the desktop
// rig through the whole game the way a calm first-time player would: types a
// call sign, switches to smooth turning, walks (never teleports) to whichever
// object is the current objective, turns smoothly to face it, uses it through
// the same desktop path the game already supports, gives every line of
// dialogue time to be read, picks up a few crew logs on the way, and touches
// the artifact for the Day 181 ending. Walking uses a NavMesh baked at run
// time and rebaked after every step, because doors open as the game goes.
public class AutoPilot : MonoBehaviour
{
    public static bool Finished { get; private set; }
    public static string Status = "";

    const float WalkSpeed = 1.35f;     // m/s, a relaxed walk
    const float EyeHeight = 1.62f;
    const float TurnSmooth = 0.45f;    // seconds to settle a turn
    const int LogsToRead = 4;

    Transform rig;
    float yaw, pitch, yawVel, pitchVel;
    Vector3 lookTarget; bool hasLookTarget;
    float desiredYaw, desiredPitch;
    NavMeshDataInstance navInstance;
    NavMeshData navData;
    readonly HashSet<CrewLog> readLogs = new HashSet<CrewLog>();
    bool drive = true;
    readonly List<(Transform t, float dist, float drop)> panels = new List<(Transform, float, float)>();
    readonly Dictionary<Transform, Vector3> panelVel = new Dictionary<Transform, Vector3>();

    public static AutoPilot Begin()
    {
        Finished = false;
        return new GameObject("AutoPilot").AddComponent<AutoPilot>();
    }

    IEnumerator Start()
    {
        var walker = FindAnyObjectByType<FreeLookWalker>();
        rig = walker.transform;
        walker.enabled = false;
        var cross = GameObject.Find("CrosshairCanvas");
        if (cross != null) cross.SetActive(false);
        Cursor.visible = false;
        yaw = desiredYaw = rig.eulerAngles.y;
        pitch = desiredPitch = 0f;
        StartCoroutine(Reader());
        // These follow the head in VR with a wide field of view; a flat 16:9
        // camera crops them. Keep them centred in front of the camera instead.
        foreach (var (name, drop) in new[] { ("DialogueCanvas", 0.0f), ("InfoPanelCanvas", 0.0f), ("EndScreenCanvas", 0.0f), ("AmbientCaptionCanvas", 0.0f), ("ObjectiveHUDCanvas", 0.0f) })
        {
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go.name != name || !go.scene.IsValid()) continue;
                var f = go.GetComponent<WorldSpaceUIFollow>();
                float d = f != null ? f.distance : 1.3f;
                if (f != null) f.enabled = false;
                panels.Add((go.transform, d, drop));
            }
        }

        yield return new WaitForSeconds(2.5f);
        yield return StartScreen();

        Status = "intro";
        drive = false; hasLookTarget = false;
        var gm = GameManager.Instance;
        while (!gm.StoryStarted) yield return null;
        yield return new WaitForSeconds(0.5f);
        yaw = desiredYaw = rig.eulerAngles.y;
        pitch = desiredPitch = 0f;
        drive = true;
        foreach (var name in new[] { "ObjectiveHUDCanvas", "AmbientCaptionCanvas" })
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
                if (go.name == name && go.scene.IsValid() && !panels.Any(p => p.t == go.transform))
                {
                    var f = go.GetComponent<WorldSpaceUIFollow>();
                    float d = f != null ? f.distance : 1.3f;
                    if (f != null) f.enabled = false;
                    panels.Add((go.transform, d, 0f));
                }

        var seq = InteractionSequencer.Instance;
        while (seq.CurrentStepId != null)
        {
            string step = seq.CurrentStepId;
            Status = "step " + step;
            yield return WaitDialogue();

            // Read a nearby crew log before the objective, while it is close by.
            if (readLogs.Count < LogsToRead)
            {
                var target0 = FindTarget(step);
                if (target0 != null)
                {
                    var log = FindObjectsByType<CrewLog>(FindObjectsSortMode.None)
                        .Where(l => !readLogs.Contains(l) && l.IsCurrentlyInteractable())
                        .Where(l => Vector3.Distance(l.transform.position, ((Component)target0).transform.position) < 9f
                                 || Vector3.Distance(l.transform.position, rig.position) < 7f)
                        .OrderBy(l => Vector3.Distance(l.transform.position, rig.position))
                        .FirstOrDefault();
                    if (log != null)
                    {
                        readLogs.Add(log);
                        Status = "log " + log.name;
                        yield return Use(log, log.transform);
                        yield return WaitDialogue();
                    }
                }
            }

            var target = FindTarget(step);
            if (target == null) { Debug.LogWarning("[AutoPilot] no target for " + step); yield return new WaitForSeconds(1f); continue; }
            yield return Use(target, ((Component)target).transform);

            float t0 = Time.time;
            while (seq.CurrentStepId == step && Time.time - t0 < 90f) yield return null;
            if (seq.CurrentStepId == step) Debug.LogWarning("[AutoPilot] step stuck: " + step);
            if (step == ArtifactInteractable.StepId) break;
        }

        // The artifact sequence ends on the end screen.
        Status = "ending";
        hasLookTarget = false;
        drive = false;
        var end = FindAnyObjectByType<EndScreenController>(FindObjectsInactive.Include);
        var cg = end != null ? end.canvasGroup : null;
        float te = Time.time;
        while (cg != null && cg.alpha < 0.99f && Time.time - te < 120f) yield return null;
        yield return new WaitForSeconds(7f);
        // Point at PLAY AGAIN so its hover state shows, then hold on the screen.
        if (end != null && end.restartButton != null)
        {
            ExecuteEvents.Execute(end.restartButton.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerEnterHandler);
            yield return new WaitForSeconds(4f);
        }
        Status = "done";
        Finished = true;
    }

    // ------------------------------------------------------------ start screen

    IEnumerator StartScreen()
    {
        Status = "start screen";
        var ssc = FindAnyObjectByType<StartScreenController>();
        var canvas = ssc.GetComponentInParent<Canvas>(true).transform;
        LookAt(canvas.position + Vector3.down * 0.05f);
        yield return new WaitForSeconds(3.5f);

        var turn = FindObjectsByType<ComfortToggleButton>(FindObjectsSortMode.None).FirstOrDefault(t => t.option == ComfortToggleButton.Option.TurnMode);
        if (turn != null && !ComfortSettings.SmoothTurn) yield return Press(turn.GetComponent<Button>(), 0.9f);
        yield return new WaitForSeconds(0.6f);

        foreach (char c in "NICO")
        {
            var key = ssc.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "Key_" + c);
            if (key != null) yield return Press(key, 0.35f);
            yield return new WaitForSeconds(0.25f);
        }
        yield return new WaitForSeconds(0.8f);
        yield return Press(ssc.beginButton, 1.1f);
    }

    static IEnumerator Press(Button b, float hover)
    {
        var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
        ExecuteEvents.Execute(b.gameObject, data, ExecuteEvents.pointerEnterHandler);
        yield return new WaitForSeconds(hover);
        ExecuteEvents.Execute(b.gameObject, data, ExecuteEvents.pointerDownHandler);
        yield return new WaitForSeconds(0.12f);
        ExecuteEvents.Execute(b.gameObject, data, ExecuteEvents.pointerUpHandler);
        b.onClick.Invoke();
        yield return new WaitForSeconds(0.1f);
        ExecuteEvents.Execute(b.gameObject, data, ExecuteEvents.pointerExitHandler);
    }

    // ------------------------------------------------------------ dialogue

    // Advances each dialogue line after a human reading time for its length.
    IEnumerator Reader()
    {
        while (true)
        {
            var d = DialogueUI.Instance;
            AdvanceInput.EditorAutoAdvance = false;
            if (d != null && d.continuePrompt != null && d.continuePrompt.activeInHierarchy)
            {
                string text = d.bodyText != null ? d.bodyText.text : "";
                float read = Mathf.Clamp(1.4f + text.Length * 0.042f, 2.2f, 9f);
                yield return new WaitForSeconds(read - 1.0f);
                AdvanceInput.EditorAutoAdvance = true;
                yield return null;
                AdvanceInput.EditorAutoAdvance = false;
                yield return new WaitForSeconds(0.3f);
            }
            yield return null;
        }
    }

    IEnumerator WaitDialogue()
    {
        yield return null;
        while (DialogueUI.Instance != null && DialogueUI.Instance.IsBusy) yield return null;
    }

    // ------------------------------------------------------------ objectives

    static IDesktopInteractable FindTarget(string step)
    {
        var all = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).OfType<IDesktopInteractable>()
            .Where(i => !(i is CrewLog) && i.IsCurrentlyInteractable()).ToList();
        var art = all.OfType<ArtifactInteractable>().FirstOrDefault();
        if (step == ArtifactInteractable.StepId && art != null) return art;
        return all.FirstOrDefault(i => i is not ArtifactInteractable);
    }

    IEnumerator Use(IDesktopInteractable target, Transform t)
    {
        var focus = FocusPoint(t);
        yield return WalkTo(focus);
        LookAt(focus);
        yield return new WaitForSeconds(0.9f);
        target.OnHoverEnter();
        yield return new WaitForSeconds(1.1f);
        target.OnActivate();
        yield return new WaitForSeconds(0.4f);
        target.OnHoverExit();
        yield return new WaitForSeconds(0.6f);
    }

    static Vector3 FocusPoint(Transform t)
    {
        var r = t.GetComponentsInChildren<Renderer>().Where(x => x.enabled && !(x is ParticleSystemRenderer)).ToArray();
        if (r.Length == 0) return t.position;
        var b = r[0].bounds;
        foreach (var x in r) b.Encapsulate(x.bounds);
        return b.size.magnitude > 6f ? t.position : b.center;
    }

    // ------------------------------------------------------------ walking

    IEnumerator WalkTo(Vector3 focus)
    {
        Bake();
        Vector3 from = Floor(rig.position);
        Vector3 flatDir = rig.position - focus; flatDir.y = 0f;
        if (flatDir.sqrMagnitude < 0.01f) flatDir = -rig.forward;
        flatDir.Normalize();

        // Stand about 1.3 m from the object, on the side we are coming from.
        Vector3 stand = focus;
        bool found = false;
        foreach (float dist in new[] { 1.5f, 1.3f, 1.8f, 1.1f, 0.9f, 2.2f })
        {
            for (int a = 0; a <= 180 && !found; a += 30)
            {
                foreach (int sgn in new[] { 1, -1 })
                {
                    var dir = Quaternion.Euler(0, a * sgn, 0) * flatDir;
                    var p = focus + dir * dist; p.y = from.y;
                    if (NavMesh.SamplePosition(p, out var hit, 0.9f, NavMesh.AllAreas))
                    {
                        var path = new NavMeshPath();
                        if (NavMesh.CalculatePath(from, hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
                        { stand = hit.position; found = true; break; }
                    }
                    if (a == 0 || a == 180) break;
                }
            }
            if (found) break;
        }
        if (!found)
        {
            float best = float.MaxValue;
            for (float dx = -2.6f; dx <= 2.6f; dx += 0.2f)
                for (float dz = -2.6f; dz <= 2.6f; dz += 0.2f)
                {
                    var p = new Vector3(focus.x + dx, from.y, focus.z + dz);
                    if (!NavMesh.SamplePosition(p, out var hit, 0.25f, NavMesh.AllAreas)) continue;
                    float d = new Vector2(hit.position.x - focus.x, hit.position.z - focus.z).magnitude;
                    if (d < 0.75f) continue;
                    float score = Mathf.Abs(d - 1.2f);
                    if (score >= best) continue;
                    var path = new NavMeshPath();
                    if (NavMesh.CalculatePath(from, hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
                    { best = score; stand = hit.position; found = true; }
                }
        }
        if (!found)
        {
            Debug.LogWarning("[AutoPilot] no reachable stand point near " + focus + "; turning only");
            yield break;
        }

        var nav = new NavMeshPath();
        NavMesh.CalculatePath(from, stand, NavMesh.AllAreas, nav);
        var pts = nav.corners.ToList();
        if (pts.Count < 2) yield break;

        hasLookTarget = false;
        float total = 0f;
        for (int i = 1; i < pts.Count; i++) total += Vector3.Distance(pts[i - 1], pts[i]);
        float s = 0f;
        float speed = 0f;
        while (s < total)
        {
            // Ease in and out of the walk.
            float remaining = total - s;
            float targetSpeed = Mathf.Min(WalkSpeed, 0.6f + remaining * 0.9f);
            speed = Mathf.MoveTowards(speed, targetSpeed, 1.6f * Time.deltaTime);
            s += speed * Time.deltaTime;
            Vector3 p = PointAt(pts, s);
            Vector3 ahead = PointAt(pts, s + 1.6f);
            rig.position = p + Vector3.up * EyeHeight;
            Vector3 d = ahead - p; d.y = 0f;
            if (d.sqrMagnitude > 0.0004f) desiredYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            // Glance toward the objective in the last couple of metres.
            if (remaining < 2.2f)
            {
                var toF = focus - rig.position;
                float fy = Mathf.Atan2(toF.x, toF.z) * Mathf.Rad2Deg;
                desiredYaw = Mathf.LerpAngle(desiredYaw, fy, 1f - remaining / 2.2f);
            }
            desiredPitch = 4f;
            yield return null;
        }
    }

    static Vector3 PointAt(List<Vector3> pts, float s)
    {
        for (int i = 1; i < pts.Count; i++)
        {
            float seg = Vector3.Distance(pts[i - 1], pts[i]);
            if (s <= seg) return Vector3.Lerp(pts[i - 1], pts[i], seg > 0 ? s / seg : 1f);
            s -= seg;
        }
        return pts[pts.Count - 1];
    }

    Vector3 Floor(Vector3 eye)
    {
        var p = eye + Vector3.down * EyeHeight;
        if (NavMesh.SamplePosition(p, out var hit, 2f, NavMesh.AllAreas)) return hit.position;
        return p;
    }

    void Bake()
    {
        var settings = NavMesh.GetSettingsByID(0);
        settings.agentRadius = 0.2f;
        settings.agentHeight = 1.7f;
        settings.agentClimb = 0.3f;
        settings.agentSlope = 30f;
        var bounds = new Bounds(rig.position, new Vector3(120f, 30f, 120f));
        var sources = new List<NavMeshBuildSource>();
        NavMeshBuilder.CollectSources(bounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
        // Ignore the player and anything held or loose (the power cell).
        sources.RemoveAll(src => src.component != null && (src.component.transform.IsChildOf(rig) || src.component.GetComponentInParent<CarryCell>() != null));
        if (navData == null)
        {
            navData = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            navInstance = NavMesh.AddNavMeshData(navData);
        }
        else NavMeshBuilder.UpdateNavMeshData(navData, settings, sources, bounds);
    }

    void OnDestroy()
    {
        if (navInstance.valid) navInstance.Remove();
        AdvanceInput.EditorAutoAdvance = false;
    }

    void UpdatePanels()
    {
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 fwd = cam.transform.forward; fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.001f) return;
        fwd.Normalize();
        for (int i = 0; i < panels.Count; i++)
        {
            var (t, dist, drop) = panels[i];
            if (t == null) continue;
            // ObjectiveHUD canvases are created later by the bootstrap; pick them up lazily.
            Vector3 target = cam.transform.position + fwd * dist + Vector3.down * drop;
            bool first = !panelVel.ContainsKey(t);
            t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(fwd, Vector3.up), first ? 1f : 1f - Mathf.Exp(-6f * Time.deltaTime));
            // Move by the canvas's visual centre, not its pivot (which may be a corner).
            Vector3 centre = t.position;
            if (t is RectTransform rt) centre = rt.TransformPoint(rt.rect.center);
            Vector3 offset = t.position - centre;
            panelVel.TryGetValue(t, out var v);
            Vector3 c2 = first ? target : Vector3.SmoothDamp(centre, target, ref v, 0.35f);
            panelVel[t] = v;
            t.position = c2 + offset;
        }
    }

    // ------------------------------------------------------------ looking

    void LookAt(Vector3 p) { lookTarget = p; hasLookTarget = true; }

    void LateUpdate()
    {
        UpdatePanels();
        if (rig == null || !drive) return; // the intro and the ending float own the camera
        if (hasLookTarget)
        {
            var d = lookTarget - rig.position;
            desiredYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            desiredPitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        }
        yaw = Mathf.SmoothDampAngle(yaw, desiredYaw, ref yawVel, TurnSmooth, 120f);
        pitch = Mathf.SmoothDampAngle(pitch, Mathf.Clamp(desiredPitch, -45f, 45f), ref pitchVel, TurnSmooth, 80f);
        rig.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }
}
#endif
