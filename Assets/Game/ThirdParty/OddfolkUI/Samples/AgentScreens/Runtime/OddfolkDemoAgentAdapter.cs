using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OddfolkUI.Samples
{
    /// <summary>Explicit local sandbox. No real game save, IAP, network or payment is involved.</summary>
    public sealed class OddfolkDemoAgentAdapter : IOddfolkAgentSampleAdapter
    {
        public SampleSnapshot Snapshot { get; private set; }
        public bool FailNext { get; set; }
        public int DelayMilliseconds { get; set; } = 900;
        public OddfolkDemoAgentAdapter(bool empty = false)
        {
            Snapshot = new SampleSnapshot(empty ? Array.Empty<SampleQuest>() : new[] {
                new SampleQuest("garden", false, "sample.quest.garden.title", "sample.quest.garden.body", "sample.quest.garden.objective"),
                new SampleQuest("lantern", false, "sample.quest.lantern.title", "sample.quest.lantern.body", "sample.quest.lantern.objective"),
                new SampleQuest("parcel", true, "sample.quest.parcel.title", "sample.quest.parcel.body", "sample.quest.parcel.objective")
            }, empty ? Array.Empty<SampleItem>() : new[] {
                new SampleItem("tonic", "sample.item.tonic.title", "sample.item.tonic.body", 12, 6),
                new SampleItem("seed", "sample.item.seed.title", "sample.item.seed.body", 7, 12),
                new SampleItem("relic", "sample.item.relic.title", "sample.item.relic.body", 90, 1)
            }, 36);
        }
        public async Task<SampleResult> ExecuteAsync(SampleRequest request, CancellationToken cancellationToken)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            var fail = FailNext; FailNext = false;
            await Task.Delay(Math.Max(1, DelayMilliseconds), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (fail) return new SampleResult(request.Id, false, Snapshot, "sample.demo.failure");
            if (request.Operation == SampleOperation.Track)
            {
                var quest = Snapshot.Quest(request.TargetId);
                if (quest == null || quest.Completed) return new SampleResult(request.Id, false, Snapshot, "sample.failed");
                Snapshot = new SampleSnapshot(Snapshot.Quests, Snapshot.Items, Snapshot.Coins, quest.Id);
                return new SampleResult(request.Id, true, Snapshot, "sample.journal.success");
            }
            if (request.Operation == SampleOperation.Purchase)
            {
                var item = Snapshot.Item(request.TargetId);
                var total = item == null ? 0 : (long)item.UnitPrice * request.Quantity;
                if (item == null || item.Stock < request.Quantity || total > Snapshot.Coins)
                    return new SampleResult(request.Id, false, Snapshot, "sample.shop.unaffordable");
                var next = new List<SampleItem>();
                foreach (var entry in Snapshot.Items) next.Add(entry.Id == item.Id
                    ? new SampleItem(entry.Id, entry.TitleKey, entry.DescriptionKey, entry.UnitPrice, entry.Stock - request.Quantity) : entry);
                // Sandbox mutation belongs here, not in a view/presenter. A real game adapter owns inventory/save persistence.
                Snapshot = new SampleSnapshot(Snapshot.Quests, next, Snapshot.Coins - (int)total, Snapshot.TrackedQuestId);
                return new SampleResult(request.Id, true, Snapshot, "sample.shop.success");
            }
            if (request.Operation == SampleOperation.Abandon)
            {
                var quest = Snapshot.Quest(request.TargetId);
                if (quest == null || quest.Completed) return new SampleResult(request.Id, false, Snapshot, "sample.failed");
                var next = new List<SampleQuest>(); foreach (var entry in Snapshot.Quests) if (entry.Id != quest.Id) next.Add(entry);
                Snapshot = new SampleSnapshot(next, Snapshot.Items, Snapshot.Coins, Snapshot.TrackedQuestId == quest.Id ? null : Snapshot.TrackedQuestId);
                return new SampleResult(request.Id, true, Snapshot, "sample.abandon.success");
            }
            return new SampleResult(request.Id, false, Snapshot, "sample.failed");
        }
    }
}
