using System.Collections;
using UnityEngine;
using UnityEngine.Playables;

// Plays the rocket-approach cinematic on its own camera, then swaps to the
// player's Main Camera (FreeLookWalker) inside the Docking Bay behind a fade.
public class IntroSequence : MonoBehaviour
{
    public PlayableDirector cinematicDirector;
    public GameObject cinematicRigRoot;
    public Camera cinematicCamera;
    public Camera playerCamera;
    public Light cinematicLight;
    public Light secondaryLight;
    public MonoBehaviour playerController;
    public Transform playerRoot;
    public Transform dockingBaySpawnPoint;
    // The interior is always-active with no layer/culling split from the
    // cinematic camera, so it bleeds into the cinematic's early frames
    // (it sits right where the rig launches from). Hide it for the flight.
    // PlatformRigSelector also hides it at boot, before Begin is ever
    // pressed - the player shouldn't be able to see (or stand in) the
    // destination station before they've arrived.
    public GameObject interiorRoot;
    // Disabled by PlatformRigSelector at boot alongside interiorRoot (no
    // floor to stand on while the station is hidden) and restored here at
    // the same moment interiorRoot comes back.
    public GameObject xrLocomotion;
    public float fadeOutTime = 1f;
    public float fadeInTime = 1.5f;

    // Scripted flight instead of a Timeline-driven one: Timeline's Animation
    // Track was applying the clip as an offset from the rig's position at
    // playback start rather than as absolute values, sending it hundreds of
    // units past the station. A plain lerp on the rig's transform (the camera
    // is a rigidly-parented child, so it follows for free) has no such
    // offset-mode ambiguity.
    //
    // Three phases so the flight doesn't have to cross the real distance to a
    // station parked far away (keeping it far away is what keeps it from
    // ever overlapping the interior): depart locally, jump-cut (a quick
    // fade) to a point near the station, then a short final approach.
    public Vector3 departStartPosition = new Vector3(0f, 2f, -160f);
    public Vector3 departEndPosition = new Vector3(0f, 2f, -30f);
    public float departDuration = 2f;

    public Vector3 postJumpPosition = new Vector3(0f, 0f, 2900f);
    public Vector3 flightEndPosition = new Vector3(0f, 0f, 2960f);
    public float approachDuration = 2.5f;
    public float jumpFlashDuration = 0.2f;
    public HyperspaceEffect hyperspaceEffect;
    public AudioSource jumpAudio;

    bool playing;
    GameObject stationExterior;
    GameObject stationHero;

    void Awake()
    {
        // Keep the player camera live so something renders before Play() runs
        // (e.g. while the Start Screen is up) - only swap cameras inside PlayRoutine.
    }

    public void Play()
    {
        if (playing) return;
        playing = true;
        StartCoroutine(PlayRoutine());
    }

