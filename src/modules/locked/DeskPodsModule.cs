// Real locked module. The core loads this DLL only when the file is present and enabled.
public static class DeskPodsModule
{
    public const string Id = "locked";
    public const string FileName = "DeskPods.Locked.dll";
    public const string Impl = "LockedVault";
}
