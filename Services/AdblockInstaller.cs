using System.IO;
using System.IO.Compression;
using System.Net.Http;

namespace LeagueHelpoWithDotnet.Services;

// Downloads Adblock Plus and changes its files. Changes are only staged while the app
// runs (the web views hold the files), and carried out at the next start.
public static class AdblockInstaller
{
    private const string StoreId = "cfhdojbkjhnklbpkdaibdccddilifddb";
    private static readonly HttpClient Http = new();

    private static string Pending(string folder) => folder + ".new";
    private static string RemoveMarker(string folder) => folder + ".remove";

    public static bool WillBeInstalled(string folder) =>
        !File.Exists(RemoveMarker(folder)) &&
        (HasManifest(folder) || HasManifest(Pending(folder)));

    public static async Task DownloadAsync(string folder, string browserVersion)
    {
        string url = "https://clients2.google.com/service/update2/crx?response=redirect" +
                     $"&prodversion={browserVersion}&acceptformat=crx3&x=id%3D{StoreId}%26uc";
        Stage(await Http.GetByteArrayAsync(url), folder);
    }

    // A .crx file is a zip with a header in front of it.
    public static void Stage(byte[] crx, string folder)
    {
        if (crx.Length < 12 || crx[0] != 'C' || crx[1] != 'r' || crx[2] != '2' || crx[3] != '4'
            || BitConverter.ToUInt32(crx, 4) != 3)
            throw new InvalidDataException("The download is not a browser extension.");

        long start = 12L + BitConverter.ToUInt32(crx, 8);
        if (start >= crx.Length) throw new InvalidDataException("The download is incomplete.");

        string pending = Pending(folder);
        DeleteFolder(pending);
        using (var stream = new MemoryStream(crx, (int)start, crx.Length - (int)start))
        using (var zip = new ZipArchive(stream))
            zip.ExtractToDirectory(pending);

        // Store-only data; unpacked extensions may not contain names starting with "_".
        DeleteFolder(Path.Combine(pending, "_metadata"));

        if (!HasManifest(pending)) throw new InvalidDataException("The download has no manifest.json.");
        File.Delete(RemoveMarker(folder));
    }

    public static void StageRemoval(string folder)
    {
        DeleteFolder(Pending(folder));
        Directory.CreateDirectory(Path.GetDirectoryName(folder)!);
        File.WriteAllText(RemoveMarker(folder), "");
    }

    // Call before the first web view exists.
    public static void ApplyPending(string folder)
    {
        if (File.Exists(RemoveMarker(folder)))
        {
            DeleteFolder(folder);
            File.Delete(RemoveMarker(folder));
        }
        else if (HasManifest(Pending(folder)))
        {
            DeleteFolder(folder);
            Directory.Move(Pending(folder), folder);
        }
    }

    private static bool HasManifest(string folder) => File.Exists(Path.Combine(folder, "manifest.json"));

    private static void DeleteFolder(string folder)
    {
        if (!Directory.Exists(folder)) return;

        // Read-only files would make the delete fail with "access denied".
        foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            File.SetAttributes(file, FileAttributes.Normal);
        Directory.Delete(folder, true);
    }
}
