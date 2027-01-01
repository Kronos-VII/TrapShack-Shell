using TrapShack.Shell.Plugin;
using System.Collections.Generic;
using System.Threading;

namespace TrapShack.Shell.ViewModel
{
    public record struct ResultsForUpdate(
        IReadOnlyList<Result> Results,
        PluginMetadata Metadata,
        Query Query,
        CancellationToken Token,
        bool ReSelectFirstResult = true,
        bool ShouldClearExistingResults = false,
        bool IsFallback = false)
    {
        public string ID { get; init; } = Metadata.ID;
    }
}
