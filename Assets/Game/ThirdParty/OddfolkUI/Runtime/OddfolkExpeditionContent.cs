using System;
using System.Collections.Generic;

namespace OddfolkUI
{
    public readonly struct OddfolkExpeditionText
    {
        public readonly string English, Russian;
        private readonly string _key;
        public OddfolkExpeditionText(string english, string russian) { English = english; Russian = russian; _key = null; }
        public OddfolkExpeditionText(string key) { _key = key; English = OddfolkLocalization.Get(key, OddfolkLocale.English); Russian = OddfolkLocalization.Get(key, OddfolkLocale.Russian); }
        public string Get(OddfolkLocale locale) => _key != null ? OddfolkLocalization.Get(_key, locale) : OddfolkLocalization.LegacyText(English, Russian, locale);
    }

    /// <summary>Content only. No world pack may change layout or reducer rules.</summary>
    public sealed class OddfolkExpeditionPack
    {
        private readonly Dictionary<string, OddfolkExpeditionText> _text;
        private readonly OddfolkExpeditionText[] _items, _descriptions, _landmarks;
        public OddfolkExpeditionWorld World { get; }
        public OddfolkExpeditionPack(OddfolkExpeditionWorld world, IDictionary<string, OddfolkExpeditionText> text,
            OddfolkExpeditionText[] items, OddfolkExpeditionText[] descriptions, OddfolkExpeditionText[] landmarks)
        {
            if (!OddfolkExpeditionState.Valid(world)) throw new ArgumentOutOfRangeException(nameof(world));
            if (text == null || items == null || descriptions == null || landmarks == null || items.Length != 6 || descriptions.Length != 6 || landmarks.Length != 3)
                throw new ArgumentException("A pack needs text, six items/descriptions and three landmarks.");
            World = world;
            _text = new Dictionary<string, OddfolkExpeditionText>(text);
            _items = (OddfolkExpeditionText[])items.Clone();
            _descriptions = (OddfolkExpeditionText[])descriptions.Clone();
            _landmarks = (OddfolkExpeditionText[])landmarks.Clone();
        }
        public string Text(string key, OddfolkLocale locale) => _text.TryGetValue(key, out var text) ? text.Get(locale) : key;
        public string Item(OddfolkExpeditionItem item, OddfolkLocale locale) => _items[(int)item].Get(locale);
        public string Description(OddfolkExpeditionItem item, OddfolkLocale locale) => _descriptions[(int)item].Get(locale);
        public string Landmark(OddfolkExpeditionLandmark landmark, OddfolkLocale locale) => _landmarks[(int)landmark].Get(locale);
    }

