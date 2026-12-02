#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;

// Records the AutoPilot playthrough to an MP4 with Unity Recorder. Recording
// at a locked 60 fps means game time advances exactly one 60th of a second
// per recorded frame however slowly the Editor renders, so the video is smooth
// even when the Editor is not. Menu: Day 181 > Record walkthrough (enters Play
// mode, plays the whole game, stops by itself).
public static class WalkthroughRecorder
{
    public static string OutputDir = "/Users/nmoff/cim423_videos";
    static RecorderController controller;
    // Entering Play mode reloads scripts and wipes statics; SessionState survives.
    const string ArmedKey = "Day181.RecordWalkthrough";

    [InitializeOnLoadMethod]
    static void Hook()
    {
        EditorApplication.playModeStateChanged -= OnPlayMode;
        EditorApplication.playModeStateChanged += OnPlayMode;
    }

    [MenuItem("Day 181/Record walkthrough")]
    public static void Record()
    {
        SessionState.SetBool(ArmedKey, true);
        if (!EditorApplication.isPlaying) EditorApplication.EnterPlaymode();
        else StartNow();
    }

    static void OnPlayMode(PlayModeStateChange s)
    {
        if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(ArmedKey, false)) StartNow();
        if (s == PlayModeStateChange.ExitingPlayMode) Stop();
    }

    public static void StartNow()
    {
        SessionState.SetBool(ArmedKey, false);
        Directory.CreateDirectory(OutputDir);
        var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
        movie.name = "Walkthrough";
        movie.Enabled = true;
        movie.EncoderSettings = new CoreEncoderSettings
        {
            Codec = CoreEncoderSettings.OutputCodec.MP4,
            EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High,
        };
        movie.CaptureAudio = true;
        movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
        movie.OutputFile = Path.Combine(OutputDir, "day181_v2_walkthrough_raw");
        settings.AddRecorderSettings(movie);
        settings.SetRecordModeToManual();
        settings.FrameRate = 60f;
        settings.FrameRatePlayback = FrameRatePlayback.Constant;
        settings.CapFrameRate = true;

        controller = new RecorderController(settings);
        controller.PrepareRecording();
        controller.StartRecording();
        AutoPilot.Begin();
        EditorApplication.update -= Poll;
        EditorApplication.update += Poll;
        Debug.Log("[Walkthrough] recording to " + movie.OutputFile);
    }

    static void Poll()
    {
        if (!EditorApplication.isPlaying) { EditorApplication.update -= Poll; return; }
        if (AutoPilot.Finished)
        {
            EditorApplication.update -= Poll;
            Stop();
            EditorApplication.ExitPlaymode();
        }
    }

    static void Stop()
    {
        if (controller != null && controller.IsRecording())
        {
            controller.StopRecording();
            Debug.Log("[Walkthrough] stopped, status=" + AutoPilot.Status);
        }
        controller = null;
    }
}
#endif
