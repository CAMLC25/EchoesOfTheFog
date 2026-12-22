using System;

namespace OddfolkUI
{
    public enum OddfolkExpeditionWorld { Woods, Garden, Causeway }
    public enum OddfolkExpeditionPhase { Unmet, Active, Restored, Complete }
    public enum OddfolkExpeditionItem { Tool, Key, Resource, Tonic, Reward, Empty }
    public enum OddfolkExpeditionLandmark { Keeper, Resource, Goal }
    public enum OddfolkExpeditionAction { SelectItem, SelectLandmark, Equip, UseTonic, Accept, Visit, Collect, Resolve, Return, Reset }

    /// <summary>Immutable, bounded sample state. Mirrors expedition-model.js schema 1; no game movement or saves.</summary>
    public sealed class OddfolkExpeditionState
    {
        public const int Required = 3;
        public const int CollectCost = 10;
        public OddfolkExpeditionPhase Phase { get; }
        public OddfolkExpeditionLandmark Location { get; }
        public int Charge { get; }
        public int Resources { get; }
        public int Tonics { get; }
        public bool Equipped { get; }
        public OddfolkExpeditionItem SelectedItem { get; }
        public OddfolkExpeditionLandmark SelectedLandmark { get; }
        private readonly int _visited;
        public static OddfolkExpeditionState Initial => new OddfolkExpeditionState();
        public bool Restored => Phase == OddfolkExpeditionPhase.Restored || Phase == OddfolkExpeditionPhase.Complete;
        public bool Ready => Phase == OddfolkExpeditionPhase.Active && Resources == Required;
        public int Progress => Restored ? Required : Resources;
        public bool CanCollect => Location == OddfolkExpeditionLandmark.Resource && Phase == OddfolkExpeditionPhase.Active && Equipped && Charge >= CollectCost && Resources < Required;
        public bool CanResolve => Location == OddfolkExpeditionLandmark.Goal && Ready;
        public bool CanUseTonic => Tonics > 0 && Charge < 100;
        public bool CanAccept => Location == OddfolkExpeditionLandmark.Keeper && Phase == OddfolkExpeditionPhase.Unmet;
        public bool CanReturn => Location == OddfolkExpeditionLandmark.Keeper && Phase == OddfolkExpeditionPhase.Restored;

        public OddfolkExpeditionState(OddfolkExpeditionPhase phase = OddfolkExpeditionPhase.Unmet,
            OddfolkExpeditionLandmark location = OddfolkExpeditionLandmark.Keeper, int charge = 75, int resources = 1,
            int tonics = 1, bool equipped = true, OddfolkExpeditionItem selectedItem = OddfolkExpeditionItem.Tool,
            OddfolkExpeditionLandmark selectedLandmark = OddfolkExpeditionLandmark.Resource, int visitedMask = 1)
        {
            Phase = Valid(phase) ? phase : OddfolkExpeditionPhase.Unmet;
            Location = Valid(location) ? location : OddfolkExpeditionLandmark.Keeper;
            Charge = Clamp(charge, 100);
            Resources = Restored ? 0 : Clamp(resources, Required);
            Tonics = Clamp(tonics, 1);
            Equipped = equipped;
            SelectedItem = Valid(selectedItem) ? selectedItem : OddfolkExpeditionItem.Tool;
            SelectedLandmark = Valid(selectedLandmark) ? selectedLandmark : OddfolkExpeditionLandmark.Resource;
            _visited = (visitedMask & 7) | 1;
        }

