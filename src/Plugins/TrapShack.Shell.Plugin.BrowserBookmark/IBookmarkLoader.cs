using TrapShack.Shell.Plugin.BrowserBookmark.Models;
using System.Collections.Generic;

namespace TrapShack.Shell.Plugin.BrowserBookmark;

public interface IBookmarkLoader
{
    public List<Bookmark> GetBookmarks();
}
