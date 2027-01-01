using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Threading.Tasks;

namespace TrapShack.Shell.Plugin.SharedCommands
{
    /// <summary>
    /// Downloads programs and only keeps them when they are exactly the expected file.
    /// </summary>
    public static class VerifiedDownload
    {
        /// <summary>
        /// Downloads a file to a new temporary folder.
        /// </summary>
        /// <param name="api">Used for the download, so that the proxy settings apply</param>
        /// <param name="url">An https address</param>
        /// <param name="sha256">The published SHA-256 checksum of the file</param>
        /// <param name="use">Gets the path of the file, which is deleted afterwards</param>
        /// <exception cref="InvalidDataException">The checksum doesn't match</exception>
        public static async Task DownloadAsync(IPublicAPI api, string url, string sha256, Func<string, Task> use)
        {
            var folder = Directory.CreateTempSubdirectory("TrapShackShell-").FullName;
            try
            {
                var path = Path.Combine(folder, Path.GetFileName(new Uri(url).LocalPath));
                await api.HttpDownloadAsync(url, path).ConfigureAwait(false);
                await VerifyAsync(path, sha256).ConfigureAwait(false);
                await use(path).ConfigureAwait(false);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        /// <summary>
        /// Downloads a zip file and extracts it to a folder.
        /// </summary>
        public static Task DownloadAndExtractAsync(IPublicAPI api, string url, string sha256, string folder) =>
            DownloadAsync(api, url, sha256, path => Task.Run(() => ZipFile.ExtractToDirectory(path, folder)));

        internal static async Task VerifyAsync(string path, string sha256)
        {
            await using var stream = File.OpenRead(path);
            var actual = Convert.ToHexString(await SHA256.HashDataAsync(stream).ConfigureAwait(false));
            if (!actual.Equals(sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"{Path.GetFileName(path)} isn't the expected file, its SHA-256 is {actual}");
        }
    }
}
