using System.Collections.Generic;

namespace Deadzone.Core
{
    public static partial class Loc
    {
        /// <summary>PHASE 06.3-06.7 texts: live-event plan, mail, notifications, player guide, analytics screens.</summary>
        private static readonly Dictionary<string, string[]> LiveOpsTable = new Dictionary<string, string[]>
        {
            { "liveops.maintenance.weekly", new[] { "Haftalık planlı bakım", "Weekly planned maintenance" } },
            { "liveops.maintenance.next", new[] { "Sonraki bakım: {0} · {1} dk", "Next maintenance: {0} · {1} min" } },
            { "liveops.maintenance.now", new[] { "Bakım sürüyor, bitiş: {0}", "Maintenance in progress, ends: {0}" } },
            { "liveops.maintenance.hits", new[] { "Bakımla çakışır: bitiş uzatılır", "Overlaps maintenance: end is extended" } },
            { "liveops.timezone", new[] { "Saatler cihazının saat dilimine göre ({0})", "Times use your device time zone ({0})" } }
        };
    }
}
