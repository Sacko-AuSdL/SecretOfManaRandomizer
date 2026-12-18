using SoMRandomizer.config.settings;
using SoMRandomizer.processing.common;
using SoMRandomizer.processing.common.structure;
using SoMRandomizer.processing.openworld;
using SoMRandomizer.util;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SoMRandomizer.processing.hacks.openworld
{
    /// <summary>Open World identification, separate from every Orb's progression event.</summary>
    public sealed class CrystalOrbAnalyze : RandoProcessor
    {
        public const int ANALYZE_SPELL_ID = 0x17;
        // Vanilla's Gnome identification event, no longer called by Open World's checkers.
        public const int IDENTIFICATION_EVENT = 0x358;
        public const int RESUME_EVENT = 0x359;
        public const string DISPATCH_ROUTINE = "crystalOrbAnalyzeDispatchRoutine";
        public const string TEXT_ROUTINE = "crystalOrbAnalyzeTextRoutine";
        public const string RESUME_ROUTINE = "crystalOrbAnalyzeResumeRoutine";
        public const string CHECKER_ROUTINE = "crystalOrbAnalyzeCheckerRoutine";
        public const string CLEAR_ROUTINE = "crystalOrbAnalyzeClearRoutine";
        public const int PENDING_IDENTIFICATION = 2;
        public const int ARMED_ACTIVATION = 3;
        private const int ContextBase = CustomRamOffsets.SPELL_SHUFFLE_ORB_CONTEXT;
        private const int DISPATCH_HOOK = 0x3FB8;
        // $57's native player-name substitution uses 12 bytes plus a terminator.
        // This is NOT the separate 28-character targeting-name buffer.
        private const int MAX_ANALYZE_NAME_LENGTH = 12;

        protected override string getName() { return "Crystal Orb Analyze identification"; }

        protected override bool process(byte[] origRom, byte[] outRom, string seed,
            RandoSettings settings, RandoContext context)
        {
            if(settings.get(CommonSettings.PROPERTYNAME_MODE) != OpenWorldSettings.MODE_KEY) return false;
            // This hook follows SpellShuffle's $3FAA capture; do not replace that hook.
            // $C0:3FB8 has A=object event, X=physical caster, Y=special target, DB=$7E.
            if(!outRom.Skip(DISPATCH_HOOK).Take(4).SequenceEqual(new byte[] {0x22,0,0x80,1}))
                throw new InvalidOperationException("Crystal Orb Analyze dispatch hook already owned.");
            if(context.replacementEvents.ContainsKey(IDENTIFICATION_EVENT) || context.replacementEvents.ContainsKey(RESUME_EVENT))
                throw new InvalidOperationException("Crystal Orb Analyze identification event already owned.");

            var elements = ElementSwaps.getCrystalOrbElementMap(context);
            var requirements = CrystalOrbRequirements.getResolvedRequirements(context);
            // Read the published seed result only. Never resolve/roll requirements here.
            var names = new Dictionary<int, string>();
            bool shuffled = SpellShuffleAssignments.isEnabled(settings) && context.workingData.hasSetting(SpellShuffle.CAPTURE_ROUTINE);
            var sylphidRoutes = new List<CrystalOrbRequirements.Route>();
            var shuffledMagicRoutes = new List<KeyValuePair<CrystalOrbRequirements.Route, byte>>();
            foreach(var entry in elements)
            {
                CrystalOrbRequirement requirement;
                requirements.TryGetValue(entry.Key, out requirement);
                names[entry.Key] = entry.Value == 0xFF && requirement == null
                    ? "Inactive"
                    : CrystalOrbColors.getInjectedOrbAnalyzeText(entry.Value, requirement).Trim();
                if (requirement != null && requirement.Type != CrystalOrbRequirementType.Magic) continue;
                byte family = requirement == null ? entry.Value : requirement.Value;
                if (family < 0x81 || family > 0x88) continue;
                var route = CrystalOrbRequirements.ROUTES.Single(r => r.MapNumber == entry.Key);
                if (shuffled) shuffledMagicRoutes.Add(new KeyValuePair<CrystalOrbRequirements.Route, byte>(route, family));
                else if (family == 0x85) sylphidRoutes.Add(route);
            }

            CodeGenerationUtils.ensureSpaceInBank(ref context.workingOffset, 8192);
            int dispatch = context.workingOffset;
            var w = new Writer(outRom, dispatch);
            w.B(0x08,0xC2,0x30,0x48,0xDA,0x5A); // PHP; REP #$30; PHA; PHX; PHY
            w.B(0x8A); w.W(0xC9,0x600); w.If(0xB0,"dispatch");
            w.W(0x29,0x1FF); w.If(0xD0,"dispatch"); // aligned physical player
            w.B(0x98); w.W(0xC9,0x600); w.If(0x90,"dispatch");
            w.W(0xC9,0x1800); w.If(0xB0,"dispatch");
            w.W(0x29,0x1FF); w.If(0xD0,"dispatch"); // aligned nonplayer target
            w.B(0xE2,0x20,0xB9,0xE7,0xE1,0xC9,0x55); w.If(0xD0,"dispatch");
            w.B(0xB9,0,0xE0); w.If(0xF0,"dispatch"); w.If(0x30,"dispatch");
            // BOTH are actual spell IDs, not destination spirit, color or spell power.
            w.B(0xBD,0x70,0xE1,0xC9,ANALYZE_SPELL_ID); w.If(0xD0,"dispatch");
            w.B(0xB9,0x81,0xE1,0xC9,ANALYZE_SPELL_ID); w.If(0xD0,"dispatch");

            // Invalidate only this target's captured source, including rejected/busy
            // dispatches. Another actor's pending cast must remain independent.
            w.B(0xC2,0x20,0x98);
            for(int i=0;i<6;i++) w.B(0x4A);
            w.B(0xAA,0xE2,0x20);
            if (shuffledMagicRoutes.Count != 0)
            {
                // Capture already validated the physical caster, learned slot and
                // target. A matched Analyze keeps that record for the normal checker.
                w.L(0xBF,ContextBase); w.B(0xC9,1); w.If(0xD0,"identifyOnly");
                w.B(0xC2,0x20,0x98); w.L(0xCF,0x7E00D4); w.If(0xD0,"identifyOnly");
                foreach (var route in shuffledMagicRoutes)
                {
                    string next = "assigned" + route.Key.MapNumber;
                    w.B(0xC2,0x20); w.L(0xAF,0x7E00DC); w.W(0xC9,route.Key.MapNumber); w.If(0xD0,next);
                    w.B(0xA3,5); w.W(0xC9,route.Key.OrbEvent); w.If(0xD0,"identifyOnly");
                    w.B(0xE2,0x20); w.L(0xBF,ContextBase+1); w.B(0xC9,route.Value); w.If(0xF0,"dispatch");
                    w.Jump("identifyOnly");
                    w.Label(next);
                }
                w.Label("identifyOnly");
            }
            w.B(0xE2,0x20,0xA9,0); w.L(0x9F,CustomRamOffsets.SPELL_SHUFFLE_ORB_CONTEXT);
            // A pre-existing physical pass for this exact Orb must not survive
            // identification and activate it later. Do not cancel other targets.
            w.B(0xC2,0x20,0x98); w.L(0xCF,CustomRamOffsets.CRYSTAL_ORB_PENDING_TARGET_16BIT);
            w.If(0xD0,"identify");
            w.L(0xAF,0x7E00DC); w.L(0xCF,CustomRamOffsets.CRYSTAL_ORB_PENDING_MAP_16BIT);
            w.If(0xD0,"identify");
            w.B(0xE2,0x20,0xA9,0); w.L(0x8F,CustomRamOffsets.CRYSTAL_ORB_PENDING_STATE);
            w.Label("identify");
            // Do not steal a running event. Bind/snapshot only accepted notifications.
            // Per-actor reserved bytes +6/+7 retain the original individual Orb event.
            w.B(0xE2,0x20); w.L(0xAF,0x7E00D0); w.B(0xC9,0); w.If(0xF0,"save");
            w.B(0xC9,0xFF); w.If(0xD0,"selectIdentify");
            w.Label("save");
            w.B(0xC2,0x20,0x98); w.L(0x8F,0x7E00D4);
            w.B(0xE2,0x20,0xA9,0x85); w.L(0x9F,ContextBase+1);
            w.B(0xA9,ANALYZE_SPELL_ID); w.L(0x9F,ContextBase+2);
            w.B(0xC2,0x20,0xA3,3); for(int i=0;i<9;i++) w.B(0x4A);
            w.B(0xE2,0x20); w.L(0x9F,ContextBase+3);
            w.B(0xC2,0x20); w.L(0xAF,0x7E00DC); w.L(0x9F,ContextBase+4);
            w.B(0xA3,5); w.L(0x9F,ContextBase+6);
            w.B(0xE2,0x20,0xA9,PENDING_IDENTIFICATION); w.L(0x9F,ContextBase);
            // Replace saved A, not the actor event or any checker/completion flag.
            // Select the activation continuation before opening any dialogue. Match
            // BOTH the cached Sylphid route's map and its individual actor event;
            // another target/event on the same map must not inherit this shortcut.
            foreach(var route in sylphidRoutes)
            {
                string next = "direct" + route.MapNumber;
                w.B(0xC2,0x20); w.L(0xAF,0x7E00DC); w.W(0xC9,route.MapNumber); w.If(0xD0,next);
                w.B(0xA3,5); w.W(0xC9,route.OrbEvent); w.If(0xD0,"selectIdentify");
                w.W(0xA9,RESUME_EVENT); w.B(0x83,5); w.Jump("dispatch");
                w.Label(next);
            }
            w.Label("selectIdentify");
            // Unknown/inactive Orbs are also identification-only, never activatable by Analyze.
            w.B(0xC2,0x20); w.W(0xA9,IDENTIFICATION_EVENT); w.B(0x83,5);
            w.Label("dispatch");
            w.B(0xC2,0x30,0x7A,0xFA,0x68,0x28);
            w.L(0x22,0x018000); w.B(0x6B); // unchanged native busy guard/event startup
            w.Finish(); context.workingOffset = w.Position;
            context.workingData.setInt(DISPATCH_ROUTINE, dispatch + 0xC00000);
            outRom[DISPATCH_HOOK] = 0x22;
            outRom[DISPATCH_HOOK+1] = (byte)dispatch;
            outRom[DISPATCH_HOOK+2] = (byte)(dispatch >> 8);
            outRom[DISPATCH_HOOK+3] = (byte)((dispatch >> 16) + 0xC0);

            int text = context.workingOffset;
            w = new Writer(outRom, text);
            w.B(0x08,0xC2,0x30,0x48,0xDA,0x5A);
            foreach(var entry in names)
            {
                string next = "map" + entry.Key;
                w.L(0xAF,0x7E00DC); w.W(0xC9,entry.Key); w.If(0xD0,next);
                EmitText(w, entry.Value); w.Jump("end"); w.Label(next);
            }
            EmitText(w, "Unknown");
            w.Label("end"); w.B(0xC2,0x30,0x7A,0xFA,0x68,0x28,0x6B);
            w.Finish(); context.workingOffset = w.Position;
            context.workingData.setInt(TEXT_ROUTINE, text + 0xC00000);
            int command = context.eventHackMgr.registerNewEvent("Crystal Orb Analyze text", text);
            int resume = context.workingOffset;
            EmitPass(outRom, context, sylphidRoutes, false);
            context.workingData.setInt(RESUME_ROUTINE, resume + 0xC00000);
            int resumeCommand = context.eventHackMgr.registerNewEvent("Crystal Orb Analyze resume", resume, false);
            int check = context.workingOffset;
            EmitPass(outRom, context, sylphidRoutes, true);
            context.workingData.setInt(CHECKER_ROUTINE, check + 0xC00000);
            int checkCommand = context.eventHackMgr.registerNewEvent("Crystal Orb Analyze Sylphid pass", check, false);
            var ev = new EventScript();
            ev.OpenDialogueBox(); ev.AddDialogue("Crystal Orb requires:\n", null);
            ev.Add(EventCommandEnum.CUSTOM_EVENT_COMMANDS.Value, (byte)command);
            ev.DialogueWait(); ev.CloseDialogueBox();
            // The native dialogue renderer continues scanning after $51. A $57
            // here is interpreted as text even when CustomEventManager registered
            // it as state-only. Stop that scan with a real event command (< $50),
            // then let the event interpreter enter the state-only continuation.
            ev.Jump(RESUME_EVENT); ev.End();
            context.replacementEvents[IDENTIFICATION_EVENT] = ev;
            var continuation = new EventScript();
            continuation.Add(EventCommandEnum.CUSTOM_EVENT_COMMANDS.Value, (byte)resumeCommand);
            continuation.End();
            // Resume selects a SAME-BANK continuation directly for Sylphid. Other
            // requirements reach it only after identification has waited/closed.
            // Every transfer enters the individual event, never a final success shortcut.
            foreach(var route in sylphidRoutes) continuation.Jump(route.OrbEvent);
            continuation.End();
            context.replacementEvents[RESUME_EVENT] = continuation;
            if(sylphidRoutes.Count > 0)
            {
                var original = context.replacementEvents[0x352];
                if(!original.Take(4).SequenceEqual(new byte[] {0x34,4,0x80,8}))
                    throw new InvalidOperationException("Unexpected Sylphid checker animation prefix.");
                var checker = new EventScript();
                checker.AddRange(original.Take(4)); // preserve the normal Orb animation/wait
                checker.Add(EventCommandEnum.CUSTOM_EVENT_COMMANDS.Value, (byte)checkCommand);
                checker.Logic(0x9A, 1, 1, new byte[] {0x02,0x00});
                checker.AddRange(original.Skip(4));
                context.replacementEvents[0x352] = checker;
            }
            if(!context.workingData.hasSetting(SpellShuffle.CLEAR_ROUTINE))
            {
                // Shuffle already owns this clear when enabled. Off still needs the
                // same map/save-load lifetime now that identification can queue a pass.
                if(!outRom.Skip(0xBC14).Take(4).SequenceEqual(new byte[] {0x22,0x5C,0xAA,2}))
                    throw new InvalidOperationException("Crystal Orb Analyze map-clear hook already owned.");
                int clear = context.workingOffset;
                w = new Writer(outRom, clear);
                w.B(0x08,0xC2,0x30,0x48,0xDA); w.W(0xA2,95); w.B(0xE2,0x20,0xA9,0);
                w.Label("loop"); w.L(0x9F,ContextBase); w.B(0xCA); w.If(0x10,"loop");
                w.B(0xC2,0x30,0xFA,0x68,0x28); w.L(0x22,0x02AA5C); w.B(0x6B);
                w.Finish(); context.workingOffset=w.Position;
                outRom[0xBC14]=0x22; outRom[0xBC15]=(byte)clear; outRom[0xBC16]=(byte)(clear>>8); outRom[0xBC17]=(byte)((clear>>16)+0xC0);
                context.workingData.setInt(CLEAR_ROUTINE,clear+0xC00000);
            }
            return true;
        }

        private static void EmitPass(byte[] rom, RandoContext context,
            List<CrystalOrbRequirements.Route> routes, bool checker)
        {
            var w = new Writer(rom, context.workingOffset);
            w.B(0x08,0xC2,0x30,0x48,0xDA,0x5A,0x8B,0xE2,0x20,0xA9,0x7E,0x48,0xAB);
            if(checker) { w.B(0xA9,0); w.L(0x8F,0x7ECF9A); }
            w.B(0xC2,0x20); w.L(0xAF,0x7E00D4);
            w.W(0xC9,0x600); w.If(0x90,"end"); w.W(0xC9,0x1800); w.If(0xB0,"end");
            w.W(0x29,0x1FF); w.If(0xD0,"end");
            w.L(0xAF,0x7E00D4); w.B(0xA8); for(int i=0;i<6;i++) w.B(0x4A);
            w.B(0xAA,0xE2,0x20); w.L(0xBF,ContextBase);
            w.B(0xC9,(byte)(checker ? ARMED_ACTIVATION : PENDING_IDENTIFICATION)); w.If(0xD0,"end");
            // Consume before validation, including every stale/mismatched exit.
            w.B(0xA9,0); w.L(0x9F,ContextBase);
            w.L(0xBF,ContextBase+1); w.B(0xC9,0x85); w.If(0xD0,"end");
            w.L(0xBF,ContextBase+2); w.B(0xC9,ANALYZE_SPELL_ID); w.If(0xD0,"end");
            w.L(0xBF,ContextBase+3); w.B(0xC9,3); w.If(0xB0,"end");
            w.B(0xB9,0,0xE0); w.If(0xF0,"end"); w.If(0x30,"end");
            w.B(0xB9,0xE7,0xE1,0xC9,0x55); w.If(0xD0,"end");
            w.B(0xB9,0x81,0xE1,0xC9,ANALYZE_SPELL_ID); w.If(0xD0,"end");
            w.B(0xC2,0x20); w.L(0xBF,ContextBase+4); w.L(0xCF,0x7E00DC); w.If(0xD0,"end");
            w.B(0xB9,0x3E,0xE0); w.W(0x29,0xFFF); w.L(0xDF,ContextBase+6); w.If(0xD0,"end");
            for(int i=0;i<routes.Count;i++)
            {
                var route=routes[i]; string next="route"+i;
                w.L(0xAF,0x7E00DC); w.W(0xC9,route.MapNumber); w.If(0xD0,next);
                w.L(0xBF,ContextBase+6); w.W(0xC9,route.OrbEvent); w.If(0xD0,"end");
                if(route.MapNumber >= ElementSwaps.ORBMAP_GRANDPALACE_FIRST && route.MapNumber <= ElementSwaps.ORBMAP_GRANDPALACE_LAST)
                {
                    // These individual events increment their counter inline; reject
                    // a repeated notification after the destination has already cleared.
                    w.B(0xE2,0x20); w.L(0xAF,0x7ECFE8+route.MapNumber-ElementSwaps.ORBMAP_GRANDPALACE_FIRST); w.If(0xD0,"end");
                }
                if(checker) { w.B(0xE2,0x20,0xA9,1); w.L(0x8F,0x7ECF9A); }
                else
                {
                    w.B(0xE2,0x20,0xA9,ARMED_ACTIVATION); w.L(0x9F,ContextBase);
                    // CustomEventManager advances D1 by two after this command.
                    // Skip its following END and previous two-byte JUMPs. EventExpander
                    // guarantees a whole event stays in one bank, so D3 is unchanged.
                    w.B(0xC2,0x20); w.L(0xAF,0x7E00D1); w.B(0x18); w.W(0x69,1+2*i); w.L(0x8F,0x7E00D1);
                }
                w.Jump("end"); w.Label(next); w.B(0xC2,0x20);
            }
            w.Label("end"); w.B(0xAB,0xC2,0x30,0x7A,0xFA,0x68,0x28,0x6B);
            w.Finish(); context.workingOffset=w.Position;
        }

        private static void EmitText(Writer w, string text)
        {
            var bytes = VanillaEventUtil.getBytes(text);
            if(bytes.Count > MAX_ANALYZE_NAME_LENGTH)
                throw new InvalidOperationException("Crystal Orb Analyze name exceeds text buffer limit.");
            w.B(0xE2,0x20);
            for(int i=0;i<=bytes.Count;i++)
            {
                w.B(0xA9,i < bytes.Count ? bytes[i] : (byte)0);
                w.L(0x8F,0x7EA22F+i);
            }
            w.B(0xC2,0x20);
        }

        private sealed class Writer
        {
            private readonly byte[] rom;
            private readonly Dictionary<string,int> labels = new Dictionary<string,int>();
            private readonly List<KeyValuePair<int,string>> branches = new List<KeyValuePair<int,string>>();
            internal int Position;
            internal Writer(byte[] rom, int position) { this.rom=rom; Position=position; }
            internal void B(params byte[] bytes) { foreach(byte b in bytes) rom[Position++]=b; }
            internal void W(byte op,int value) { B(op,(byte)value,(byte)(value>>8)); }
            internal void L(byte op,int value) { B(op,(byte)value,(byte)(value>>8),(byte)(value>>16)); }
            internal void Label(string name) { labels.Add(name,Position); }
            internal void Jump(string name) { B(0x82,0,0); branches.Add(new KeyValuePair<int,string>(Position-2,name)); }
            internal void If(byte op,string name) { B((byte)(op^0x20),3); Jump(name); }
            internal void Finish()
            {
                foreach(var b in branches) { int delta=labels[b.Value]-b.Key-2; rom[b.Key]=(byte)delta; rom[b.Key+1]=(byte)(delta>>8); }
            }
        }
    }
}
