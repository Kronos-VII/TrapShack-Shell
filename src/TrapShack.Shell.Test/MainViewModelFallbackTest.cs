using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TrapShack.Shell.Plugin;
using TrapShack.Shell.ViewModel;

namespace TrapShack.Shell.Test;

[TestFixture]
public class MainViewModelFallbackTest
{
    private static ResultsForUpdate Update(string id, int results, bool fallback = false) =>
        new([.. Enumerable.Range(0, results).Select(_ => new Result())], new PluginMetadata { ID = id }, null, default, IsFallback: fallback);

    private static Dictionary<string, ResultsForUpdate> Queue(params ResultsForUpdate[] updates) => updates.ToDictionary(u => u.ID);

    [Test]
    public void Fallback_IsRemovedWhenSomethingIsFound()
    {
        var onScreen = new Dictionary<string, PluginMetadata>();
        MainViewModel.UpdateFallbacks(Queue(Update("web", 1, true)), onScreen);
        Assert.That(onScreen.Keys, Is.EqualTo(new[] { "web" }));

        // Nothing found yet: the line stays, so it doesn't flicker while typing
        var queue = Queue(Update("program", 0));
        MainViewModel.UpdateFallbacks(queue, onScreen);
        Assert.That(queue.Keys, Is.EqualTo(new[] { "program" }));

        queue = Queue(Update("program", 2));
        MainViewModel.UpdateFallbacks(queue, onScreen);
        Assert.That(queue["web"].Results, Is.Empty);
        Assert.That(queue["web"].ID, Is.EqualTo("web"));
        Assert.That(queue["program"].Results, Has.Count.EqualTo(2));
        Assert.That(onScreen, Is.Empty);
    }

    [Test]
    public void OwnResultsOfTheFallbackPlugin_AreKept()
    {
        var onScreen = new Dictionary<string, PluginMetadata> { ["web"] = new() { ID = "web" } };
        var queue = Queue(Update("web", 3));
        MainViewModel.UpdateFallbacks(queue, onScreen);
        Assert.That(queue["web"].Results, Has.Count.EqualTo(3));
    }
}
