using System;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace SnesInFF14;

/// <summary>Baixa o core snes9x_libretro.dll oficial do buildbot do libretro (a pedido do usuário, nunca automaticamente).</summary>
public static class CoreDownloader
{
    private const string Url = "https://buildbot.libretro.com/nightly/windows/x86_64/latest/snes9x_libretro.dll.zip";
    public const string FileName = "snes9x_libretro.dll";

    public static async Task<string> DownloadAsync(string targetDir, CancellationToken ct = default)
    {
        Directory.CreateDirectory(targetDir);

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        var bytes = await http.GetByteArrayAsync(Url, ct).ConfigureAwait(false);

        using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
        var entry = zip.GetEntry(FileName) ?? throw new InvalidDataException("O zip baixado não contém " + FileName);

        var target = Path.Combine(targetDir, FileName);
        entry.ExtractToFile(target, overwrite: true);
        return target;
    }
}
