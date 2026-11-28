using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Input;
using UnityEngine;

/// <summary>
/// Records each TrailerDirector shot as a JPEG sequence (1920x1080, constant
/// TrailerDirector.Fps) under Trailer/frames/&lt;shot&gt;/, and leaves Play mode when the
/// director finishes. Editor only; never part of a game build.
/// </summary>
[InitializeOnLoad]
public static class TrailerRecorderHook
{
    private static RecorderController controller;

    static TrailerRecorderHook()
    {
        TrailerDirector.ShotStarted -= StartShot;
        TrailerDirector.ShotStarted += StartShot;
        TrailerDirector.ShotEnded -= StopShot;
        TrailerDirector.ShotEnded += StopShot;
        TrailerDirector.Finished -= Finish;
        TrailerDirector.Finished += Finish;
    }

    private static void StartShot(string shot)
    {
        StopShot();

        string folder = Path.Combine(TrailerDirector.OutputRoot, "frames", shot);
        if (Directory.Exists(folder))
            Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);

        var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        var image = ScriptableObject.CreateInstance<ImageRecorderSettings>();
        image.name = "Trailer_" + shot;
        image.Enabled = true;
        image.OutputFormat = ImageRecorderSettings.ImageRecorderOutputFormat.JPEG;
        image.JpegQuality = 95;
        image.CaptureAlpha = false;
        image.imageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
        image.OutputFile = Path.GetFullPath(Path.Combine(folder, "f_")) + DefaultWildcard.Frame;

        settings.AddRecorderSettings(image);
        settings.SetRecordModeToManual();
        settings.FrameRatePlayback = FrameRatePlayback.Constant;
        settings.FrameRate = TrailerDirector.Fps;
        settings.CapFrameRate = true;

        controller = new RecorderController(settings);
        controller.PrepareRecording();
        bool ok = controller.StartRecording();
        Debug.Log($"[Trailer] Recording '{shot}' -> {folder} ({(ok ? "started" : "FAILED")})");
    }

    private static void StopShot()
    {
        if (controller == null)
            return;

        if (controller.IsRecording())
            controller.StopRecording();

        controller = null;
    }

    private static void Finish()
    {
        StopShot();
        Debug.Log("[Trailer] Done. Leaving Play mode.");
        EditorApplication.delayCall += () => EditorApplication.isPlaying = false;
    }
}
