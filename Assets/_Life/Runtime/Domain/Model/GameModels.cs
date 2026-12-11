using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Life.Domain.Simulation;

namespace Life.Domain.Model
{
    public static class StatNames
    {
        public const string Health = "health";
        public const string Mood = "mood";
        public const string Energy = "energy";
        public const string Knowledge = "knowledge";
        public const string CareerSkill = "careerSkill";
        public const string Creativity = "creativity";
        public const string Social = "social";
        public const string Reputation = "reputation";
        public const string Belonging = "belonging";
        public const string Curiosity = "curiosity";
        public const string Persistence = "persistence";
        public const string Openness = "openness";
        public const string Caution = "caution";

        public static readonly string[] All = new string[]
        {
            Health, Mood, Energy,
            Knowledge, CareerSkill, Creativity,
            Social, Reputation, Belonging,
            Curiosity, Persistence, Openness, Caution
        };

        public static bool IsValid(string stat)
        {
            if (string.IsNullOrEmpty(stat)) return false;
            for (int i = 0; i < All.Length; i++)
            {
                if (string.Equals(All[i], stat, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }
    }

    public enum LifeStage
    {
        EarlyChildhood = 0,
        Elementary = 1,
        Teen = 2,
        Discovery = 3,
        Adult = 4,
        Growth = 5,
        LaterLife = 6
    }

    public static class AgeHelper
    {
        public const int QuartersPerYear = 4;
        public const int StartAgeYears = 6;
        public const int StartAgeQuarters = StartAgeYears * QuartersPerYear; // 24
        public const int SummaryAgeYears = 80;
        public const int SummaryAgeQuarters = SummaryAgeYears * QuartersPerYear; // 320

        public static int ToYears(int ageQuarters)
        {
            return ageQuarters / QuartersPerYear;
        }

        public static int ToQuarterOfYear(int tick)
        {
            int mod = tick % QuartersPerYear;
            return (mod < 0 ? mod + QuartersPerYear : mod) + 1;
        }

        public static LifeStage GetStage(int ageQuarters)
        {
            int years = ToYears(ageQuarters);
            if (years <= 5) return LifeStage.EarlyChildhood;
            if (years <= 11) return LifeStage.Elementary;
            if (years <= 17) return LifeStage.Teen;
            if (years <= 25) return LifeStage.Discovery;
            if (years <= 40) return LifeStage.Adult;
            if (years <= 60) return LifeStage.Growth;
            return LifeStage.LaterLife;
        }

        public static string GetStageLabelVi(LifeStage stage)
        {
            switch (stage)
            {
                case LifeStage.EarlyChildhood: return "Tuổi thơ sớm";
                case LifeStage.Elementary: return "Tiểu học";
                case LifeStage.Teen: return "Thiếu niên";
                case LifeStage.Discovery: return "Khám phá";
                case LifeStage.Adult: return "Trưởng thành";
                case LifeStage.Growth: return "Phát triển";
                default: return "Về sau";
            }
        }

        public static int GetDefaultApMax(int ageQuarters)
        {
            return 3;
        }
    }

    public sealed class AppearanceProfile
    {
        public int BaseIndex;
        public int HairIndex;
        public int OutfitIndex;
        public int AccessoryIndex;

        public AppearanceProfile Clone()
        {
            AppearanceProfile c = new AppearanceProfile();
            c.BaseIndex = BaseIndex;
            c.HairIndex = HairIndex;
            c.OutfitIndex = OutfitIndex;
            c.AccessoryIndex = AccessoryIndex;
            return c;
        }
    }

    public sealed class OpportunityRecord
    {
        public string Id;
        public string Title;
        public string Category;
        public int UnlockedTick;
        public int ExpiresTick;
        public string SourceOccurrenceId;

        public OpportunityRecord Clone()
        {
            OpportunityRecord c = new OpportunityRecord();
            c.Id = Id;
            c.Title = Title;
            c.Category = Category;
            c.UnlockedTick = UnlockedTick;
            c.ExpiresTick = ExpiresTick;
            c.SourceOccurrenceId = SourceOccurrenceId;
            return c;
        }
    }

    public sealed class PlayerState
    {
        public string Id;
        public string Name;
        public string Pronoun;
        public string Background;
        public string DifficultyMode;
        public int AgeQuarters;
        public AppearanceProfile Appearance;
        public Dictionary<string, int> Stats;
        public long CashVnd;
        public long AssetValueVnd;
        public long LiabilitiesVnd;
        public int ApCurrent;
        public int ApMax;
        public string EducationStatus;
        public string CareerId;
        public int CareerLevel;
        public long QuarterIncomeVnd;
        public string CurrentGoal;
        public List<string> Flags;
        public List<OpportunityRecord> Opportunities;
        public List<string> Achievements;
        public List<ProjectProgress> Projects;

        public PlayerState()
        {
            Appearance = new AppearanceProfile();
            Stats = new Dictionary<string, int>(StringComparer.Ordinal);
            Flags = new List<string>();
            Opportunities = new List<OpportunityRecord>();
            Achievements = new List<string>();
            Projects = new List<ProjectProgress>();
        }

        public int AgeYears { get { return AgeHelper.ToYears(AgeQuarters); } }
        public long NetWorthVnd { get { return checked(CashVnd + AssetValueVnd - LiabilitiesVnd); } }

        public int GetStat(string stat)
        {
            int val;
            return Stats.TryGetValue(stat, out val) ? val : 0;
        }

        public void SetStatClamped(string stat, int value)
        {
            if (value < 0) value = 0;
            if (value > 100) value = 100;
            Stats[stat] = value;
        }

        public bool HasFlag(string flag)
        {
            return Flags.Contains(flag);
        }

        public void AddFlag(string flag)
        {
            if (!string.IsNullOrEmpty(flag) && !Flags.Contains(flag))
            {
                Flags.Add(flag);
                Flags.Sort(StringComparer.Ordinal);
            }
        }

        public PlayerState Clone()
        {
            PlayerState c = new PlayerState();
            c.Id = Id;
            c.Name = Name;
            c.Pronoun = Pronoun;
            c.Background = Background;
            c.DifficultyMode = DifficultyMode;
            c.AgeQuarters = AgeQuarters;
            c.Appearance = Appearance != null ? Appearance.Clone() : new AppearanceProfile();
            foreach (KeyValuePair<string, int> kv in Stats) c.Stats[kv.Key] = kv.Value;
            c.CashVnd = CashVnd;
            c.AssetValueVnd = AssetValueVnd;
            c.LiabilitiesVnd = LiabilitiesVnd;
            c.ApCurrent = ApCurrent;
            c.ApMax = ApMax;
            c.EducationStatus = EducationStatus;
            c.CareerId = CareerId;
            c.CareerLevel = CareerLevel;
            c.QuarterIncomeVnd = QuarterIncomeVnd;
            c.CurrentGoal = CurrentGoal;
            c.Flags.AddRange(Flags);
            for (int i = 0; i < Opportunities.Count; i++) c.Opportunities.Add(Opportunities[i].Clone());
            c.Achievements.AddRange(Achievements);
            for (int i = 0; i < Projects.Count; i++) c.Projects.Add(Projects[i].Clone());
            return c;
        }

        public ProjectProgress FindProject(string projectId)
        {
            for (int i = 0; i < Projects.Count; i++)
            {
                if (string.Equals(Projects[i].ProjectId, projectId, StringComparison.Ordinal)) return Projects[i];
            }
            return null;
        }
    }

    public sealed class ProjectProgress
    {
        public string ProjectId;
        public int CurrentStep;
        public int TotalSteps;
        public int StartedTick;
        public int CompletedTick;
        public bool IsCompleted;

        public ProjectProgress Clone()
        {
            ProjectProgress c = new ProjectProgress();
            c.ProjectId = ProjectId;
            c.CurrentStep = CurrentStep;
            c.TotalSteps = TotalSteps;
            c.StartedTick = StartedTick;
            c.CompletedTick = CompletedTick;
            c.IsCompleted = IsCompleted;
            return c;
        }
    }

    public sealed class NpcState
    {
        public string Id;
        public string Name;
        public string Role;
        public int AgeQuarters;
        public string HomeLocationId;
        public string CurrentLocationId;
        public string Occupation;
        public string CurrentGoal;
        public int Knowledge;
        public int CareerSkill;
        public int Social;
        public int Energy;
        public int Curiosity;
        public int Persistence;
        public string LastActionId;
        public string LastActionSummary;
        public int LastUpdatedTick;
        public bool IsActive;
        public AppearanceProfile Appearance;

        public NpcState()
        {
            Appearance = new AppearanceProfile();
            IsActive = true;
        }

        public int AgeYears { get { return AgeHelper.ToYears(AgeQuarters); } }

        public NpcState Clone()
        {
            NpcState c = new NpcState();
            c.Id = Id;
            c.Name = Name;
            c.Role = Role;
            c.AgeQuarters = AgeQuarters;
            c.HomeLocationId = HomeLocationId;
            c.CurrentLocationId = CurrentLocationId;
            c.Occupation = Occupation;
            c.CurrentGoal = CurrentGoal;
            c.Knowledge = Knowledge;
            c.CareerSkill = CareerSkill;
            c.Social = Social;
            c.Energy = Energy;
            c.Curiosity = Curiosity;
            c.Persistence = Persistence;
            c.LastActionId = LastActionId;
            c.LastActionSummary = LastActionSummary;
            c.LastUpdatedTick = LastUpdatedTick;
            c.IsActive = IsActive;
            c.Appearance = Appearance != null ? Appearance.Clone() : new AppearanceProfile();
            return c;
        }
    }

    public sealed class RelationshipEdge
    {
        public string SourceId;
        public string TargetId;
        public string RelationshipType;
        public int Closeness;
        public int Trust;
        public int LastInteractionTick;

        public RelationshipEdge Clone()
        {
            RelationshipEdge c = new RelationshipEdge();
            c.SourceId = SourceId;
            c.TargetId = TargetId;
            c.RelationshipType = RelationshipType;
            c.Closeness = Closeness;
            c.Trust = Trust;
            c.LastInteractionTick = LastInteractionTick;
            return c;
        }
    }

    public sealed class MemoryRecord
    {
        public string MemoryId;
        public string ActorId;
        public string OtherActorId;
        public int Tick;
        public string Tag;
        public int Valence;    // -100..100
        public int Importance; // 0..100
        public string SourceOccurrenceId;

        public MemoryRecord Clone()
        {
            MemoryRecord c = new MemoryRecord();
            c.MemoryId = MemoryId;
            c.ActorId = ActorId;
            c.OtherActorId = OtherActorId;
            c.Tick = Tick;
            c.Tag = Tag;
            c.Valence = Valence;
            c.Importance = Importance;
            c.SourceOccurrenceId = SourceOccurrenceId;
            return c;
        }
    }

    public sealed class WorldState
    {
        public int StartYear;
        public int CurrentTick;
        public string RegionName;
        public int CostIndex;
        public Dictionary<string, int> MarketDemand;
        public string ActiveTrendSummary;

        public WorldState()
        {
            StartYear = 2030;
            CostIndex = 100;
            MarketDemand = new Dictionary<string, int>(StringComparer.Ordinal);
        }

        public int CalendarYear { get { return StartYear + (CurrentTick / AgeHelper.QuartersPerYear); } }
        public int QuarterOfYear { get { return AgeHelper.ToQuarterOfYear(CurrentTick); } }

        public WorldState Clone()
        {
            WorldState c = new WorldState();
            c.StartYear = StartYear;
            c.CurrentTick = CurrentTick;
            c.RegionName = RegionName;
            c.CostIndex = CostIndex;
            foreach (KeyValuePair<string, int> kv in MarketDemand) c.MarketDemand[kv.Key] = kv.Value;
            c.ActiveTrendSummary = ActiveTrendSummary;
            return c;
        }
    }

    public sealed class MoneyLedgerEntry
    {
        public string EntryId;
        public string CommandId;
        public int Tick;
        public long AmountVnd;
        public string Reason;
        public string ActorId;
        public long BalanceAfterVnd;

        public MoneyLedgerEntry Clone()
        {
            MoneyLedgerEntry c = new MoneyLedgerEntry();
            c.EntryId = EntryId;
            c.CommandId = CommandId;
            c.Tick = Tick;
            c.AmountVnd = AmountVnd;
            c.Reason = Reason;
            c.ActorId = ActorId;
            c.BalanceAfterVnd = BalanceAfterVnd;
            return c;
        }
    }

    public sealed class EventChoiceSnapshot
    {
        public string Id;
        public string Label;
        public bool IsAvailable;
        public string DisabledReason;

        public EventChoiceSnapshot Clone()
        {
            EventChoiceSnapshot c = new EventChoiceSnapshot();
            c.Id = Id;
            c.Label = Label;
            c.IsAvailable = IsAvailable;
            c.DisabledReason = DisabledReason;
            return c;
        }
    }

    public sealed class EventOccurrence
    {
        public string OccurrenceId;
        public string TemplateId;
        public int TemplateVersion;
        public string Category;
        public int Tick;
        public string Title;
        public string DescriptionSnapshot;
        public Dictionary<string, string> ActorBindings;
        public List<EventChoiceSnapshot> ChoicesSnapshot;
        public string ResolvedChoiceId;
        public string ResolvedChoiceLabel;
        public List<string> CauseIds;
        public List<string> AppliedEffectSummaries;
        public bool IsPending;
        public bool IsMandatory;

        public EventOccurrence()
        {
            ActorBindings = new Dictionary<string, string>(StringComparer.Ordinal);
            ChoicesSnapshot = new List<EventChoiceSnapshot>();
            CauseIds = new List<string>();
            AppliedEffectSummaries = new List<string>();
        }

        public EventOccurrence Clone()
        {
            EventOccurrence c = new EventOccurrence();
            c.OccurrenceId = OccurrenceId;
            c.TemplateId = TemplateId;
            c.TemplateVersion = TemplateVersion;
            c.Category = Category;
            c.Tick = Tick;
            c.Title = Title;
            c.DescriptionSnapshot = DescriptionSnapshot;
            foreach (KeyValuePair<string, string> kv in ActorBindings) c.ActorBindings[kv.Key] = kv.Value;
            for (int i = 0; i < ChoicesSnapshot.Count; i++) c.ChoicesSnapshot.Add(ChoicesSnapshot[i].Clone());
            c.ResolvedChoiceId = ResolvedChoiceId;
            c.ResolvedChoiceLabel = ResolvedChoiceLabel;
            c.CauseIds.AddRange(CauseIds);
            c.AppliedEffectSummaries.AddRange(AppliedEffectSummaries);
            c.IsPending = IsPending;
            c.IsMandatory = IsMandatory;
            return c;
        }
    }

    public sealed class CausalEdge
    {
        public string ChildOccurrenceId;
        public string ParentOccurrenceId;
        public string Reason;

        public CausalEdge Clone()
        {
            CausalEdge c = new CausalEdge();
            c.ChildOccurrenceId = ChildOccurrenceId;
            c.ParentOccurrenceId = ParentOccurrenceId;
            c.Reason = Reason;
            return c;
        }
    }

    public sealed class ScheduledEffect
    {
        public string EffectId;
        public string SourceOccurrenceId;
        public int DueTick;
        public int ExpiresTick;
        public string Status; // pending, applied, skipped, expired
        public string EffectType;
        public string Stat;
        public string TargetSlot;
        public string Field;
        public string Key;
        public string Text;
        public long LongValue;
        public int IntValue;
        public string RequiredFlag;
        public string RequiredMemoryTag;
        public string RequiredActorSlot;
        public int MinRelationshipTrust;
        public Dictionary<string, string> ActorBindings;
        public string SkipReason;

        public ScheduledEffect()
        {
            Status = "pending";
            ActorBindings = new Dictionary<string, string>(StringComparer.Ordinal);
        }

        public ScheduledEffect Clone()
        {
            ScheduledEffect c = new ScheduledEffect();
            c.EffectId = EffectId;
            c.SourceOccurrenceId = SourceOccurrenceId;
            c.DueTick = DueTick;
            c.ExpiresTick = ExpiresTick;
            c.Status = Status;
            c.EffectType = EffectType;
            c.Stat = Stat;
            c.TargetSlot = TargetSlot;
            c.Field = Field;
            c.Key = Key;
            c.Text = Text;
            c.LongValue = LongValue;
            c.IntValue = IntValue;
            c.RequiredFlag = RequiredFlag;
            c.RequiredMemoryTag = RequiredMemoryTag;
            c.RequiredActorSlot = RequiredActorSlot;
            c.MinRelationshipTrust = MinRelationshipTrust;
            foreach (KeyValuePair<string, string> kv in ActorBindings) c.ActorBindings[kv.Key] = kv.Value;
            c.SkipReason = SkipReason;
            return c;
        }
    }

    public sealed class JournalEntry
    {
        public string EntryId;
        public int Tick;
        public int AgeYears;
        public int Quarter;
        public string Category;
        public string Title;
        public string Summary;
        public string SourceOccurrenceId;
        public List<string> CauseIds;

        public JournalEntry()
        {
            CauseIds = new List<string>();
        }

        public JournalEntry Clone()
        {
            JournalEntry c = new JournalEntry();
            c.EntryId = EntryId;
            c.Tick = Tick;
            c.AgeYears = AgeYears;
            c.Quarter = Quarter;
            c.Category = Category;
            c.Title = Title;
            c.Summary = Summary;
            c.SourceOccurrenceId = SourceOccurrenceId;
            c.CauseIds.AddRange(CauseIds);
            return c;
        }
    }

    public sealed class PresentationState
    {
        public string LocationId;
        public string SpawnId;
        public int GridX;
        public int GridY;
        public int Version;

        public PresentationState()
        {
            LocationId = "neighborhood";
            SpawnId = "home_door";
            GridX = 8;
            GridY = 20;
            Version = 1;
        }

        public PresentationState Clone()
        {
            PresentationState c = new PresentationState();
            c.LocationId = LocationId;
            c.SpawnId = SpawnId;
            c.GridX = GridX;
            c.GridY = GridY;
            c.Version = Version;
            return c;
        }
    }

    public sealed class GameState
    {
        public const int CurrentSchemaVersion = 2;
        public const string CurrentRulesetVersion = "life-offline-v1";

        public string SaveId;
        public string DisplayName;
        public string Mode;
        public int SchemaVersion;
        public string RulesetVersion;
        public string CatalogVersion;
        public string RngVersion;
        public string ParentSaveId;
        public long Revision;
        public ulong Seed;
        public int NextSequenceId;
        public DeterministicRngSet RngStreams;
        public PlayerState Player;
        public WorldState World;
        public List<NpcState> Npcs;
        public List<RelationshipEdge> Relationships;
        public List<MemoryRecord> Memories;
        public List<EventOccurrence> Occurrences;
        public List<CausalEdge> CausalEdges;
        public List<ScheduledEffect> ScheduledEffects;
        public List<MoneyLedgerEntry> MoneyLedger;
        public List<JournalEntry> Journal;
        public Dictionary<string, int> TemplateLastTick;
        public Dictionary<string, int> TemplateOccurrenceCounts;
        public PresentationState Presentation;
        public bool IsLifeCompleted;
        public string CreatedAtUtc;
        public string UpdatedAtUtc;

        public GameState()
        {
            Mode = "solo";
            SchemaVersion = CurrentSchemaVersion;
            RulesetVersion = CurrentRulesetVersion;
            RngVersion = Pcg32Rng.AlgorithmVersion;
            RngStreams = new DeterministicRngSet();
            Player = new PlayerState();
            World = new WorldState();
            Npcs = new List<NpcState>();
            Relationships = new List<RelationshipEdge>();
            Memories = new List<MemoryRecord>();
            Occurrences = new List<EventOccurrence>();
            CausalEdges = new List<CausalEdge>();
            ScheduledEffects = new List<ScheduledEffect>();
            MoneyLedger = new List<MoneyLedgerEntry>();
            Journal = new List<JournalEntry>();
            TemplateLastTick = new Dictionary<string, int>(StringComparer.Ordinal);
            TemplateOccurrenceCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            Presentation = new PresentationState();
        }

        public string AllocateId(string prefix)
        {
            NextSequenceId++;
            return prefix + "-" + NextSequenceId.ToString("D6", CultureInfo.InvariantCulture);
        }

        public EventOccurrence GetPendingOccurrence()
        {
            for (int i = 0; i < Occurrences.Count; i++)
            {
                if (Occurrences[i].IsPending) return Occurrences[i];
            }
            return null;
        }

        public NpcState FindNpc(string npcId)
        {
            for (int i = 0; i < Npcs.Count; i++)
            {
                if (string.Equals(Npcs[i].Id, npcId, StringComparison.Ordinal)) return Npcs[i];
            }
            return null;
        }

        public RelationshipEdge FindRelationship(string sourceId, string targetId)
        {
            for (int i = 0; i < Relationships.Count; i++)
            {
                if (string.Equals(Relationships[i].SourceId, sourceId, StringComparison.Ordinal) &&
                    string.Equals(Relationships[i].TargetId, targetId, StringComparison.Ordinal))
                {
                    return Relationships[i];
                }
            }
            return null;
        }

        public GameState Clone()
        {
            GameState c = new GameState();
            c.SaveId = SaveId;
            c.DisplayName = DisplayName;
            c.Mode = Mode;
            c.SchemaVersion = SchemaVersion;
            c.RulesetVersion = RulesetVersion;
            c.CatalogVersion = CatalogVersion;
            c.RngVersion = RngVersion;
            c.ParentSaveId = ParentSaveId;
            c.Revision = Revision;
            c.Seed = Seed;
            c.NextSequenceId = NextSequenceId;
            c.RngStreams = RngStreams != null ? RngStreams.Clone() : new DeterministicRngSet();
            c.Player = Player != null ? Player.Clone() : new PlayerState();
            c.World = World != null ? World.Clone() : new WorldState();
            for (int i = 0; i < Npcs.Count; i++) c.Npcs.Add(Npcs[i].Clone());
            for (int i = 0; i < Relationships.Count; i++) c.Relationships.Add(Relationships[i].Clone());
            for (int i = 0; i < Memories.Count; i++) c.Memories.Add(Memories[i].Clone());
            for (int i = 0; i < Occurrences.Count; i++) c.Occurrences.Add(Occurrences[i].Clone());
            for (int i = 0; i < CausalEdges.Count; i++) c.CausalEdges.Add(CausalEdges[i].Clone());
            for (int i = 0; i < ScheduledEffects.Count; i++) c.ScheduledEffects.Add(ScheduledEffects[i].Clone());
            for (int i = 0; i < MoneyLedger.Count; i++) c.MoneyLedger.Add(MoneyLedger[i].Clone());
            for (int i = 0; i < Journal.Count; i++) c.Journal.Add(Journal[i].Clone());
            foreach (KeyValuePair<string, int> kv in TemplateLastTick) c.TemplateLastTick[kv.Key] = kv.Value;
            foreach (KeyValuePair<string, int> kv in TemplateOccurrenceCounts) c.TemplateOccurrenceCounts[kv.Key] = kv.Value;
            c.Presentation = Presentation != null ? Presentation.Clone() : new PresentationState();
            c.IsLifeCompleted = IsLifeCompleted;
            c.CreatedAtUtc = CreatedAtUtc;
            c.UpdatedAtUtc = UpdatedAtUtc;
            return c;
        }

        /// <summary>
        /// Deterministic SHA-256 hash of canonical simulation state (excludes wall-clock timestamps and presentation position).
        /// </summary>
        public string ComputeCanonicalHash()
        {
            StringBuilder sb = new StringBuilder(2048);
            sb.Append("v=").Append(SchemaVersion).Append('|').Append(RulesetVersion).Append('|').Append(CatalogVersion).Append('|').Append(RngVersion).Append('\n');
            sb.Append("seed=").Append(Seed).Append("|rev=").Append(Revision).Append("|seq=").Append(NextSequenceId).Append("|done=").Append(IsLifeCompleted).Append('\n');
            sb.Append("rng=").Append(RngStreams.World.State).Append(',').Append(RngStreams.World.Inc).Append(';')
              .Append(RngStreams.Npc.State).Append(',').Append(RngStreams.Npc.Inc).Append(';')
              .Append(RngStreams.Event.State).Append(',').Append(RngStreams.Event.Inc).Append(';')
              .Append(RngStreams.Cosmetic.State).Append(',').Append(RngStreams.Cosmetic.Inc).Append('\n');

            sb.Append("player=").Append(Player.Id).Append('|').Append(Player.Name).Append('|').Append(Player.AgeQuarters)
              .Append('|').Append(Player.CashVnd).Append('|').Append(Player.ApCurrent).Append('/').Append(Player.ApMax)
              .Append('|').Append(Player.EducationStatus).Append('|').Append(Player.CareerId).Append('|').Append(Player.CareerLevel)
              .Append('|').Append(Player.CurrentGoal).Append('\n');

            for (int i = 0; i < StatNames.All.Length; i++)
            {
                string st = StatNames.All[i];
                sb.Append("st:").Append(st).Append('=').Append(Player.GetStat(st)).Append(';');
            }
            sb.Append('\n');

            List<string> sortedFlags = new List<string>(Player.Flags);
            sortedFlags.Sort(StringComparer.Ordinal);
            sb.Append("flags=").Append(string.Join(",", sortedFlags.ToArray())).Append('\n');

            for (int i = 0; i < Player.Projects.Count; i++)
            {
                ProjectProgress pr = Player.Projects[i];
                sb.Append("prj=").Append(pr.ProjectId).Append('|').Append(pr.CurrentStep).Append('/').Append(pr.TotalSteps).Append('|').Append(pr.IsCompleted).Append('\n');
            }

            sb.Append("world=").Append(World.CurrentTick).Append('|').Append(World.CostIndex);
            List<string> markets = new List<string>(World.MarketDemand.Keys);
            markets.Sort(StringComparer.Ordinal);
            for (int i = 0; i < markets.Count; i++)
            {
                sb.Append('|').Append(markets[i]).Append('=').Append(World.MarketDemand[markets[i]]);
            }
            sb.Append('\n');

            List<NpcState> sortedNpcs = new List<NpcState>(Npcs);
            sortedNpcs.Sort(delegate(NpcState a, NpcState b) { return string.CompareOrdinal(a.Id, b.Id); });
            for (int i = 0; i < sortedNpcs.Count; i++)
            {
                NpcState n = sortedNpcs[i];
                sb.Append("npc=").Append(n.Id).Append('|').Append(n.AgeQuarters).Append('|').Append(n.CurrentLocationId)
                  .Append('|').Append(n.Occupation).Append('|').Append(n.CurrentGoal).Append('|')
                  .Append(n.Knowledge).Append(',').Append(n.CareerSkill).Append(',').Append(n.Social).Append(',')
                  .Append(n.Energy).Append('|').Append(n.LastActionId).Append('\n');
            }

            List<RelationshipEdge> sortedRels = new List<RelationshipEdge>(Relationships);
            sortedRels.Sort(delegate(RelationshipEdge a, RelationshipEdge b)
            {
                int cmp = string.CompareOrdinal(a.SourceId, b.SourceId);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.TargetId, b.TargetId);
            });
            for (int i = 0; i < sortedRels.Count; i++)
            {
                RelationshipEdge r = sortedRels[i];
                sb.Append("rel=").Append(r.SourceId).Append("->").Append(r.TargetId).Append(':')
                  .Append(r.RelationshipType).Append(',').Append(r.Closeness).Append(',').Append(r.Trust)
                  .Append(',').Append(r.LastInteractionTick).Append('\n');
            }

            for (int i = 0; i < Memories.Count; i++)
            {
                MemoryRecord m = Memories[i];
                sb.Append("mem=").Append(m.MemoryId).Append('|').Append(m.ActorId).Append('|').Append(m.OtherActorId)
                  .Append('|').Append(m.Tick).Append('|').Append(m.Tag).Append('|').Append(m.Valence).Append('\n');
            }

            for (int i = 0; i < Occurrences.Count; i++)
            {
                EventOccurrence o = Occurrences[i];
                sb.Append("occ=").Append(o.OccurrenceId).Append('|').Append(o.TemplateId).Append('|').Append(o.Tick)
                  .Append('|').Append(o.IsPending).Append('|').Append(o.ResolvedChoiceId).Append('\n');
            }

            for (int i = 0; i < ScheduledEffects.Count; i++)
            {
                ScheduledEffect s = ScheduledEffects[i];
                sb.Append("sch=").Append(s.EffectId).Append('|').Append(s.DueTick).Append('|').Append(s.Status)
                  .Append('|').Append(s.EffectType).Append('|').Append(s.Key).Append('\n');
            }

            for (int i = 0; i < MoneyLedger.Count; i++)
            {
                MoneyLedgerEntry l = MoneyLedger[i];
                sb.Append("led=").Append(l.EntryId).Append('|').Append(l.Tick).Append('|').Append(l.AmountVnd)
                  .Append('|').Append(l.BalanceAfterVnd).Append('|').Append(l.Reason).Append('\n');
            }

            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(sb.ToString());
                byte[] hash = sha.ComputeHash(bytes);
                StringBuilder hex = new StringBuilder(64);
                for (int i = 0; i < hash.Length; i++)
                {
                    hex.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
                }
                return hex.ToString();
            }
        }
    }
}
