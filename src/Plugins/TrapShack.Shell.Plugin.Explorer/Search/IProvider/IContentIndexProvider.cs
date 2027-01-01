using System.Collections.Generic;
using System.Threading;

namespace TrapShack.Shell.Plugin.Explorer.Search.IProvider
{
    public interface IContentIndexProvider
    {
        public IAsyncEnumerable<SearchResult> ContentSearchAsync(string plainSearch, string contentSearch, CancellationToken token = default);
    }
}