        public bool HasVisited(OddfolkExpeditionLandmark id) => Valid(id) && (_visited & (1 << (int)id)) != 0;
        public bool IsLocked(OddfolkExpeditionLandmark id) => !Valid(id) ||
            id != OddfolkExpeditionLandmark.Keeper && (Phase == OddfolkExpeditionPhase.Unmet ||
            id == OddfolkExpeditionLandmark.Goal && Phase == OddfolkExpeditionPhase.Active && Resources < Required);
        public string LockReason(OddfolkExpeditionLandmark id) => !Valid(id) ? "invalid-landmark" : !IsLocked(id) ? null :
            Phase == OddfolkExpeditionPhase.Unmet ? "accept-first" : "need-resources";
        public int Count(OddfolkExpeditionItem id)
        {
            switch (id)
            {
                case OddfolkExpeditionItem.Tool: case OddfolkExpeditionItem.Key: return 1;
                case OddfolkExpeditionItem.Resource: return Resources;
                case OddfolkExpeditionItem.Tonic: return Tonics;
                case OddfolkExpeditionItem.Reward: return Phase == OddfolkExpeditionPhase.Complete ? 1 : 0;
                default: return 0;
            }
        }

        public OddfolkExpeditionResult Reduce(OddfolkExpeditionAction action,
            OddfolkExpeditionItem item = OddfolkExpeditionItem.Tool,
            OddfolkExpeditionLandmark landmark = OddfolkExpeditionLandmark.Keeper)
        {
            switch (action)
            {
                case OddfolkExpeditionAction.SelectItem:
                    return !Valid(item) ? Fail("invalid-item") : Success(Copy(selectedItem: item), "item-selected");
                case OddfolkExpeditionAction.SelectLandmark:
                    return !Valid(landmark) ? Fail("invalid-landmark") : Success(Copy(selectedLandmark: landmark), "landmark-selected");
                case OddfolkExpeditionAction.Equip:
                    return Success(Copy(equipped: !Equipped), Equipped ? "unequipped" : "equipped");
                case OddfolkExpeditionAction.UseTonic:
                    if (Tonics == 0) return Fail("empty-stack");
                    if (Charge == 100) return Fail("already-full");
                    return Success(Copy(charge: Math.Min(100, Charge + 40), tonics: Tonics - 1), "tonic-used");
                case OddfolkExpeditionAction.Accept:
                    if (Location != OddfolkExpeditionLandmark.Keeper) return Fail("return-to-keeper");
                    if (Phase != OddfolkExpeditionPhase.Unmet) return Fail("already-accepted");
                    return Success(Copy(phase: OddfolkExpeditionPhase.Active), "quest-accepted");
                case OddfolkExpeditionAction.Visit:
                    if (!Valid(landmark)) return Fail("invalid-landmark");
                    if (IsLocked(landmark)) return Fail(LockReason(landmark));
                    return Success(Copy(location: landmark, selectedLandmark: landmark, visited: _visited | (1 << (int)landmark)), "visited");
                case OddfolkExpeditionAction.Collect:
                    if (Phase != OddfolkExpeditionPhase.Active) return Fail(Phase == OddfolkExpeditionPhase.Unmet ? "accept-first" : "already-restored");
                    if (Location != OddfolkExpeditionLandmark.Resource) return Fail("visit-resource");
                    if (Resources >= Required) return Fail("enough-resources");
                    if (!Equipped) return Fail("equip-tool");
                    if (Charge < CollectCost) return Fail("insufficient-charge");
                    return Success(Copy(resources: Resources + 1, charge: Charge - CollectCost), Resources + 1 == Required ? "supplies-ready" : "collected");
                case OddfolkExpeditionAction.Resolve:
                    if (Restored) return Fail("already-restored");
                    if (Phase == OddfolkExpeditionPhase.Unmet) return Fail("accept-first");
                    if (Resources < Required) return Fail("need-resources");
                    if (Location != OddfolkExpeditionLandmark.Goal) return Fail("visit-goal");
                    return Success(Copy(resources: 0, phase: OddfolkExpeditionPhase.Restored), "goal-restored");
                case OddfolkExpeditionAction.Return:
                    if (Location != OddfolkExpeditionLandmark.Keeper) return Fail("return-to-keeper");
                    if (Phase == OddfolkExpeditionPhase.Complete) return Fail("already-complete");
                    if (Phase != OddfolkExpeditionPhase.Restored) return Fail("finish-goal");
                    return Success(Copy(phase: OddfolkExpeditionPhase.Complete), "quest-complete");
                case OddfolkExpeditionAction.Reset: return Success(Initial, "reset");
                default: return Fail("unknown-action");
            }
        }

