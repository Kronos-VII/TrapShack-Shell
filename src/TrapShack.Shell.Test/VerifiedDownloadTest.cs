using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using TrapShack.Shell.Plugin;
using TrapShack.Shell.Plugin.SharedCommands;

namespace TrapShack.Shell.Test;

[TestFixture]
public class VerifiedDownloadTest
{
    private const string Url = "https://example.com/runtime.zip";

    private string _folder;
    private string _downloadedTo;
    private byte[] _zip;

    [SetUp]
    public void SetUp()
    {
        _folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
        using (var writer = new StreamWriter(archive.CreateEntry("bin/program.txt").Open()))
            writer.Write("content");
        _zip = stream.ToArray();
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    [Test]
    public async Task ExtractsTheExpectedFile()
    {
        await VerifiedDownload.DownloadAndExtractAsync(Api(), Url, Convert.ToHexString(SHA256.HashData(_zip)).ToLower(), _folder);

        ClassicAssert.AreEqual("content", File.ReadAllText(Path.Combine(_folder, "bin", "program.txt")));
        ClassicAssert.IsFalse(File.Exists(_downloadedTo));
    }

    [Test]
    public void RejectsAnotherFile()
    {
        Assert.ThrowsAsync<InvalidDataException>(() =>
            VerifiedDownload.DownloadAndExtractAsync(Api(), Url, new string('0', 64), _folder));

        ClassicAssert.IsFalse(Directory.Exists(_folder));
        ClassicAssert.IsFalse(File.Exists(_downloadedTo));
    }

    private IPublicAPI Api()
    {
        var api = new Mock<IPublicAPI>();
        api.Setup(x => x.HttpDownloadAsync(Url, It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
            .Returns((string _, string path, Action<double> _, CancellationToken _) =>
            {
                _downloadedTo = path;
                return File.WriteAllBytesAsync(path, _zip);
            });
        return api.Object;
    }
}
