namespace ImageStudio.App;

/// <summary>
/// Build edition (-p:Edition=Lookbook|Image). Both editions share the data folder (conversations, settings)
/// but have their own install folder, update channel, single-instance lock and proxy port.
/// </summary>
static class AppEdition
{
#if LOOKBOOK
    public const bool HasLookbook = true;
    public const string TitleSuffix = "Lookbook";
    /// <summary>Velopack channel; the image-only app keeps the default "win" channel of earlier releases.</summary>
    public const string Channel = "lookbook";
    /// <summary>Added to the configured port so both apps can run at once (3001 → 3002).</summary>
    public const int PortOffset = 1;
#else
    public const bool HasLookbook = false;
    public const string TitleSuffix = "Image";
    public const string Channel = "win";
    public const int PortOffset = 0;
#endif
}
