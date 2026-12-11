using System;
using System.Collections.Generic;
using Life.Domain.Events;
using Life.Domain.Model;

namespace Life.Domain.Simulation
{
    public static class ConditionEvaluator
    {
        public static bool TryBindActors(
            GameState state,
            List<ActorSlotDefinition> slots,
            out Dictionary<string, string> bindings)
        {
            bindings = new Dictionary<string, string>(StringComparer.Ordinal);
            if (slots == null || slots.Count == 0) return true;

            List<NpcState> sortedNpcs = new List<NpcState>(state.Npcs);
            sortedNpcs.Sort(delegate(NpcState a, NpcState b) { return string.CompareOrdinal(a.Id, b.Id); });

            HashSet<string> usedNpcIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < slots.Count; i++)
            {
                ActorSlotDefinition slot = slots[i];
                NpcState matched = null;
                for (int n = 0; n < sortedNpcs.Count; n++)
                {
                    NpcState npc = sortedNpcs[n];
                    if (!npc.IsActive || usedNpcIds.Contains(npc.Id)) continue;
                    if (!string.IsNullOrEmpty(slot.Role) && !string.Equals(npc.Role, slot.Role, StringComparison.Ordinal))
                    {
                        continue;
                    }
                    if (!string.IsNullOrEmpty(slot.Relationship) && !string.Equals(slot.Relationship, "any", StringComparison.Ordinal))
                    {
                        RelationshipEdge edge = state.FindRelationship(state.Player.Id, npc.Id);
                        if (edge == null || !string.Equals(edge.RelationshipType, slot.Relationship, StringComparison.Ordinal))
                        {
                            continue;
                        }
                    }
                    matched = npc;
                    break;
                }

                if (matched == null)
                {
                    return false;
                }
                usedNpcIds.Add(matched.Id);
                bindings[slot.Slot] = matched.Id;
            }
            return true;
        }

        public static bool Evaluate(
            GameState state,
            ConditionDefinition cond,
            Dictionary<string, string> actorBindings)
        {
            if (cond == null) return true;

            switch (cond.Type)
            {
                case "all":
                    for (int i = 0; i < cond.Children.Count; i++)
                    {
                        if (!Evaluate(state, cond.Children[i], actorBindings)) return false;
                    }
                    return true;

                case "any":
                    for (int i = 0; i < cond.Children.Count; i++)
                    {
                        if (Evaluate(state, cond.Children[i], actorBindings)) return true;
                    }
                    return false;

                case "not":
                    return cond.Children.Count == 1 && !Evaluate(state, cond.Children[0], actorBindings);

                case "statAtLeast":
                    return state.Player.GetStat(cond.Stat) >= cond.Value;

                case "statAtMost":
                    return state.Player.GetStat(cond.Stat) <= cond.Value;

                case "hasActor":
                    return actorBindings != null && actorBindings.ContainsKey(cond.Slot);

                case "hasFlag":
                    return state.Player.HasFlag(cond.Key);

                case "notHasFlag":
                    return !state.Player.HasFlag(cond.Key);

                case "hasMemory":
                    for (int i = 0; i < state.Memories.Count; i++)
                    {
                        if (string.Equals(state.Memories[i].Tag, cond.Key, StringComparison.Ordinal))
                        {
                            return true;
                        }
                    }
                    return false;

                case "cashAtLeast":
                    return state.Player.CashVnd >= cond.Value;

                case "ageAtLeast":
                    return state.Player.AgeYears >= cond.Value;

                case "ageAtMost":
                    return state.Player.AgeYears <= cond.Value;

                case "relationshipAtLeast":
                    if (actorBindings == null || !actorBindings.ContainsKey(cond.Slot)) return false;
                    string targetId = actorBindings[cond.Slot];
                    RelationshipEdge edge = state.FindRelationship(state.Player.Id, targetId);
                    if (edge == null) return false;
                    int val = string.Equals(cond.Field, "trust", StringComparison.Ordinal) ? edge.Trust : edge.Closeness;
                    return val >= cond.Value;

                case "atLocation":
                    return state.Presentation != null &&
                           string.Equals(state.Presentation.LocationId, cond.LocationId, StringComparison.Ordinal);

                default:
                    return false;
            }
        }

        public static string FormatText(GameState state, string template, Dictionary<string, string> actorBindings)
        {
            if (string.IsNullOrEmpty(template)) return string.Empty;
            string result = template.Replace("{{player.name}}", state.Player.Name ?? "Bạn");
            if (actorBindings != null)
            {
                foreach (KeyValuePair<string, string> kv in actorBindings)
                {
                    NpcState npc = state.FindNpc(kv.Value);
                    string npcName = npc != null ? npc.Name : kv.Value;
                    string npcOcc = npc != null ? (npc.Occupation ?? string.Empty) : string.Empty;
                    result = result.Replace("{{" + kv.Key + ".name}}", npcName);
                    result = result.Replace("{{" + kv.Key + ".occupation}}", npcOcc);
                }
            }
            return result;
        }
    }
}
