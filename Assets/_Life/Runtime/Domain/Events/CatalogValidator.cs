using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Life.Domain.Model;

namespace Life.Domain.Events
{
    public sealed class CatalogValidationError
    {
        public string Scope;
        public string Code;
        public string Message;

        public CatalogValidationError(string scope, string code, string message)
        {
            Scope = scope;
            Code = code;
            Message = message;
        }

        public override string ToString()
        {
            return "[" + Code + "] " + Scope + ": " + Message;
        }
    }

    public sealed class CatalogValidationResult
    {
        public List<CatalogValidationError> Errors;

        public CatalogValidationResult()
        {
            Errors = new List<CatalogValidationError>();
        }

        public bool IsValid { get { return Errors.Count == 0; } }

        public void AddError(string scope, string code, string message)
        {
            Errors.Add(new CatalogValidationError(scope, code, message));
        }
    }

    /// <summary>
    /// Strict data-driven catalog validator matching GDD Section 6.1 requirements.
    /// </summary>
    public static class CatalogValidator
    {
        private static readonly HashSet<string> SupportedConditionTypes = new HashSet<string>(StringComparer.Ordinal)
        {
            "all", "any", "not",
            "statAtLeast", "statAtMost",
            "hasActor", "hasFlag", "notHasFlag",
            "hasMemory", "cashAtLeast",
            "ageAtLeast", "ageAtMost",
            "relationshipAtLeast", "atLocation"
        };

        private static readonly HashSet<string> SupportedEffectTypes = new HashSet<string>(StringComparer.Ordinal)
        {
            "statDelta", "moneyDelta", "relationshipDelta",
            "addMemory", "addFlag", "scheduleEffect",
            "unlockOpportunity", "educationTransition",
            "careerTransition", "journalEntry", "grantAchievement"
        };

        private static readonly HashSet<string> SupportedPriorities = new HashSet<string>(StringComparer.Ordinal)
        {
            "mandatory", "high", "normal", "fallback"
        };

        private static readonly Regex PlaceholderRegex = new Regex(@"\{\{([a-zA-Z0-9_]+)\.([a-zA-Z0-9_]+)\}\}", RegexOptions.Compiled);

        public static CatalogValidationResult Validate(GameCatalog catalog)
        {
            CatalogValidationResult res = new CatalogValidationResult();
            if (catalog == null)
            {
                res.AddError("catalog", "NULL_CATALOG", "Catalog object is null.");
                return res;
            }

            if (string.IsNullOrEmpty(catalog.CatalogVersion))
            {
                res.AddError("catalog", "MISSING_VERSION", "catalogVersion is required.");
            }
            if (catalog.SchemaVersion != 1)
            {
                res.AddError("catalog", "UNSUPPORTED_SCHEMA", "Unsupported schemaVersion: " + catalog.SchemaVersion);
            }

            // Locations
            HashSet<string> locationIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < catalog.Locations.Count; i++)
            {
                LocationBlueprint loc = catalog.Locations[i];
                string scope = "location[" + i + "]";
                if (loc == null || string.IsNullOrEmpty(loc.Id))
                {
                    res.AddError(scope, "MISSING_ID", "Location id is required.");
                    continue;
                }
                if (!locationIds.Add(loc.Id))
                {
                    res.AddError("location:" + loc.Id, "DUPLICATE_ID", "Duplicate location id.");
                }
                if (string.IsNullOrEmpty(loc.DisplayName))
                {
                    res.AddError("location:" + loc.Id, "MISSING_NAME", "Location displayName is required.");
                }
                if (loc.GridX < 0 || loc.GridX >= 40 || loc.GridY < 0 || loc.GridY >= 40)
                {
                    res.AddError("location:" + loc.Id, "OUT_OF_BOUNDS", "Location grid coordinates out of 40x40 bounds.");
                }
            }

