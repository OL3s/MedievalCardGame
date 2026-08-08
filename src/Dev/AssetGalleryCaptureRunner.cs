using Godot;
using MedievalCardGame.Content;
using MedievalCardGame.Diagnostics;

namespace MedievalCardGame.Dev;

public partial class AssetGalleryCaptureRunner : Node
{
    private static readonly Vector2I CaptureSize = new(1280, 1200);

    public PackedScene GalleryScene { get; set; } = null!;
    public ContentCatalog Catalog { get; set; } = null!;
    public string OutputDirectory { get; set; } = string.Empty;

    public override async void _Ready()
    {
        if (string.Equals(DisplayServer.GetName(), "headless", StringComparison.OrdinalIgnoreCase))
        {
            Fail(
                "Gallery capture requires a graphical renderer. Run without --headless, "
                + "or use a virtual display such as xvfb-run.");
            return;
        }

        string absoluteOutput;
        string temporaryOutput;
        try
        {
            absoluteOutput = ResolveOutputDirectory(OutputDirectory);
            Directory.CreateDirectory(absoluteOutput);
            temporaryOutput = Path.Combine(
                absoluteOutput,
                $".asset-gallery-capture-{Guid.NewGuid():N}");
            Directory.CreateDirectory(temporaryOutput);
        }
        catch (Exception exception)
        {
            Fail($"Could not prepare output directory: {exception.Message}");
            return;
        }

        SubViewport viewport = new()
        {
            Size = CaptureSize,
            Disable3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
        };
        AddChild(viewport);

        AssetGallery gallery = GalleryScene.Instantiate<AssetGallery>();
        gallery.Catalog = Catalog;
        viewport.AddChild(gallery);

        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        gallery.PrepareExport();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        int maximumScroll = gallery.MaximumExportScroll;
        int pageHeight = gallery.ExportPageHeight;
        List<int> pageOffsets = BuildPageOffsets(maximumScroll, pageHeight);

        for (int index = 0; index < pageOffsets.Count; index++)
        {
            gallery.SetExportScroll(pageOffsets[index]);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);

            Image image = viewport.GetTexture().GetImage();
            if (image.IsEmpty())
            {
                FailAndClean("Renderer returned an empty gallery image", temporaryOutput);
                return;
            }

            string fileName = $"asset-gallery-{index + 1:000}.png";
            string temporaryPath = Path.Combine(temporaryOutput, fileName);
            string finalPath = Path.Combine(absoluteOutput, fileName);
            Error saveError = image.SavePng(temporaryPath);
            if (saveError != Error.Ok)
            {
                FailAndClean($"Could not save {finalPath}: {saveError}", temporaryOutput);
                return;
            }

            GameLog.Info(
                "ASSET_GALLERY",
                $"Captured page={index + 1}/{pageOffsets.Count} scroll={pageOffsets[index]} path={finalPath}");
        }

        string manifestName = "asset-gallery-manifest.txt";
        string temporaryManifestPath = Path.Combine(temporaryOutput, manifestName);
        try
        {
            List<string> manifestLines = new()
            {
                $"size={CaptureSize.X}x{CaptureSize.Y}",
                $"pages={pageOffsets.Count}",
                $"maximum_scroll={maximumScroll}",
                $"page_height={pageHeight}",
            };
            for (int index = 0; index < pageOffsets.Count; index++)
            {
                manifestLines.Add($"page_{index + 1:000}_scroll={pageOffsets[index]}");
            }

            manifestLines.AddRange(gallery.GetExportManifestLines());
            File.WriteAllText(
                temporaryManifestPath,
                string.Join(System.Environment.NewLine, manifestLines)
                + System.Environment.NewLine);

            string finalManifestPath = Path.Combine(absoluteOutput, manifestName);
            if (File.Exists(finalManifestPath))
            {
                File.Delete(finalManifestPath);
            }

            foreach (string stalePage in Directory.EnumerateFiles(
                         absoluteOutput,
                         "asset-gallery-*.png"))
            {
                File.Delete(stalePage);
            }

            foreach (string page in Directory.EnumerateFiles(
                         temporaryOutput,
                         "asset-gallery-*.png"))
            {
                File.Move(page, Path.Combine(absoluteOutput, Path.GetFileName(page)));
            }

            File.Move(temporaryManifestPath, finalManifestPath);
        }
        catch (Exception exception)
        {
            FailAndClean($"Could not finalize gallery capture: {exception.Message}", temporaryOutput);
            return;
        }

        try
        {
            Directory.Delete(temporaryOutput);
        }
        catch (Exception cleanupException)
        {
            GameLog.Warning(
                "ASSET_GALLERY",
                $"Capture succeeded, but its empty staging directory could not be removed: {cleanupException.Message}");
        }

        GameLog.Info(
            "ASSET_GALLERY_SUMMARY",
            $"pages={pageOffsets.Count} output={absoluteOutput}");
        GetTree().Quit();
    }

    private static List<int> BuildPageOffsets(int maximumScroll, int pageHeight)
    {
        if (maximumScroll <= 0)
        {
            return new List<int> { 0 };
        }

        int intervalCount = Mathf.CeilToInt(maximumScroll / (float)pageHeight);
        List<int> offsets = new(intervalCount + 1);
        for (int index = 0; index <= intervalCount; index++)
        {
            offsets.Add(Mathf.RoundToInt(maximumScroll * index / (float)intervalCount));
        }

        return offsets;
    }

    private static string ResolveOutputDirectory(string outputDirectory)
    {
        if (outputDirectory.StartsWith("res://", StringComparison.Ordinal)
            || outputDirectory.StartsWith("user://", StringComparison.Ordinal))
        {
            return ProjectSettings.GlobalizePath(outputDirectory);
        }

        return Path.GetFullPath(outputDirectory);
    }

    private void Fail(string message)
    {
        GameLog.Error("ASSET_GALLERY", message);
        GetTree().Quit(2);
    }

    private void FailAndClean(string message, string temporaryOutput)
    {
        try
        {
            if (Directory.Exists(temporaryOutput))
            {
                Directory.Delete(temporaryOutput, recursive: true);
            }
        }
        catch (Exception cleanupException)
        {
            message += $" Cleanup also failed: {cleanupException.Message}";
        }

        Fail(message);
    }
}
