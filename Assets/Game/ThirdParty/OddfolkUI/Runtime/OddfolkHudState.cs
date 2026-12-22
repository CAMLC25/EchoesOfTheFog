using System;

namespace OddfolkUI
{
    public enum OddfolkTool { Lantern, Key, Seeds }
    public enum OddfolkHudAction { Select, Gather, Refill, Offer, Inspect }
    public enum OddfolkHudEvent { None, InvalidTool, PouchFull, LowLight, Gathered, AlreadyFull, Refilled, AlreadyComplete, InsufficientSeeds, BeaconLit, KeyInspected, UnknownAction }
    public enum OddfolkObjective { Gathering, Ready, Completed }
    public enum OddfolkLightState { Empty, Low, Full, Steady }

    /// <summary>Bounded, immutable sample exploration state. No engine, persistence or world simulation.</summary>
    public sealed class OddfolkHudState
    {
        public const int GatherCost = 10;
        public const int Offering = 6;
        public const int MaxSeeds = 999;
        public int Seeds { get; }
        public int Light { get; }
        public OddfolkTool SelectedTool { get; }
        public bool BeaconLit { get; }
        public int Remaining => BeaconLit ? 0 : Math.Max(0, Offering - Seeds);
        public int Progress => BeaconLit ? Offering : Math.Min(Offering, Seeds);
        public OddfolkObjective Objective => BeaconLit ? OddfolkObjective.Completed : Remaining == 0 ? OddfolkObjective.Ready : OddfolkObjective.Gathering;
        public OddfolkLightState LightState => Light == 0 ? OddfolkLightState.Empty : Light < GatherCost ? OddfolkLightState.Low : Light == 100 ? OddfolkLightState.Full : OddfolkLightState.Steady;
        public bool CanAttemptGather => Seeds < MaxSeeds;
        public bool CanGather => CanAttemptGather && Light >= GatherCost;
        public bool CanRefill => Light < 100;
        public bool CanOffer => !BeaconLit && Remaining == 0;
        public static OddfolkHudState Initial => new OddfolkHudState();

        public OddfolkHudState(int seeds = 3, int light = 75, OddfolkTool selectedTool = OddfolkTool.Lantern, bool beaconLit = false)
        {
            Seeds = Math.Min(MaxSeeds, Math.Max(0, seeds));
            Light = Math.Min(100, Math.Max(0, light));
            SelectedTool = IsTool(selectedTool) ? selectedTool : OddfolkTool.Lantern;
            BeaconLit = beaconLit;
        }
        public static bool IsTool(OddfolkTool tool) => tool == OddfolkTool.Lantern || tool == OddfolkTool.Key || tool == OddfolkTool.Seeds;
        public OddfolkHudResult Reduce(OddfolkHudAction action, OddfolkTool tool = OddfolkTool.Lantern)
        {
            switch (action)
            {
                case OddfolkHudAction.Select:
                    if (!IsTool(tool)) return Result(OddfolkHudEvent.InvalidTool);
                    return new OddfolkHudResult(new OddfolkHudState(Seeds, Light, tool, BeaconLit), tool != SelectedTool, OddfolkHudEvent.None);
                case OddfolkHudAction.Gather:
                    if (!CanAttemptGather) return Result(OddfolkHudEvent.PouchFull);
                    if (!CanGather) return Result(OddfolkHudEvent.LowLight);
                    return Changed(Seeds + 1, Light - GatherCost, BeaconLit, OddfolkHudEvent.Gathered);
                case OddfolkHudAction.Refill:
                    if (!CanRefill) return Result(OddfolkHudEvent.AlreadyFull);
                    return Changed(Seeds, 100, BeaconLit, OddfolkHudEvent.Refilled);
                case OddfolkHudAction.Offer:
                    if (BeaconLit) return Result(OddfolkHudEvent.AlreadyComplete);
                    if (!CanOffer) return Result(OddfolkHudEvent.InsufficientSeeds);
                    return Changed(Seeds - Offering, Light, true, OddfolkHudEvent.BeaconLit);
                case OddfolkHudAction.Inspect: return Result(OddfolkHudEvent.KeyInspected);
                default: return Result(OddfolkHudEvent.UnknownAction);
            }
        }
        private OddfolkHudResult Result(OddfolkHudEvent outcome) => new OddfolkHudResult(this, false, outcome);
        private OddfolkHudResult Changed(int seeds, int light, bool complete, OddfolkHudEvent outcome) =>
            new OddfolkHudResult(new OddfolkHudState(seeds, light, SelectedTool, complete), true, outcome);
    }

    public readonly struct OddfolkHudResult
    {
        public OddfolkHudState State { get; }
        public bool Changed { get; }
        public OddfolkHudEvent Event { get; }
        public OddfolkHudResult(OddfolkHudState state, bool changed, OddfolkHudEvent outcome)
        { State = state; Changed = changed; Event = outcome; }
    }
}
