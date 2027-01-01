using System.Collections.Generic;
using TrapShack.Shell.Plugin;

namespace TrapShack.Shell.Core.Plugin.JsonRPCV2Models
{
    public record JsonRPCQueryRequest(
        List<JsonRPCResult> Results
    );
}