            // NPCs
            HashSet<string> npcIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < catalog.Npcs.Count; i++)
            {
                NpcBlueprint npc = catalog.Npcs[i];
                string scope = "npc[" + i + "]";
                if (npc == null || string.IsNullOrEmpty(npc.Id))
                {
                    res.AddError(scope, "MISSING_ID", "NPC id is required.");
                    continue;
                }
                if (!npcIds.Add(npc.Id))
                {
                    res.AddError("npc:" + npc.Id, "DUPLICATE_ID", "Duplicate NPC id.");
                }
                if (string.IsNullOrEmpty(npc.Name))
                {
                    res.AddError("npc:" + npc.Id, "MISSING_NAME", "NPC name is required.");
                }
                if (npc.InitialAgeYears < 0 || npc.InitialAgeYears > 100)
                {
                    res.AddError("npc:" + npc.Id, "INVALID_AGE", "NPC initialAgeYears out of range [0,100].");
                }
                if (!string.IsNullOrEmpty(npc.HomeLocationId) && locationIds.Count > 0 && !locationIds.Contains(npc.HomeLocationId))
                {
                    res.AddError("npc:" + npc.Id, "UNKNOWN_LOCATION", "NPC homeLocationId not found: " + npc.HomeLocationId);
                }
            }

            // Activities
            HashSet<string> activityIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < catalog.Activities.Count; i++)
            {
                ActivityTemplate act = catalog.Activities[i];
                string scope = "activity[" + i + "]";
                if (act == null || string.IsNullOrEmpty(act.Id))
                {
                    res.AddError(scope, "MISSING_ID", "Activity id is required.");
                    continue;
                }
                scope = "activity:" + act.Id;
                if (!activityIds.Add(act.Id))
                {
                    res.AddError(scope, "DUPLICATE_ID", "Duplicate activity id.");
                }
                if (string.IsNullOrEmpty(act.Label))
                {
                    res.AddError(scope, "MISSING_LABEL", "Activity label is required.");
                }
                if (act.ApCost < 0 || act.ApCost > 3)
                {
                    res.AddError(scope, "INVALID_AP_COST", "Activity apCost must be in [0, 3].");
                }
                if (act.CashCostVnd < 0)
                {
                    res.AddError(scope, "INVALID_CASH_COST", "Activity cashCostVnd cannot be negative.");
                }
                if (act.MinAge < 0 || act.MaxAge < act.MinAge || act.MaxAge > 120)
                {
                    res.AddError(scope, "INVALID_AGE_RANGE", "Activity age range is invalid.");
                }
                if (!string.IsNullOrEmpty(act.LocationId) && locationIds.Count > 0 && !locationIds.Contains(act.LocationId))
                {
                    res.AddError(scope, "UNKNOWN_LOCATION", "Activity locationId not found: " + act.LocationId);
                }
                if (!string.IsNullOrEmpty(act.TargetNpcId) && !npcIds.Contains(act.TargetNpcId))
                {
                    res.AddError(scope, "UNKNOWN_NPC", "Activity targetNpcId not found: " + act.TargetNpcId);
                }

                HashSet<string> actSlots = new HashSet<string>(StringComparer.Ordinal);
                if (!string.IsNullOrEmpty(act.TargetNpcId)) actSlots.Add("target");
                if (act.Conditions != null)
                {
                    ValidateCondition(scope + ".conditions", act.Conditions, actSlots, res, 0);
                }
                for (int e = 0; e < act.Effects.Count; e++)
                {
                    ValidateEffect(scope + ".effects[" + e + "]", act.Effects[e], actSlots, res, 0);
                }
            }

            // Events
            HashSet<string> eventIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < catalog.Events.Count; i++)
            {
                EventTemplate ev = catalog.Events[i];
                string scope = "event[" + i + "]";
                if (ev == null || string.IsNullOrEmpty(ev.Id))
                {
                    res.AddError(scope, "MISSING_ID", "Event template id is required.");
                    continue;
                }
                scope = "event:" + ev.Id;
                if (!eventIds.Add(ev.Id))
                {
                    res.AddError(scope, "DUPLICATE_ID", "Duplicate event template id.");
                }
                if (ev.SchemaVersion != 1)
                {
                    res.AddError(scope, "UNSUPPORTED_SCHEMA", "Event schemaVersion must be 1.");
                }
                if (string.IsNullOrEmpty(ev.Category))
                {
                    res.AddError(scope, "MISSING_CATEGORY", "Event category is required.");
                }
                if (ev.MinAge < 0 || ev.MaxAge < ev.MinAge || ev.MaxAge > 120)
                {
                    res.AddError(scope, "INVALID_AGE_RANGE", "Invalid minAge/maxAge (" + ev.MinAge + ".." + ev.MaxAge + ").");
                }
                if (ev.BaseWeight < 0 || ev.BaseWeight > 1000)
                {
                    res.AddError(scope, "INVALID_WEIGHT", "baseWeight must be in [0, 1000].");
                }
                if (ev.CooldownTicks < 0)
                {
                    res.AddError(scope, "NEGATIVE_COOLDOWN", "cooldownTicks cannot be negative.");
                }
                if (ev.MaxOccurrences < 0)
                {
                    res.AddError(scope, "INVALID_MAX_OCCURRENCES", "maxOccurrences cannot be negative.");
                }
                if (string.IsNullOrEmpty(ev.Priority) || !SupportedPriorities.Contains(ev.Priority))
                {
                    res.AddError(scope, "INVALID_PRIORITY", "Unsupported priority: " + ev.Priority);
                }
                if (string.IsNullOrEmpty(ev.Title))
                {
                    res.AddError(scope, "MISSING_TITLE", "Event title is required.");
                }
                if (string.IsNullOrEmpty(ev.Description))
                {
                    res.AddError(scope, "MISSING_DESCRIPTION", "Event description is required.");
                }

                // Actor slots
                HashSet<string> declaredSlots = new HashSet<string>(StringComparer.Ordinal);
                for (int a = 0; a < ev.Actors.Count; a++)
                {
                    ActorSlotDefinition slot = ev.Actors[a];
                    if (slot == null || string.IsNullOrEmpty(slot.Slot))
                    {
                        res.AddError(scope + ".actors[" + a + "]", "MISSING_SLOT", "Actor slot name is required.");
                    }
                    else if (!declaredSlots.Add(slot.Slot))
                    {
                        res.AddError(scope + ".actors[" + a + "]", "DUPLICATE_SLOT", "Duplicate actor slot: " + slot.Slot);
                    }
                }

                // Placeholder verification in title & description
                ValidatePlaceholders(scope + ".title", ev.Title, declaredSlots, res);
                ValidatePlaceholders(scope + ".description", ev.Description, declaredSlots, res);

                if (ev.Conditions != null)
                {
                    ValidateCondition(scope + ".conditions", ev.Conditions, declaredSlots, res, 0);
                }

                if (ev.Choices == null || ev.Choices.Count == 0)
                {
                    res.AddError(scope, "NO_CHOICES", "Event must have at least one choice.");
                }
                else
                {
                    HashSet<string> choiceIds = new HashSet<string>(StringComparer.Ordinal);
                    bool hasUnconditionalChoice = false;
                    for (int c = 0; c < ev.Choices.Count; c++)
                    {
                        EventChoiceDefinition ch = ev.Choices[c];
                        string cScope = scope + ".choices[" + c + "]";
                        if (ch == null || string.IsNullOrEmpty(ch.Id))
                        {
                            res.AddError(cScope, "MISSING_CHOICE_ID", "Choice id is required.");
                            continue;
                        }
                        if (!choiceIds.Add(ch.Id))
                        {
                            res.AddError(cScope, "DUPLICATE_CHOICE_ID", "Duplicate choice id: " + ch.Id);
                        }
                        if (string.IsNullOrEmpty(ch.Label))
                        {
                            res.AddError(cScope, "MISSING_CHOICE_LABEL", "Choice label is required.");
                        }
                        ValidatePlaceholders(cScope + ".label", ch.Label, declaredSlots, res);
                        if (ch.Requires == null)
                        {
                            hasUnconditionalChoice = true;
                        }
                        else
                        {
                            ValidateCondition(cScope + ".requires", ch.Requires, declaredSlots, res, 0);
                        }
                        for (int e = 0; e < ch.Effects.Count; e++)
                        {
                            ValidateEffect(cScope + ".effects[" + e + "]", ch.Effects[e], declaredSlots, res, 0);
                        }
                    }

                    if (!hasUnconditionalChoice)
                    {
                        res.AddError(scope, "NO_GUARANTEED_CHOICE", "Event must include at least one unconditional choice to prevent deadlock.");
                    }
                }
            }

            return res;
        }

        private static void ValidatePlaceholders(string scope, string text, HashSet<string> declaredSlots, CatalogValidationResult res)
        {
            if (string.IsNullOrEmpty(text)) return;
            MatchCollection matches = PlaceholderRegex.Matches(text);
            for (int i = 0; i < matches.Count; i++)
            {
                string slot = matches[i].Groups[1].Value;
                if (!string.Equals(slot, "player", StringComparison.Ordinal) && !declaredSlots.Contains(slot))
                {
                    res.AddError(scope, "UNDECLARED_PLACEHOLDER", "Placeholder references undeclared actor slot: " + slot);
                }
            }
        }

        private static void ValidateCondition(string scope, ConditionDefinition cond, HashSet<string> declaredSlots, CatalogValidationResult res, int depth)
        {
            if (depth > 8)
            {
                res.AddError(scope, "CONDITION_TOO_DEEP", "Condition nesting exceeds max depth 8.");
                return;
            }
            if (cond == null || string.IsNullOrEmpty(cond.Type))
            {
                res.AddError(scope, "MISSING_CONDITION_TYPE", "Condition type is required.");
                return;
            }
            if (!SupportedConditionTypes.Contains(cond.Type))
            {
                res.AddError(scope, "UNSUPPORTED_CONDITION_TYPE", "Unsupported condition type: " + cond.Type);
                return;
            }

            if (cond.Type == "all" || cond.Type == "any")
            {
                if (cond.Children == null || cond.Children.Count == 0)
                {
                    res.AddError(scope, "EMPTY_COMPOSITE", cond.Type + " condition must have children.");
                }
                else
                {
                    for (int i = 0; i < cond.Children.Count; i++)
                    {
                        ValidateCondition(scope + "." + cond.Type + "[" + i + "]", cond.Children[i], declaredSlots, res, depth + 1);
                    }
                }
            }
            else if (cond.Type == "not")
            {
                if (cond.Children == null || cond.Children.Count != 1)
                {
                    res.AddError(scope, "INVALID_NOT", "not condition must have exactly 1 child.");
                }
                else
                {
                    ValidateCondition(scope + ".not[0]", cond.Children[0], declaredSlots, res, depth + 1);
                }
            }
            else if (cond.Type == "statAtLeast" || cond.Type == "statAtMost")
            {
                if (!StatNames.IsValid(cond.Stat))
                {
                    res.AddError(scope, "INVALID_STAT", "Unknown stat in condition: " + cond.Stat);
                }
                if (cond.Value < 0 || cond.Value > 100)
                {
                    res.AddError(scope, "OUT_OF_BOUNDS", "Stat threshold must be in [0, 100].");
                }
            }
            else if (cond.Type == "hasActor")
            {
                if (string.IsNullOrEmpty(cond.Slot) || !declaredSlots.Contains(cond.Slot))
                {
                    res.AddError(scope, "UNDECLARED_ACTOR_SLOT", "hasActor references undeclared slot: " + cond.Slot);
                }
            }
            else if (cond.Type == "relationshipAtLeast")
            {
                if (string.IsNullOrEmpty(cond.Slot) || !declaredSlots.Contains(cond.Slot))
                {
                    res.AddError(scope, "UNDECLARED_ACTOR_SLOT", "relationshipAtLeast references undeclared slot: " + cond.Slot);
                }
                if (cond.Field != "trust" && cond.Field != "closeness")
                {
                    res.AddError(scope, "INVALID_REL_FIELD", "relationshipAtLeast field must be trust or closeness.");
                }
            }
            else if (cond.Type == "hasFlag" || cond.Type == "notHasFlag" || cond.Type == "hasMemory")
            {
                if (string.IsNullOrEmpty(cond.Key))
                {
                    res.AddError(scope, "MISSING_KEY", cond.Type + " requires key.");
                }
            }
        }

        private static void ValidateEffect(string scope, EffectDefinition eff, HashSet<string> declaredSlots, CatalogValidationResult res, int depth)
        {
            if (depth > 3)
            {
                res.AddError(scope, "EFFECT_TOO_DEEP", "Nested scheduleEffect exceeds max recursion depth 3.");
                return;
            }
            if (eff == null || string.IsNullOrEmpty(eff.Type))
            {
                res.AddError(scope, "MISSING_EFFECT_TYPE", "Effect type is required.");
                return;
            }
            if (!SupportedEffectTypes.Contains(eff.Type))
            {
                res.AddError(scope, "UNSUPPORTED_EFFECT_TYPE", "Unsupported effect type: " + eff.Type);
                return;
            }

            switch (eff.Type)
            {
                case "statDelta":
                    if (!StatNames.IsValid(eff.Stat))
                    {
                        res.AddError(scope, "INVALID_STAT", "Unknown stat: " + eff.Stat);
                    }
                    if (eff.Delta < -100 || eff.Delta > 100)
                    {
                        res.AddError(scope, "OUT_OF_BOUNDS", "statDelta must be within [-100, 100].");
                    }
                    break;
                case "moneyDelta":
                    if (eff.AmountVnd < -10000000000L || eff.AmountVnd > 10000000000L)
                    {
                        res.AddError(scope, "OUT_OF_BOUNDS", "moneyDelta amount out of safe range.");
                    }
                    break;
                case "relationshipDelta":
                    if (string.IsNullOrEmpty(eff.Target) || !declaredSlots.Contains(eff.Target))
                    {
                        res.AddError(scope, "UNDECLARED_ACTOR_SLOT", "relationshipDelta target slot undeclared: " + eff.Target);
                    }
                    if (eff.Field != "trust" && eff.Field != "closeness")
                    {
                        res.AddError(scope, "INVALID_REL_FIELD", "relationshipDelta field must be trust or closeness.");
                    }
                    if (eff.Delta < -100 || eff.Delta > 100)
                    {
                        res.AddError(scope, "OUT_OF_BOUNDS", "relationshipDelta out of [-100, 100].");
                    }
                    break;
                case "addMemory":
                    if (!string.IsNullOrEmpty(eff.Target) && !declaredSlots.Contains(eff.Target))
                    {
                        res.AddError(scope, "UNDECLARED_ACTOR_SLOT", "addMemory target slot undeclared: " + eff.Target);
                    }
                    if (string.IsNullOrEmpty(eff.Tag))
                    {
                        res.AddError(scope, "MISSING_TAG", "addMemory requires tag.");
                    }
                    break;
                case "addFlag":
                case "grantAchievement":
                case "educationTransition":
                case "careerTransition":
                case "unlockOpportunity":
                    if (string.IsNullOrEmpty(eff.Key))
                    {
                        res.AddError(scope, "MISSING_KEY", eff.Type + " requires key.");
                    }
                    break;
                case "journalEntry":
                    if (string.IsNullOrEmpty(eff.Text))
                    {
                        res.AddError(scope, "MISSING_TEXT", "journalEntry requires text.");
                    }
                    break;
                case "scheduleEffect":
                    if (eff.DelayTicks <= 0 || eff.DelayTicks > 120)
                    {
                        res.AddError(scope, "INVALID_DELAY", "scheduleEffect delayTicks must be in [1, 120].");
                    }
                    if (eff.NestedEffect == null)
                    {
                        res.AddError(scope, "MISSING_NESTED_EFFECT", "scheduleEffect requires nested effect.");
                    }
                    else
                    {
                        ValidateEffect(scope + ".effect", eff.NestedEffect, declaredSlots, res, depth + 1);
                    }
                    break;
            }
        }
    }
}