    IEnumerator PlayRoutine()
    {
        GameManager.Instance?.MarkIntroStarted();

        if (playerController != null) playerController.enabled = false;
        if (playerCamera != null)
        {
            playerCamera.enabled = false;
            // Hand the MainCamera tag to whichever camera is actually
            // rendering. World-space UI (WorldSpaceUIFollow: dialogue, fade)
            // positions itself off Camera.main every frame - leaving no
            // camera tagged MainCamera during the whole cinematic made
            // Camera.main return null, so that UI froze in stale space
            // relative to a camera that was no longer being rendered from,
            // instead of tracking the cinematic camera's flight.
            playerCamera.tag = "Untagged";
            var playerListener = playerCamera.GetComponent<AudioListener>();
            if (playerListener != null) playerListener.enabled = false;
        }

        if (cinematicRigRoot != null) cinematicRigRoot.SetActive(true);
        // Snap to the flight's actual starting position before the camera
        // ever renders a frame - it used to only get set once LerpPosition
        // began, so the first dialogue line rendered from wherever the rig
        // was last left in the editor, then visibly popped to the real
        // start position the instant that line was dismissed.
        if (cinematicRigRoot != null) cinematicRigRoot.transform.localPosition = departStartPosition;
        if (cinematicCamera != null)
        {
            cinematicCamera.enabled = true;
            cinematicCamera.tag = "MainCamera";
        }
        if (cinematicLight != null) cinematicLight.enabled = true;
        if (secondaryLight != null) secondaryLight.enabled = true;
        if (interiorRoot != null) interiorRoot.SetActive(false);

        // The station exterior sits on the flight line far ahead, and the
        // cinematic camera's far clip (4000) reaches it from the departure
        // point, so the ship was visible before the jump. Hide it until the
        // jump-cut puts us next to it.
        if (stationExterior == null) stationExterior = GameObject.Find("StationExterior");
        if (stationExterior != null) stationExterior.SetActive(false);
        // The destination ship ("StationHero", parked at z 3450) is what was
        // visible straight ahead during departure. Hide it until the jump.
        if (stationHero == null) stationHero = GameObject.Find("StationHero");
        if (stationHero != null) stationHero.SetActive(false);

        // Recenter yaw: now that CinematicCamera has real head-tracking
        // (see the TrackedPoseDriver fix), the flight's "forward" needs to
        // be wherever the player happens to be physically facing right now
        // - not a fixed world direction. Without this, a player who was
        // looking off to one side while pressing Begin (e.g. still facing
        // the Start Screen terminal) would start the whole flight already
        // turned away from the ship, with no indication "forward" had
        // shifted ("I got spun around... couldn't see the ship"). Wait a
        // frame first so the TrackedPoseDriver has applied a fresh pose
        // reading before sampling it. Yaw only - pitch/roll stay real, only
        // left-right facing gets reset, same as a normal VR recenter.
        yield return null;
        if (cinematicRigRoot != null && cinematicCamera != null)
        {
            float currentYaw = cinematicCamera.transform.localEulerAngles.y;
            cinematicRigRoot.transform.localRotation = Quaternion.Euler(0f, -currentYaw, 0f);
        }

        if (cinematicRigRoot != null)
        {
            var rigTransform = cinematicRigRoot.transform;

            // Captions are player-paced (click to continue) so the opening
            // reads like a deliberate cinematic beat instead of racing a
            // timer - the flight itself only starts once dismissed.
            if (DialogueUI.Instance != null)
                yield return DialogueUI.Instance.ShowAndWaitForInput("ECHO", "Departing, {PlayerName}. Our target is a research station that went silent six months ago. Five crew, nobody came looking. The last thing it logged was Day 181 of its mission. We strip it for parts. Jumping in three.");

            // Phase 1: depart the local area.
            yield return LerpPosition(rigTransform, departStartPosition, departEndPosition, departDuration);

            // Phase 2: jump-cut to near the (far away) station - a visible
            // hyperspace streak burst + whoosh, then a quick flash to hide the teleport.
            if (jumpAudio != null && jumpAudio.clip != null) jumpAudio.Play();
            if (hyperspaceEffect != null) yield return hyperspaceEffect.Play();
            if (FadeController.Instance != null)
                yield return FadeController.Instance.FadeToBlack(jumpFlashDuration);
            rigTransform.localPosition = postJumpPosition;
            if (stationExterior != null) stationExterior.SetActive(true);
            if (stationHero != null) stationHero.SetActive(true);
            if (FadeController.Instance != null)
                yield return FadeController.Instance.FadeFromBlack(jumpFlashDuration);

            // The jump whoosh clip runs longer than the visual jump-cut - cut
            // it off here instead of letting it play out over the dialogue
            // and final approach.
            if (jumpAudio != null && jumpAudio.isPlaying) StartCoroutine(FadeOutAudio(jumpAudio, 0.6f));

            if (DialogueUI.Instance != null)
                yield return DialogueUI.Instance.ShowAndWaitForInput("ECHO", "Jump complete. There she is. Bringing us in to dock.");

            // Phase 3: final approach to the station.
            yield return LerpPosition(rigTransform, postJumpPosition, flightEndPosition, approachDuration);
        }
        else
        {
            yield return new WaitForSeconds(3f);
        }

        if (FadeController.Instance != null)
            yield return FadeController.Instance.FadeToBlack(fadeOutTime);

        if (cinematicCamera != null)
        {
            cinematicCamera.enabled = false;
            cinematicCamera.tag = "Untagged";
        }
        if (cinematicLight != null) cinematicLight.enabled = false;
        if (secondaryLight != null) secondaryLight.enabled = false;
        if (cinematicRigRoot != null) cinematicRigRoot.SetActive(false);
        if (interiorRoot != null) interiorRoot.SetActive(true);
        if (stationExterior != null) stationExterior.SetActive(true);

        // Move the player BEFORE turning locomotion (and its gravity) back on.
        // The XR rig carries a CharacterController: moving its transform while
        // it is enabled leaves the physics body at the old spot (out in space,
        // no floor), so the first gravity step dropped the player out of the
        // sky instead of into the docking bay. Disable it, move, sync physics,
        // then re-enable.
        PlacePlayerAtSpawn();
        // Give the interior colliders a physics step to register first.
        yield return new WaitForFixedUpdate();
        if (xrLocomotion != null) xrLocomotion.SetActive(true);
        fallGuardActive = true;

        if (playerCamera != null)
        {
            playerCamera.enabled = true;
            playerCamera.tag = "MainCamera";
            var playerListener = playerCamera.GetComponent<AudioListener>();
            if (playerListener != null) playerListener.enabled = true;
        }
        if (playerController != null) playerController.enabled = true;

        if (FadeController.Instance != null)
            yield return FadeController.Instance.FadeFromBlack(fadeInTime);

        // Per direct feedback ("no indicator for what I'm supposed to
        // interact with... no guidance at all") - the idle pulse glow
        // alone wasn't enough for a first-time player to even know there
        // was a glow to look for. One explicit, one-time line up front
        // covering both what (the gold glow) and how (point + trigger)
        // beats scattering assumed-obvious visual cues across six
        // different objects with no shared explanation.
        if (DialogueUI.Instance != null)
            yield return DialogueUI.Instance.ShowAndWaitForInput("ECHO", "Anything glowing gold is your next job. Point your controller at it and pull the trigger. Anything glowing blue is a crew log. Optional. I wouldn't bother.");
        if (DialogueUI.Instance != null)
            yield return DialogueUI.Instance.ShowAndWaitForInput("{PlayerName}", "You always say that.");

        GameManager.Instance?.MarkStoryStarted();
    }

