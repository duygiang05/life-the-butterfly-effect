using System.Collections.Generic;

namespace Life.Domain.Events
{
    public sealed class ActorSlotDefinition
    {
        public string Slot;
        public string Relationship; // e.g., friend, mentor, family, any
        public string Role;         // optional specific role
    }

    public sealed class ConditionDefinition
    {
        public string Type; // all, any, not, statAtLeast, statAtMost, hasActor, hasFlag, notHasFlag, hasMemory, cashAtLeast, ageAtLeast, ageAtMost, relationshipAtLeast, atLocation
        public string Stat;
        public string Slot;
        public string Key;
        public string Field;
        public string LocationId;
        public long Value;
        public List<ConditionDefinition> Children;

        public ConditionDefinition()
        {
            Children = new List<ConditionDefinition>();
        }
    }

    public sealed class EffectDefinition
    {
        public string Type; // statDelta, moneyDelta, relationshipDelta, addMemory, addFlag, scheduleEffect, unlockOpportunity, educationTransition, careerTransition, journalEntry, grantAchievement
        public string Stat;
        public string Target; // actor slot
        public string Field;  // closeness, trust
        public string Tag;
        public string Key;
        public string Title;
        public string Text;
        public string Category;
        public int Delta;
        public long AmountVnd;
        public int Valence;
        public int Importance;
        public int DelayTicks;
        public int ExpiryTicks;
        public string RequiredFlag;
        public string RequiredMemoryTag;
        public int MinRelationshipTrust;
        public EffectDefinition NestedEffect;
    }

    public sealed class EventChoiceDefinition
    {
        public string Id;
        public string Label;
        public ConditionDefinition Requires;
        public string UnavailableReason;
        public List<EffectDefinition> Effects;

        public EventChoiceDefinition()
        {
            Effects = new List<EffectDefinition>();
        }
    }

    public sealed class EventTemplate
    {
        public string Id;
        public int SchemaVersion;
        public string Category;
        public int MinAge;
        public int MaxAge;
        public int BaseWeight;
        public int CooldownTicks;
        public int MaxOccurrences;
        public string Priority; // mandatory, high, normal, fallback
        public bool IsMandatory;
        public List<ActorSlotDefinition> Actors;
        public ConditionDefinition Conditions;
        public string Title;
        public string Description;
        public List<EventChoiceDefinition> Choices;
        public List<string> Tags;

        public EventTemplate()
        {
            SchemaVersion = 1;
            Priority = "normal";
            Actors = new List<ActorSlotDefinition>();
            Choices = new List<EventChoiceDefinition>();
            Tags = new List<string>();
        }
    }

    public sealed class ActivityTemplate
    {
        public string Id;
        public string Label;
        public string Description;
        public string LocationId;
        public int ApCost;
        public long CashCostVnd;
        public int MinAge;
        public int MaxAge;
        public string TargetNpcId; // optional
        public ConditionDefinition Conditions;
        public List<EffectDefinition> Effects;
        public string TriggerEventTag;

        public ActivityTemplate()
        {
            Effects = new List<EffectDefinition>();
        }
    }

    public sealed class NpcBlueprint
    {
        public string Id;
        public string Name;
        public string Role;
        public string RelationshipType;
        public int InitialAgeYears;
        public int InitialCloseness;
        public int InitialTrust;
        public string HomeLocationId;
        public string Occupation;
        public string InitialGoal;
        public int Knowledge;
        public int CareerSkill;
        public int Social;
        public int Curiosity;
        public int Persistence;
        public int BaseIndex;
        public int HairIndex;
        public int OutfitIndex;
    }

    public sealed class LocationBlueprint
    {
        public string Id;
        public string DisplayName;
        public string Description;
        public string SceneId;
        public int GridX;
        public int GridY;
        public int MinAge;
        public bool IsInterior;
    }

    public sealed class GameCatalog
    {
        public string CatalogVersion;
        public int SchemaVersion;
        public List<EventTemplate> Events;
        public List<ActivityTemplate> Activities;
        public List<NpcBlueprint> Npcs;
        public List<LocationBlueprint> Locations;

        public GameCatalog()
        {
            SchemaVersion = 1;
            Events = new List<EventTemplate>();
            Activities = new List<ActivityTemplate>();
            Npcs = new List<NpcBlueprint>();
            Locations = new List<LocationBlueprint>();
        }

        public EventTemplate FindEvent(string templateId)
        {
            for (int i = 0; i < Events.Count; i++)
            {
                if (string.Equals(Events[i].Id, templateId, System.StringComparison.Ordinal))
                {
                    return Events[i];
                }
            }
            return null;
        }

        public ActivityTemplate FindActivity(string activityId)
        {
            for (int i = 0; i < Activities.Count; i++)
            {
                if (string.Equals(Activities[i].Id, activityId, System.StringComparison.Ordinal))
                {
                    return Activities[i];
                }
            }
            return null;
        }

        public LocationBlueprint FindLocation(string locationId)
        {
            for (int i = 0; i < Locations.Count; i++)
            {
                if (string.Equals(Locations[i].Id, locationId, System.StringComparison.Ordinal))
                {
                    return Locations[i];
                }
            }
            return null;
        }
    }
}
