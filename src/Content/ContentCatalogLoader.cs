using Godot;
using MedievalCardGame.Data;

namespace MedievalCardGame.Content;

public static class ContentCatalogLoader
{
    public const string DefaultManifestPath = "res://content/content_catalog.tres";

    public static bool TryLoad(string path, out ContentCatalog? catalog, out string error)
    {
        catalog = null;
        if (!ResourceLoader.Exists(path, nameof(ContentManifest)))
        {
            error = $"Content manifest does not exist: {path}";
            return false;
        }

        ContentManifest? manifest = ResourceLoader.Load<ContentManifest>(path);
        if (manifest is null)
        {
            error = $"Content manifest could not be loaded: {path}";
            return false;
        }

        try
        {
            catalog = new ContentCatalog(manifest.Decks, manifest.Events, manifest.InitialDeckIds);
            error = string.Empty;
            return true;
        }
        catch (InvalidOperationException exception)
        {
            error = $"Content manifest is invalid: {exception.Message}";
            return false;
        }
    }
}
