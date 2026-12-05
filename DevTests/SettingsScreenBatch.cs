using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RimWorld;
using RimWorldDevTests;
using UnityEngine;
using Verse;

namespace MakersMark.DevTests;

// The mod settings window at its default values, photographed for the Workshop page. Writes settings-window.png and
// settings-window.rect.txt (the window's pixel rectangle: x y width height) to the run's evidence folder; crop with
//   python scripts/workshop_images.py settings <png> <rect>
// Evidence only, so it stays outside run-all.
public sealed class SettingsScreenBatch : Batch
{
    private const string Shot = "makersmark.settings.window-photographed";

    public override string Id => "makersmark-settings-screen"; // not translated
    public override int MapSize => 75;
    public override TimeSpan WallLimit => TimeSpan.FromMinutes(5);
    public override int SegmentCount => 1;

    public override IReadOnlyList<PlannedCase> Plan => new[]
    {
        new PlannedCase(Shot, Levels.Evidence, "the settings window opens at its default values and is saved as a screenshot with its pixel rectangle"),
    };

    public override IEnumerable<Wait> Segment(int index, BatchContext ctx)
    {
        Find.CameraDriver.JumpToCurrentMapLoc(ctx.Map.Center);
        var mod = LoadedModManager.ModHandles.OfType<MakersMarkSettingsMod>().First();
        var dialog = new Dialog_ModSettings(mod);
        Find.WindowStack.Add(dialog);
        yield return Wait.Frames(90);

        string dir = RunDir();
        string png = Path.Combine(dir, "settings-window.png"); // not translated
        float scale = Prefs.UIScale;
        Rect r = dialog.windowRect;
        File.WriteAllText(Path.Combine(dir, "settings-window.rect.txt"), // not translated
            $"{Mathf.RoundToInt(r.x * scale)} {Mathf.RoundToInt(r.y * scale)} {Mathf.RoundToInt(r.width * scale)} {Mathf.RoundToInt(r.height * scale)}");
        ScreenCapture.CaptureScreenshot(png);
        int i = 0;
        for (; i < 300 && !(File.Exists(png) && new FileInfo(png).Length > 0); i++) yield return Wait.Frames(2); // nothing renders while the display is off
        bool written = File.Exists(png) && new FileInfo(png).Length > 0;

        var c = ctx.Begin(Shot);
        c.Evidence("screenshot " + png); // not translated
        c.Step(Find.WindowStack.IsOpen(dialog), "the settings window is open");
        c.Step(written, "the screenshot was written");
        c.Conclude();
        dialog.Close();
    }

    private static string RunDir()
    {
        string pointer = Path.Combine(TestRunner.EvidenceRoot, "active.txt");
        string dir = File.Exists(pointer) ? File.ReadAllText(pointer).Trim() : null;
        return !string.IsNullOrEmpty(dir) && Directory.Exists(dir) ? dir : TestRunner.EvidenceRoot;
    }
}
