using System.Windows.Interop;
using System.Windows.Media;

namespace TrapShack.Shell.Helper;

public static class GraphicsCard
{
    /// <summary>
    /// The windows are small enough for the processor to draw. That saves the memory that
    /// the graphics driver uses for each program, and leaves the graphics card to games.
    /// </summary>
    public static void Use(bool enabled) =>
        RenderOptions.ProcessRenderMode = enabled ? RenderMode.Default : RenderMode.SoftwareOnly;
}