        private OddfolkExpeditionState Copy(OddfolkExpeditionPhase? phase = null, OddfolkExpeditionLandmark? location = null,
            int? charge = null, int? resources = null, int? tonics = null, bool? equipped = null,
            OddfolkExpeditionItem? selectedItem = null, OddfolkExpeditionLandmark? selectedLandmark = null, int? visited = null) =>
            new OddfolkExpeditionState(phase ?? Phase, location ?? Location, charge ?? Charge, resources ?? Resources,
                tonics ?? Tonics, equipped ?? Equipped, selectedItem ?? SelectedItem, selectedLandmark ?? SelectedLandmark, visited ?? _visited);
        private OddfolkExpeditionResult Fail(string reason) => new OddfolkExpeditionResult(this, false, reason, true);
        private OddfolkExpeditionResult Success(OddfolkExpeditionState next, string outcome) =>
            new OddfolkExpeditionResult(next, !Same(next), outcome, false);
        private bool Same(OddfolkExpeditionState other) => Phase == other.Phase && Location == other.Location &&
            Charge == other.Charge && Resources == other.Resources && Tonics == other.Tonics && Equipped == other.Equipped &&
            SelectedItem == other.SelectedItem && SelectedLandmark == other.SelectedLandmark && _visited == other._visited;
        private static int Clamp(int value, int maximum) => Math.Max(0, Math.Min(maximum, value));
        public static bool Valid(OddfolkExpeditionItem id) => (int)id >= 0 && (int)id <= 5;
        public static bool Valid(OddfolkExpeditionLandmark id) => (int)id >= 0 && (int)id <= 2;
        public static bool Valid(OddfolkExpeditionPhase id) => (int)id >= 0 && (int)id <= 3;
        public static bool Valid(OddfolkExpeditionWorld id) => (int)id >= 0 && (int)id <= 2;
    }

    public readonly struct OddfolkExpeditionResult
    {
        public OddfolkExpeditionState State { get; }
        public bool Changed { get; }
        public string Event { get; }
        public bool Error { get; }
        public OddfolkExpeditionResult(OddfolkExpeditionState state, bool changed, string outcome, bool error)
        { State = state; Changed = changed; Event = outcome; Error = error; }
    }

    /// <summary>Three independent in-memory states. Keep this object across view remounts; host owns its lifetime.</summary>
    public sealed class OddfolkExpeditionStore
    {
        private readonly OddfolkExpeditionState[] _states = { OddfolkExpeditionState.Initial, OddfolkExpeditionState.Initial, OddfolkExpeditionState.Initial };
        public OddfolkExpeditionWorld World { get; private set; }
        public OddfolkExpeditionState State => _states[(int)World];
        public string LastEvent { get; private set; }
        public bool LastError { get; private set; }
        public event Action Changed;
        public OddfolkExpeditionState StateFor(OddfolkExpeditionWorld world)
        {
            if (!OddfolkExpeditionState.Valid(world)) throw new ArgumentOutOfRangeException(nameof(world));
            return _states[(int)world];
        }
        public void SelectWorld(OddfolkExpeditionWorld world)
        {
            if (!OddfolkExpeditionState.Valid(world)) throw new ArgumentOutOfRangeException(nameof(world));
            if (World == world) return;
            World = world;
            LastEvent = null;
            LastError = false;
            Changed?.Invoke();
        }
        public OddfolkExpeditionResult Dispatch(OddfolkExpeditionAction action,
            OddfolkExpeditionItem item = OddfolkExpeditionItem.Tool,
            OddfolkExpeditionLandmark landmark = OddfolkExpeditionLandmark.Keeper)
        {
            var result = State.Reduce(action, item, landmark);
            _states[(int)World] = result.State;
            LastEvent = result.Event;
            LastError = result.Error;
            Changed?.Invoke();
            return result;
        }
    }
}
