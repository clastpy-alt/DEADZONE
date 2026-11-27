using System;
using System.Collections.Generic;
using Deadzone.SaveSystem;

namespace Deadzone.Troops
{
    [Serializable]
    public sealed class TroopStackData
    {
        public string troopId;
        public long count;
    }

    /// <summary>One running training batch. 'paid' remembers the real price so cancel refunds correctly.</summary>
    [Serializable]
    public sealed class TrainingJobData
    {
        public string jobId;
        public string troopId;
        public int quantity;
        public long startUtc;
        public long endUtc;
        public List<ResourceAmount> paid = new List<ResourceAmount>();
    }
}