    // Safety net: if the player ever drops well below the station floor
    // (boundary reset, recenter, a gap in the colliders), put them back at
    // the docking bay spawn instead of letting them fall forever.
    bool fallGuardActive;
    void LateUpdate()
    {
        if (!fallGuardActive || playerRoot == null || dockingBaySpawnPoint == null) return;
        if (playerRoot.position.y < dockingBaySpawnPoint.position.y - 3f)
            PlacePlayerAtSpawn();
    }

    // Puts the player's HEAD (not the rig origin) at the docking bay spawn.
    // On Quest the XR Origin is the play-space center and the headset sits
    // wherever the player physically stands inside it, so moving only the
    // origin left a player standing off-center outside the hull with no
    // floor under them. Rotate the rig so the head faces the spawn's forward,
    // slide it so the head is over the spawn, and set the origin on the floor.
    void PlacePlayerAtSpawn()
    {
        if (playerRoot == null || dockingBaySpawnPoint == null) return;
        var cc = playerRoot.GetComponentInChildren<CharacterController>(true);
        bool ccWasEnabled = cc != null && cc.enabled;
        if (cc != null) cc.enabled = false;

        Transform head = playerCamera != null ? playerCamera.transform : null;
        bool headInsideRig = head != null && head != playerRoot && head.IsChildOf(playerRoot);
        if (headInsideRig)
        {
            Vector3 headFwd = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            Vector3 spawnFwd = Vector3.ProjectOnPlane(dockingBaySpawnPoint.forward, Vector3.up);
            if (headFwd.sqrMagnitude > 1e-4f && spawnFwd.sqrMagnitude > 1e-4f)
                playerRoot.RotateAround(head.position, Vector3.up, Vector3.SignedAngle(headFwd, spawnFwd, Vector3.up));
            Vector3 offset = dockingBaySpawnPoint.position - head.position;
            offset.y = 0f;
            Vector3 p = playerRoot.position + offset;
            p.y = dockingBaySpawnPoint.position.y - 1.6f + 0.02f; // spawn marks eye height; origin goes on the floor
            playerRoot.position = p;
        }
        else
        {
            playerRoot.position = dockingBaySpawnPoint.position;
            playerRoot.rotation = dockingBaySpawnPoint.rotation;
        }
        Physics.SyncTransforms();
        if (cc != null) cc.enabled = ccWasEnabled;
    }

    IEnumerator FadeOutAudio(AudioSource source, float time)
    {
        float startVolume = source.volume;
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            source.volume = Mathf.Lerp(startVolume, 0f, t / time);
            yield return null;
        }
        source.Stop();
        source.volume = startVolume;
    }

    IEnumerator LerpPosition(Transform t, Vector3 from, Vector3 to, float duration)
    {
        t.localPosition = from;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float u = Mathf.Clamp01(elapsed / duration);
            u = 1f - (1f - u) * (1f - u); // ease-out
            t.localPosition = Vector3.Lerp(from, to, u);
            yield return null;
        }
        t.localPosition = to;
    }
}
