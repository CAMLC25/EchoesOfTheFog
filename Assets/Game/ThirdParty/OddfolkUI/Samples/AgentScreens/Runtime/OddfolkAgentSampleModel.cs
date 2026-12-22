using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;

namespace OddfolkUI.Samples
{
    /// <summary>Immutable display data. Text keys belong to the shared, replaceable localization catalog.</summary>
    public sealed class SampleQuest
    {
        public string Id { get; }
        public bool Completed { get; }
        public string TitleKey { get; }
        public string DescriptionKey { get; }
        public string ObjectiveKey { get; }
        public SampleQuest(string id, bool completed, string titleKey, string descriptionKey, string objectiveKey)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A stable quest ID is required.", nameof(id));
            Id = id; Completed = completed; TitleKey = titleKey; DescriptionKey = descriptionKey; ObjectiveKey = objectiveKey;
        }
    }

    public sealed class SampleItem
    {
        public string Id { get; }
        public string TitleKey { get; }
        public string DescriptionKey { get; }
        public int UnitPrice { get; }
        public int Stock { get; }
        public SampleItem(string id, string titleKey, string descriptionKey, int unitPrice, int stock)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A stable item ID is required.", nameof(id));
            if (unitPrice < 0 || stock < 0) throw new ArgumentOutOfRangeException(nameof(unitPrice));
            Id = id; TitleKey = titleKey; DescriptionKey = descriptionKey; UnitPrice = unitPrice; Stock = stock;
        }
    }

    /// <summary>Authoritative snapshot returned by an adapter. No mutable list escapes its constructor.</summary>
    public sealed class SampleSnapshot
    {
        public IReadOnlyList<SampleQuest> Quests { get; }
        public IReadOnlyList<SampleItem> Items { get; }
        public string TrackedQuestId { get; }
        public int Coins { get; }
        public SampleSnapshot(IEnumerable<SampleQuest> quests, IEnumerable<SampleItem> items, int coins, string trackedQuestId = null)
        {
            if (quests == null || items == null) throw new ArgumentNullException(quests == null ? nameof(quests) : nameof(items));
            if (coins < 0) throw new ArgumentOutOfRangeException(nameof(coins));
            var q = new List<SampleQuest>(); var p = new List<SampleItem>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var quest in quests) { if (quest == null || !ids.Add(quest.Id)) throw new ArgumentException("Quest IDs must be unique."); q.Add(quest); }
            ids.Clear();
            foreach (var item in items) { if (item == null || !ids.Add(item.Id)) throw new ArgumentException("Item IDs must be unique."); p.Add(item); }
            if (trackedQuestId != null && !q.Exists(x => x.Id == trackedQuestId && !x.Completed)) throw new ArgumentException("Tracked quest must be active.", nameof(trackedQuestId));
            Quests = new ReadOnlyCollection<SampleQuest>(q); Items = new ReadOnlyCollection<SampleItem>(p);
            Coins = coins; TrackedQuestId = trackedQuestId;
        }
        public SampleQuest Quest(string id) { foreach (var q in Quests) if (q.Id == id) return q; return null; }
        public SampleItem Item(string id) { foreach (var p in Items) if (p.Id == id) return p; return null; }
    }

    public enum SampleOperation { Track, Purchase, Abandon }
    public sealed class SampleRequest
    {
        public long Id { get; }
        public SampleOperation Operation { get; }
        public string TargetId { get; }
        public int Quantity { get; }
        public SampleRequest(long id, SampleOperation operation, string targetId, int quantity = 1)
        {
            if (id <= 0 || !Enum.IsDefined(typeof(SampleOperation), operation) || string.IsNullOrWhiteSpace(targetId) || quantity < 1) throw new ArgumentException("Invalid request.");
            Id = id; Operation = operation; TargetId = targetId; Quantity = quantity;
        }
    }
    public sealed class SampleResult
    {
        public long RequestId { get; }
        public bool Succeeded { get; }
        public SampleSnapshot Snapshot { get; }
        public string MessageKey { get; }
        public SampleResult(long requestId, bool succeeded, SampleSnapshot snapshot, string messageKey)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            if (requestId <= 0) throw new ArgumentOutOfRangeException(nameof(requestId));
            RequestId = requestId; Succeeded = succeeded; Snapshot = snapshot; MessageKey = messageKey;
        }
    }

    /// <summary>Game integration boundary. Invoke on Unity's main thread; return authoritative data, never optimistic UI success.</summary>
    public interface IOddfolkAgentSampleAdapter
    {
        SampleSnapshot Snapshot { get; }
        Task<SampleResult> ExecuteAsync(SampleRequest request, CancellationToken cancellationToken);
    }

    /// <summary>Presentation state only. The adapter is the sole owner of gameplay and persistence.</summary>
    public sealed class OddfolkAgentSamplePresenter : IDisposable
    {
        private readonly IOddfolkAgentSampleAdapter _adapter;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        private long _nextRequest;
        private bool _disposed;
        private string _activeSelection, _completedSelection;
        private readonly Dictionary<SampleOperation, string> _feedback = new Dictionary<SampleOperation, string>();
        private readonly HashSet<SampleOperation> _failed = new HashSet<SampleOperation>();
        public string FeedbackFor(SampleOperation operation) => Pending != null ? "sample.pending" : _feedback.TryGetValue(operation, out var value) ? value : null;
        public bool FailedFor(SampleOperation operation) => Pending == null && _failed.Contains(operation);
        private void ClearFeedback(SampleOperation operation) { _feedback.Remove(operation); _failed.Remove(operation); }
        public event Action Changed;
        public event Action<SampleOperation, bool, string> OperationFinished;
        public SampleSnapshot Snapshot { get; private set; }
        public SampleRequest Pending { get; private set; }
        public string FeedbackKey { get; private set; }
        public bool LastFailed { get; private set; }
        public bool CompletedTab { get; private set; }
        public string SelectedQuestId => CompletedTab ? _completedSelection : _activeSelection;
        public SampleQuest SelectedQuest => Snapshot.Quest(SelectedQuestId);
        public OddfolkAgentSamplePresenter(IOddfolkAgentSampleAdapter adapter)
        {
            _adapter = adapter ?? throw new ArgumentNullException(nameof(adapter));
            Snapshot = adapter.Snapshot ?? throw new ArgumentException("Adapter must provide an initial snapshot.", nameof(adapter));
            EnsureSelections();
        }
        /// <summary>Pull an external game update while idle. Pending results remain the authority for their own request.</summary>
        public void RefreshFromAdapter()
        {
            if (_disposed) return;
            if (Pending != null) throw new InvalidOperationException("Wait for the in-flight result before refreshing.");
            Snapshot = _adapter.Snapshot ?? throw new InvalidOperationException("Adapter snapshot is missing.");
            EnsureSelections(); Changed?.Invoke();
        }
        public void SelectTab(bool completed) { if (_disposed || Pending != null) return; CompletedTab = completed; Changed?.Invoke(); }
        public void SelectQuest(string id)
        {
            if (_disposed || Pending != null) return;
            var quest = Snapshot.Quest(id); if (quest == null || quest.Completed != CompletedTab) return;
            if (CompletedTab) _completedSelection = id; else _activeSelection = id;
            FeedbackKey = null; LastFailed = false; ClearFeedback(SampleOperation.Track); Changed?.Invoke();
        }
        public string SelectedItemId { get; private set; }
        public SampleItem SelectedItem => Snapshot.Item(SelectedItemId);
        public int Quantity { get; private set; } = 1;
        public long Total => SelectedItem == null ? 0 : (long)SelectedItem.UnitPrice * Quantity;
        public int MaximumQuantity => SelectedItem == null ? 1 : Math.Max(1, Math.Min(99, SelectedItem.Stock));
        public bool CanPurchase => !_disposed && Pending == null && SelectedItem != null && SelectedItem.Stock >= Quantity && Total <= Snapshot.Coins;
        public void SelectItem(string id)
        {
            if (_disposed || Pending != null || Snapshot.Item(id) == null) return;
            SelectedItemId = id; Quantity = 1; FeedbackKey = null; LastFailed = false; ClearFeedback(SampleOperation.Purchase); Changed?.Invoke();
        }
        public void SetQuantity(int quantity)
        {
            if (_disposed || Pending != null) return;
            Quantity = Math.Max(1, Math.Min(MaximumQuantity, quantity)); FeedbackKey = null; LastFailed = false; ClearFeedback(SampleOperation.Purchase); Changed?.Invoke();
        }
        public Task PurchaseAsync() => CanPurchase ? ExecuteAsync(SampleOperation.Purchase, SelectedItemId, Quantity) : Task.CompletedTask;
        public string ActiveQuestId => _activeSelection;
        public SampleQuest ActiveQuest => Snapshot.Quest(_activeSelection);
        public void SelectActiveQuest(string id)
        {
            var quest = Snapshot.Quest(id);
            if (_disposed || Pending != null || quest == null || quest.Completed) return;
            _activeSelection = id; FeedbackKey = null; LastFailed = false; ClearFeedback(SampleOperation.Abandon); Changed?.Invoke();
        }
        public bool CanAbandon => !_disposed && Pending == null && ActiveQuest != null && !ActiveQuest.Completed;
        public Task AbandonAsync(string confirmedQuestId) => CanAbandon && confirmedQuestId == ActiveQuestId
            ? ExecuteAsync(SampleOperation.Abandon, confirmedQuestId) : Task.CompletedTask;
        public bool CanTrack => !_disposed && Pending == null && SelectedQuest != null && !SelectedQuest.Completed && SelectedQuest.Id != Snapshot.TrackedQuestId;
        public Task TrackAsync() => CanTrack ? ExecuteAsync(SampleOperation.Track, SelectedQuestId) : Task.CompletedTask;
        private void EnsureSelections()
        {
            if (Snapshot.Item(SelectedItemId) == null) SelectedItemId = Snapshot.Items.Count > 0 ? Snapshot.Items[0].Id : null;
            Quantity = Math.Max(1, Math.Min(MaximumQuantity, Quantity));
            if (Snapshot.Quest(_activeSelection) == null || Snapshot.Quest(_activeSelection).Completed) _activeSelection = FirstQuest(false);
            if (Snapshot.Quest(_completedSelection) == null || !Snapshot.Quest(_completedSelection).Completed) _completedSelection = FirstQuest(true);
        }
        private string FirstQuest(bool completed) { foreach (var q in Snapshot.Quests) if (q.Completed == completed) return q.Id; return null; }
        private async Task ExecuteAsync(SampleOperation operation, string target, int quantity = 1)
        {
            if (_disposed || Pending != null) return;
            var request = new SampleRequest(++_nextRequest, operation, target, quantity);
            Pending = request; LastFailed = false; FeedbackKey = "sample.pending"; Changed?.Invoke();
            bool accepted = false;
            try
            {
                var result = await _adapter.ExecuteAsync(request, _lifetime.Token);
                if (_disposed || Pending != request) return;
                if (result == null || result.RequestId != request.Id) throw new InvalidOperationException("Adapter returned a stale or missing result.");
                // The view never infers success from a click. Even success data comes from this exact result.
                Snapshot = result.Snapshot;
                accepted = result.Succeeded;
                FeedbackKey = string.IsNullOrWhiteSpace(result.MessageKey) ? (accepted ? "sample.confirmed" : "sample.failed") : result.MessageKey;
                LastFailed = !accepted;
            }
            catch (OperationCanceledException) { if (!_disposed) { LastFailed = true; FeedbackKey = "sample.cancelled"; } }
            catch (Exception) { if (!_disposed) { LastFailed = true; FeedbackKey = "sample.failed"; } }
            finally
            {
                if (!_disposed && Pending == request)
                {
                    Pending = null; _feedback[operation] = FeedbackKey; if (LastFailed) _failed.Add(operation); else _failed.Remove(operation);
                    EnsureSelections(); Changed?.Invoke();
                    OperationFinished?.Invoke(operation, accepted, FeedbackKey);
                }
            }
        }
        public void Dispose() { if (_disposed) return; _disposed = true; _lifetime.Cancel(); _lifetime.Dispose(); Changed = null; OperationFinished = null; }
    }
}
