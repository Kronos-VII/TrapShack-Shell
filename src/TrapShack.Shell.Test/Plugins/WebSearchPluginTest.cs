using System.IO;
using System.Threading.Tasks;
using TrapShack.Shell.Plugin;
using TrapShack.Shell.Plugin.WebSearch;
using Moq;
using NUnit.Framework;

namespace TrapShack.Shell.Test.Plugins
{
    [TestFixture]
    public class WebSearchPluginTest
    {
        [TestCase(true)]
        [TestCase(false)]
        public async Task InitRegistersOnlyKeywordsOfEnabledSourcesAsync(bool enableGlobalSearch)
        {
            var directory = Path.Combine(TestContext.CurrentContext.WorkDirectory, nameof(WebSearchPluginTest));
            Directory.CreateDirectory(Path.Combine(directory, "Images"));
            var metadata = new PluginMetadata
            {
                ID = "web-search",
                ExecuteFileName = "WebSearch.dll",
                IcoPath = "web_search.png",
                PluginDirectory = directory,
                PluginSettingsDirectoryPath = directory,
                ActionKeywords = ["*", "disabled", "shared", "stale"],
            };
            var settings = new Settings
            {
                SearchSources =
                [
                    new() { ActionKeyword = "*", Enabled = enableGlobalSearch },
                    new() { ActionKeyword = "disabled", Enabled = false },
                    new() { ActionKeyword = "shared", Enabled = false },
                    new() { ActionKeyword = "shared", Enabled = true },
                    new() { ActionKeyword = "custom", Enabled = true },
                ],
            };
            var api = new Mock<IPublicAPI>();
            api.Setup(x => x.LoadSettingJsonStorage<Settings>()).Returns(settings);
            api.Setup(x => x.AddActionKeyword(metadata.ID, It.IsAny<string>()))
                .Callback<string, string>((_, keyword) => metadata.ActionKeywords.Add(keyword));
            api.Setup(x => x.RemoveActionKeyword(metadata.ID, It.IsAny<string>()))
                .Callback<string, string>((_, keyword) => metadata.ActionKeywords.Remove(keyword));

            await new Main().InitAsync(new PluginInitContext(metadata, api.Object));

            string[] expected = enableGlobalSearch ? ["*", "shared", "custom"] : ["shared", "custom"];
            Assert.That(metadata.ActionKeywords, Is.EquivalentTo(expected));
        }

        [Test]
        public void FallbackSource_IsOneThatWorks()
        {
            var settings = new Settings();
            Assert.That(settings.GetFallbackSource().Title, Is.EqualTo("Google"));

            settings.FallbackSource = "YouTube";
            Assert.That(settings.GetFallbackSource().Title, Is.EqualTo("YouTube"));

            settings.FallbackSource = "Deleted";
            settings.SearchSources[0].Enabled = false;
            Assert.That(settings.GetFallbackSource().Title, Is.EqualTo("Google Scholar"));

            settings.EnableFallback = false;
            Assert.That(settings.GetFallbackSource(), Is.Null);
        }

        [Test]
        public void NewSearchSource_IsEnabled()
        {
            Assert.That(new SearchSource().Enabled, Is.True);
        }
    }
}
