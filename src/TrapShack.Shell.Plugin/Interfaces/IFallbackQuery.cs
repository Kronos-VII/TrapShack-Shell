using System.Collections.Generic;

namespace TrapShack.Shell.Plugin
{
    /// <summary>
    /// Offers results when no plugin found anything for the text the user typed
    /// </summary>
    public interface IFallbackQuery : IFeatures
    {
        /// <summary>
        /// Called after all plugins have finished without results. Must return quickly.
        /// </summary>
        /// <param name="query">A query without action keyword</param>
        List<Result> FallbackQuery(Query query);
    }
}
