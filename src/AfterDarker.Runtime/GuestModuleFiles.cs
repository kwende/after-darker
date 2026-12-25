using AfterDarker.Core.Ne;
using AfterDarker.Core.Win16;

namespace AfterDarker.Runtime;

/// <summary>Associate each mapped instance with its resources and virtual DOS pathname.</summary>
/// <remarks>Byte-backed sessions never expose a host filename. The guest can query
/// a DLL's path from its own startup before LoadLibrary can return that DLL.</remarks>
internal static class GuestModuleFiles
{
    public static Win16ModuleResources ForLibrary(LinkedLibrary library) =>
        new(library.Instance, new NeResourceCatalog(library.Source.File, library.Plan.Image))
        {
            GuestPath = library.Source.Sha256 switch
            {
                GuestLibrary.AfterDarkResourcesSha256 => @"C:\WINDOWS\AD_RSRC.DLL",
                GuestLibrary.Win87EmSha256 => @"C:\WINDOWS\SYSTEM\WIN87EM.DLL",
                _ => AfterDarkPath(library.Source.Name, "DLL")
            }
        };

    public static Win16ModuleResources ForRoot(ushort instance, byte[] file, NeImage image) =>
        new(instance, new NeResourceCatalog(file, image))
        {
            GuestPath = image.Header.IsLibrary
                ? AfterDarkPath(image.Names.FirstOrDefault(n => n.Resident && n.Ordinal == 0)?.Text, "AD")
                : @"C:\AFTERDRK\ADW30.EXE"
        };

    // Only use a simple resident name as a filename stem. No path components.
    private static string? AfterDarkPath(string? name, string extension) =>
        !string.IsNullOrEmpty(name) && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-')
            ? $@"C:\AFTERDRK\{name.ToUpperInvariant()}.{extension}" : null;
}