    /// <summary>Six-locale sample copy resolved from the shared editable catalog. Pure content; shared view geometry.</summary>
    public static class OddfolkExpeditionContent
    {
        private static readonly Dictionary<string, OddfolkExpeditionText> Copy = new Dictionary<string, OddfolkExpeditionText>
        {
            { "readError", new OddfolkExpeditionText("expedition.copy.saved.progress.could.not.be.read.this.session.will.not.overwrite.it.reset.can.ex") },
            { "replaceTitle", new OddfolkExpeditionText("expedition.copy.replace.the.unreadable.save") },
            { "replaceCopy", new OddfolkExpeditionText("expedition.copy.this.replaces.saved.sample.progress.for.all.three.worlds.with.this.session.cance") },
            { "replaceConfirm", new OddfolkExpeditionText("expedition.copy.replace.saved.sample") },
            { "inventory", new OddfolkExpeditionText("expedition.copy.inventory") },
            { "map", new OddfolkExpeditionText("expedition.copy.local.map") },
            { "dialogue", new OddfolkExpeditionText("expedition.copy.conversation") },
            { "navBag", new OddfolkExpeditionText("expedition.copy.bag") },
            { "navMap", new OddfolkExpeditionText("expedition.copy.map") },
            { "navTalk", new OddfolkExpeditionText("expedition.copy.talk") },
            { "expedition", new OddfolkExpeditionText("expedition.copy.expedition") },
            { "close", new OddfolkExpeditionText("expedition.copy.close") },
            { "back", new OddfolkExpeditionText("expedition.copy.back.to.kit") },
            { "world", new OddfolkExpeditionText("expedition.copy.world") },
            { "preview", new OddfolkExpeditionText("expedition.copy.preview.controls.outside.the.game.window") },
            { "showPreview", new OddfolkExpeditionText("expedition.copy.show.preview.controls") },
            { "hidePreview", new OddfolkExpeditionText("expedition.copy.hide.preview.controls") },
            { "presentation", new OddfolkExpeditionText("expedition.copy.conversation.presentation") },
            { "sceneDialogue", new OddfolkExpeditionText("expedition.copy.in.scene") },
            { "portraitDialogue", new OddfolkExpeditionText("expedition.copy.portrait.window") },
            { "reset", new OddfolkExpeditionText("expedition.copy.reset.this.world") },
            { "resetTitle", new OddfolkExpeditionText("expedition.copy.start.this.world.again") },
            { "resetCopy", new OddfolkExpeditionText("expedition.copy.this.clears.only.this.world.s.sample.progress.the.other.worlds.are.kept") },
            { "cancel", new OddfolkExpeditionText("expedition.copy.keep.progress") },
            { "resetConfirm", new OddfolkExpeditionText("expedition.copy.reset.progress") },
            { "sample", new OddfolkExpeditionText("expedition.copy.ui.sample.three.independent.worlds") },
            { "same", new OddfolkExpeditionText("expedition.copy.one.interface.three.worlds") },
            { "details", new OddfolkExpeditionText("expedition.copy.item.details") },
            { "equipment", new OddfolkExpeditionText("expedition.copy.equipment") },
            { "key", new OddfolkExpeditionText("expedition.copy.key.item") },
            { "material", new OddfolkExpeditionText("expedition.copy.quest.material") },
            { "consumable", new OddfolkExpeditionText("expedition.copy.consumable") },
            { "keepsake", new OddfolkExpeditionText("expedition.copy.keepsake") },
            { "empty", new OddfolkExpeditionText("expedition.copy.empty") },
            { "equipped", new OddfolkExpeditionText("expedition.copy.equipped") },
            { "selected", new OddfolkExpeditionText("expedition.copy.selected") },
            { "quantity", new OddfolkExpeditionText("expedition.copy.quantity") },
            { "equip", new OddfolkExpeditionText("expedition.copy.equip") },
            { "unequip", new OddfolkExpeditionText("expedition.copy.put.away") },
            { "use", new OddfolkExpeditionText("expedition.copy.use") },
            { "showMap", new OddfolkExpeditionText("expedition.copy.find.on.map") },
            { "rewardLocked", new OddfolkExpeditionText("expedition.copy.return.to.the.keeper.to.earn.this") },
            { "full", new OddfolkExpeditionText("expedition.copy.energy.is.already.full") },
            { "emptyStack", new OddfolkExpeditionText("expedition.copy.no.uses.left") },
            { "gatherAt", new OddfolkExpeditionText("expedition.copy.gather.at.the.resource.waypoint") },
            { "keyKept", new OddfolkExpeditionText("expedition.copy.key.is.kept.after.use") },
            { "inventoryHint", new OddfolkExpeditionText("expedition.copy.choose.an.item.to.inspect.or.use.it") },
            { "noItem", new OddfolkExpeditionText("expedition.copy.nothing.here.yet") },
            { "slots", new OddfolkExpeditionText("expedition.copy.inventory.slots") },
            { "quest", new OddfolkExpeditionText("expedition.copy.current.task") },
            { "unmet", new OddfolkExpeditionText("expedition.copy.meet.the.keeper") },
            { "gathering", new OddfolkExpeditionText("expedition.copy.gathering") },
            { "ready", new OddfolkExpeditionText("expedition.copy.supplies.ready") },
            { "restored", new OddfolkExpeditionText("expedition.copy.return.to.keeper") },
            { "complete", new OddfolkExpeditionText("expedition.copy.completed") },
            { "mapList", new OddfolkExpeditionText("expedition.copy.landmarks") },
            { "locked", new OddfolkExpeditionText("expedition.copy.locked") },
            { "visited", new OddfolkExpeditionText("expedition.copy.visited") },
            { "current", new OddfolkExpeditionText("expedition.copy.you.are.here") },
            { "available", new OddfolkExpeditionText("expedition.copy.available") },
            { "visit", new OddfolkExpeditionText("expedition.copy.travel") },
            { "collect", new OddfolkExpeditionText("expedition.copy.collect") },
            { "talk", new OddfolkExpeditionText("expedition.action.talk") },
            { "accept", new OddfolkExpeditionText("expedition.copy.i.ll.help") },
            { "ask", new OddfolkExpeditionText("expedition.copy.how.do.i.do.that") },
            { "later", new OddfolkExpeditionText("expedition.copy.i.ll.come.back") },
            { "return", new OddfolkExpeditionText("expedition.copy.it.s.done") },
            { "goodbye", new OddfolkExpeditionText("expedition.copy.safe.travels") },
            { "keepGoing", new OddfolkExpeditionText("expedition.copy.i.m.still.looking") },
            { "listen", new OddfolkExpeditionText("expedition.copy.tell.me.again") },
            { "beginHint", new OddfolkExpeditionText("expedition.copy.speak.to.the.keeper.to.open.the.trail") },
            { "needHint", new OddfolkExpeditionText("expedition.copy.gather.three.supplies.to.unlock.this.waypoint") },
            { "readyHint", new OddfolkExpeditionText("expedition.copy.everything.is.ready.visit.the.goal.with.your.key") },
            { "atGoalHint", new OddfolkExpeditionText("expedition.copy.you.are.here.use.the.supplies.and.key.to.open.the.way") },
            { "meetKeeper", new OddfolkExpeditionText("expedition.copy.talk.to.the.keeper") },
            { "returnHint", new OddfolkExpeditionText("expedition.copy.the.way.is.open.return.to.the.keeper") },
            { "completeHint", new OddfolkExpeditionText("expedition.copy.a.promise.kept.your.reward.is.in.your.inventory") },
            { "progressHint", new OddfolkExpeditionText("expedition.copy.visit.the.resource.waypoint.keep.your.tool.equipped.to.gather") },
            { "mapNote", new OddfolkExpeditionText("expedition.copy.schematic.route.sample.transitions.no.character.movement") },
            { "location", new OddfolkExpeditionText("expedition.copy.current.place") },
            { "cost", new OddfolkExpeditionText("expedition.copy.10.energy") },
            { "requirement", new OddfolkExpeditionText("expedition.copy.3.supplies.key") },
            { "visitResource", new OddfolkExpeditionText("expedition.copy.visit.the.resource.waypoint.first") },
            { "collectReady", new OddfolkExpeditionText("expedition.copy.ready.to.gather") },
            { "equipTool", new OddfolkExpeditionText("expedition.copy.equip.your.tool.to.gather") },
            { "lowEnergy", new OddfolkExpeditionText("expedition.copy.not.enough.energy.use.the.restore.item.in.your.inventory") },
            { "enough", new OddfolkExpeditionText("expedition.copy.you.have.all.three.supplies") },
            { "done", new OddfolkExpeditionText("expedition.copy.already.completed") },
            { "gathered", new OddfolkExpeditionText("expedition.copy.supply.gathered") },
            { "suppliesReady", new OddfolkExpeditionText("expedition.copy.all.three.supplies.are.ready") },
            { "accepted", new OddfolkExpeditionText("expedition.copy.task.accepted.the.resource.waypoint.is.open") },
            { "goalRestored", new OddfolkExpeditionText("expedition.copy.the.goal.is.restored.return.to.the.keeper") },
            { "returned", new OddfolkExpeditionText("expedition.copy.task.complete.your.keepsake.is.in.the.inventory") },
            { "tonicUsed", new OddfolkExpeditionText("expedition.copy.restored.40.energy.up.to.100") },
            { "putAway", new OddfolkExpeditionText("expedition.copy.tool.put.away") },
            { "toolEquipped", new OddfolkExpeditionText("expedition.copy.tool.equipped") },
            { "resetDone", new OddfolkExpeditionText("expedition.copy.this.world.has.been.reset") },
            { "arrived", new OddfolkExpeditionText("expedition.copy.arrived") },
            { "invalidAction", new OddfolkExpeditionText("expedition.copy.that.action.is.not.available") },
            { "language", new OddfolkExpeditionText("expedition.copy.language") },
            { "contrast", new OddfolkExpeditionText("expedition.copy.high.contrast") },
            { "large", new OddfolkExpeditionText("expedition.copy.large.text") },
            { "reduced", new OddfolkExpeditionText("expedition.copy.reduce.motion") },
            { "settings", new OddfolkExpeditionText("expedition.copy.view.options") },
            { "settingsNote", new OddfolkExpeditionText("expedition.copy.these.options.apply.to.this.sample") },
            { "slotEmpty", new OddfolkExpeditionText("expedition.copy.empty.inventory.slot") },
            { "inspect", new OddfolkExpeditionText("expedition.copy.inspect") },
            { "acceptedDialogue", new OddfolkExpeditionText("expedition.copy.thank.you.gather.three.supplies.at.the.marked.waypoint.then.bring.them.to.the.go") },
            { "progressDialogue", new OddfolkExpeditionText("expedition.copy.the.marked.waypoint.has.what.you.need.come.back.when.the.route.is.restored") },
            { "readyDialogue", new OddfolkExpeditionText("expedition.copy.you.have.enough.the.goal.is.marked.on.your.map") },
            { "returnDialogue", new OddfolkExpeditionText("expedition.copy.you.found.the.way.tell.me.when.you.are.ready.to.finish") },
            { "completedDialogue", new OddfolkExpeditionText("expedition.copy.the.route.is.open.you.can.keep.exploring.this.interface") },
            { "demoTransitions", new OddfolkExpeditionText("expedition.copy.sample.actions") },
            { "route", new OddfolkExpeditionText("expedition.copy.route") },
            { "restoreHint", new OddfolkExpeditionText("expedition.copy.restores.40.energy") },
            { "owned", new OddfolkExpeditionText("expedition.copy.carried") },
            { "notOwned", new OddfolkExpeditionText("expedition.copy.not.yet.earned") },
            { "error", new OddfolkExpeditionText("expedition.copy.action.unavailable") },
            { "memoryOnly", new OddfolkExpeditionText("expedition.copy.native.ui.sample.progress.stays.in.memory.only") },
            { "away", new OddfolkExpeditionText("expedition.copy.visit.the.keeper.in.the.sample.to.continue.this.conversation") },
        };
        public static string Text(string key, OddfolkLocale locale) => Copy.TryGetValue(key, out var text) ? text.Get(locale) : key;
        private static readonly OddfolkExpeditionPack[] Packs =
        {
            new OddfolkExpeditionPack(OddfolkExpeditionWorld.Woods,
                new Dictionary<string, OddfolkExpeditionText>
                {
                    { "accept", new OddfolkExpeditionText("expedition.copy.i.ll.bring.the.light.back") },
                    { "ask", new OddfolkExpeditionText("expedition.copy.why.do.the.moths.gather.there") },
                    { "answer", new OddfolkExpeditionText("expedition.copy.they.follow.the.seeds.after.dusk.look.beside.the.stream.take.only.what.the.lante") },
                    { "title", new OddfolkExpeditionText("expedition.copy.the.quiet.woods") },
                    { "genre", new OddfolkExpeditionText("expedition.copy.a.lantern.lit.adventure") },
                    { "energy", new OddfolkExpeditionText("expedition.copy.lantern.light") },
                    { "keeper", new OddfolkExpeditionText("expedition.copy.mara") },
                    { "role", new OddfolkExpeditionText("expedition.copy.trail.keeper") },
                    { "quest", new OddfolkExpeditionText("expedition.copy.light.the.trail.beacon") },
                    { "goalVerb", new OddfolkExpeditionText("expedition.copy.light.beacon") },
                    { "collect", new OddfolkExpeditionText("expedition.copy.gather.seed") },
                    { "intro", new OddfolkExpeditionText("expedition.copy.the.beacon.went.dark.before.the.mist.arrived.will.you.bring.three.glow.seeds.fro") },
                    { "hint", new OddfolkExpeditionText("expedition.copy.keep.your.lantern.equipped.gather.in.the.grove.then.take.three.seeds.to.the.beac") },
                    { "thanks", new OddfolkExpeditionText("expedition.copy.there.it.is.a.light.for.everyone.walking.home.this.brooch.is.yours") },
                },
                new[] { new OddfolkExpeditionText("expedition.copy.lantern"), new OddfolkExpeditionText("expedition.copy.old.key"), new OddfolkExpeditionText("expedition.copy.glow.seeds"), new OddfolkExpeditionText("expedition.copy.lantern.oil"), new OddfolkExpeditionText("expedition.copy.trail.brooch"), new OddfolkExpeditionText("expedition.copy.empty.slot") },
                new[] { new OddfolkExpeditionText("expedition.copy.a.little.warmth.to.carry.into.the.dark.equip.it.to.gather.glow.seeds"), new OddfolkExpeditionText("expedition.copy.opens.the.beacon.s.old.iron.door.the.key.stays.with.you"), new OddfolkExpeditionText("expedition.copy.three.seeds.will.keep.the.trail.alight.until.morning"), new OddfolkExpeditionText("expedition.copy.a.small.flask.of.clear.oil.restores.40.light.up.to.100"), new OddfolkExpeditionText("expedition.copy.a.small.thank.you.from.the.keeper.earn.it.by.returning.after.the.beacon.is.lit"), new OddfolkExpeditionText("expedition.copy.a.little.room.for.what.you.find.next") },
                new[] { new OddfolkExpeditionText("expedition.copy.keeper.s.clearing"), new OddfolkExpeditionText("expedition.copy.firefly.grove"), new OddfolkExpeditionText("expedition.copy.trail.beacon") }),
            new OddfolkExpeditionPack(OddfolkExpeditionWorld.Garden,
                new Dictionary<string, OddfolkExpeditionText>
                {
                    { "accept", new OddfolkExpeditionText("expedition.copy.i.ll.bring.the.relay.online") },
                    { "ask", new OddfolkExpeditionText("expedition.copy.are.the.spores.safe.to.handle") },
                    { "answer", new OddfolkExpeditionText("expedition.copy.keep.them.in.the.insulated.capsule.they.carry.a.charge.but.the.living.beds.will.") },
                    { "title", new OddfolkExpeditionText("expedition.copy.the.glass.garden") },
                    { "genre", new OddfolkExpeditionText("expedition.copy.a.quiet.science.fiction.journey") },
                    { "energy", new OddfolkExpeditionText("expedition.copy.cell.power") },
                    { "keeper", new OddfolkExpeditionText("expedition.copy.iona") },
                    { "role", new OddfolkExpeditionText("expedition.copy.station.botanist") },
                    { "quest", new OddfolkExpeditionText("expedition.copy.restore.the.garden.relay") },
                    { "goalVerb", new OddfolkExpeditionText("expedition.copy.restore.relay") },
                    { "collect", new OddfolkExpeditionText("expedition.copy.collect.spore") },
                    { "intro", new OddfolkExpeditionText("expedition.copy.the.relay.is.silent.but.the.nursery.is.still.growing.bring.three.conductive.spor") },
                    { "hint", new OddfolkExpeditionText("expedition.copy.equip.the.power.cell.before.collecting.spores.bring.three.to.the.relay.your.serv") },
                    { "thanks", new OddfolkExpeditionText("expedition.copy.listen.the.garden.is.breathing.again.you.ve.earned.its.insignia") },
                },
                new[] { new OddfolkExpeditionText("expedition.copy.power.cell"), new OddfolkExpeditionText("expedition.copy.service.key"), new OddfolkExpeditionText("expedition.copy.conductive.spores"), new OddfolkExpeditionText("expedition.copy.coolant.vial"), new OddfolkExpeditionText("expedition.copy.garden.insignia"), new OddfolkExpeditionText("expedition.copy.empty.slot") },
                new[] { new OddfolkExpeditionText("expedition.copy.a.steady.cyan.pulse.equip.it.to.collect.conductive.spores"), new OddfolkExpeditionText("expedition.copy.unlocks.the.relay.s.service.hatch.the.key.stays.with.you"), new OddfolkExpeditionText("expedition.copy.three.spores.will.bridge.the.relay.s.damaged.contacts"), new OddfolkExpeditionText("expedition.copy.a.sealed.cooling.dose.restores.40.power.up.to.100"), new OddfolkExpeditionText("expedition.copy.a.caretaker.s.thanks.earn.it.by.returning.after.the.relay.is.restored"), new OddfolkExpeditionText("expedition.copy.a.little.room.for.what.you.find.next") },
                new[] { new OddfolkExpeditionText("expedition.copy.caretaker.s.dome"), new OddfolkExpeditionText("expedition.copy.spore.nursery"), new OddfolkExpeditionText("expedition.copy.garden.relay") }),
            new OddfolkExpeditionPack(OddfolkExpeditionWorld.Causeway,
                new Dictionary<string, OddfolkExpeditionText>
                {
                    { "accept", new OddfolkExpeditionText("expedition.copy.i.ll.find.the.missing.echoes") },
                    { "ask", new OddfolkExpeditionText("expedition.copy.what.happened.to.the.crossing") },
                    { "answer", new OddfolkExpeditionText("expedition.copy.the.stone.forgot.the.names.of.those.it.carried.its.echoes.are.scattered.below.th") },
                    { "title", new OddfolkExpeditionText("expedition.copy.the.hollow.causeway") },
                    { "genre", new OddfolkExpeditionText("expedition.copy.a.journey.through.old.magic") },
                    { "energy", new OddfolkExpeditionText("expedition.copy.relic.focus") },
                    { "keeper", new OddfolkExpeditionText("expedition.copy.orin") },
                    { "role", new OddfolkExpeditionText("expedition.copy.crossing.archivist") },
                    { "quest", new OddfolkExpeditionText("expedition.copy.reveal.the.hidden.crossing") },
                    { "goalVerb", new OddfolkExpeditionText("expedition.copy.reveal.crossing") },
                    { "collect", new OddfolkExpeditionText("expedition.copy.gather.echo") },
                    { "intro", new OddfolkExpeditionText("expedition.copy.the.stones.remember.a.crossing.we.can.no.longer.see.bring.three.echoes.from.the.") },
                    { "hint", new OddfolkExpeditionText("expedition.copy.equip.the.relic.to.gather.echoes.bring.three.to.the.crossing.the.gate.key.wakes.") },
                    { "thanks", new OddfolkExpeditionText("expedition.copy.a.path.where.there.was.only.mist.take.this.seal.and.travel.gently") },
                },
                new[] { new OddfolkExpeditionText("expedition.copy.violet.relic"), new OddfolkExpeditionText("expedition.copy.gate.key"), new OddfolkExpeditionText("expedition.copy.echo.shards"), new OddfolkExpeditionText("expedition.copy.focus.tonic"), new OddfolkExpeditionText("expedition.copy.wayfarer.s.seal"), new OddfolkExpeditionText("expedition.copy.empty.slot") },
                new[] { new OddfolkExpeditionText("expedition.copy.an.old.light.that.remembers.the.path.equip.it.to.gather.echoes"), new OddfolkExpeditionText("expedition.copy.turns.the.lock.beneath.the.crossing.stone.the.key.stays.with.you"), new OddfolkExpeditionText("expedition.copy.three.echoes.can.make.the.lost.stones.answer.again"), new OddfolkExpeditionText("expedition.copy.a.warming.violet.draught.restores.40.focus.up.to.100"), new OddfolkExpeditionText("expedition.copy.a.mark.of.safe.passage.earn.it.by.returning.after.the.crossing.is.revealed"), new OddfolkExpeditionText("expedition.copy.a.little.room.for.what.you.find.next") },
                new[] { new OddfolkExpeditionText("expedition.copy.watcher.s.rest"), new OddfolkExpeditionText("expedition.copy.echo.terrace"), new OddfolkExpeditionText("expedition.copy.hidden.crossing") }),
        };
        public static OddfolkExpeditionPack Pack(OddfolkExpeditionWorld world)
        {
            if (!OddfolkExpeditionState.Valid(world)) throw new ArgumentOutOfRangeException(nameof(world));
            return Packs[(int)world];
        }
    }
}
