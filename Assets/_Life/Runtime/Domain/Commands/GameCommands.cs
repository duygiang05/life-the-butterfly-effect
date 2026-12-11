using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Life.Domain.Model;

namespace Life.Domain.Commands
{
    public static class CommandTypes
    {
        public const string CreateLife = "CreateLife";
        public const string PerformActivity = "PerformActivity";
        public const string AdvanceQuarter = "AdvanceQuarter";
        public const string ResolveEvent = "ResolveEvent";
        public const string PurchaseItem = "PurchaseItem";
        public const string SetGoal = "SetGoal";
        public const string ApplyForJob = "ApplyForJob";
        public const string ChooseEducation = "ChooseEducation";
        public const string CreateBranch = "CreateBranch";
        public const string StartProject = "StartProject";
        public const string WorkOnProject = "WorkOnProject";
    }

    public static class ErrorCodes
    {
        public const string InvalidCommand = "INVALID_COMMAND";
        public const string StaleRevision = "STALE_REVISION";
        public const string DuplicateCommandMismatch = "DUPLICATE_COMMAND_MISMATCH";
        public const string PendingEventRequired = "PENDING_EVENT_REQUIRED";
        public const string InsufficientAp = "INSUFFICIENT_AP";
        public const string InsufficientFunds = "INSUFFICIENT_FUNDS";
        public const string ConditionNotMet = "CONDITION_NOT_MET";
        public const string InvalidChoice = "INVALID_CHOICE";
        public const string NotFound = "NOT_FOUND";
        public const string LifeCompleted = "LIFE_COMPLETED";
        public const string InvariantViolation = "INVARIANT_VIOLATION";
        public const string PersistenceError = "PERSISTENCE_ERROR";
        public const string RulesetMismatch = "RULESET_MISMATCH";
    }

    public sealed class GameCommand
    {
        public string CommandId;
        public string SaveId;
        public long ExpectedRevision;
        public string Type;
        public string RulesetVersion;
        public Dictionary<string, string> Payload;

        public GameCommand()
        {
            RulesetVersion = GameState.CurrentRulesetVersion;
            Payload = new Dictionary<string, string>(StringComparer.Ordinal);
        }

        public string GetPayload(string key, string defaultValue)
        {
            string val;
            return (Payload != null && Payload.TryGetValue(key, out val) && val != null) ? val : defaultValue;
        }

        public string ComputeRequestHash()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(SaveId ?? string.Empty).Append('|')
              .Append(ExpectedRevision).Append('|')
              .Append(Type ?? string.Empty).Append('|')
              .Append(RulesetVersion ?? string.Empty);

            if (Payload != null)
            {
                List<string> keys = new List<string>(Payload.Keys);
                keys.Sort(StringComparer.Ordinal);
                for (int i = 0; i < keys.Count; i++)
                {
                    sb.Append('|').Append(keys[i]).Append('=').Append(Payload[keys[i]] ?? string.Empty);
                }
            }

            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
                StringBuilder hex = new StringBuilder(64);
                for (int i = 0; i < hash.Length; i++)
                {
                    hex.Append(hash[i].ToString("x2"));
                }
                return hex.ToString();
            }
        }
    }

    public sealed class CommandError
    {
        public string Code;
        public string Message;
        public bool Retryable;
        public long CurrentRevision;

        public CommandError() { }

        public CommandError(string code, string message, bool retryable, long currentRevision)
        {
            Code = code;
            Message = message;
            Retryable = retryable;
            CurrentRevision = currentRevision;
        }
    }

    public sealed class GameSnapshot
    {
        public GameState State;
        public string CanonicalHash;

        public GameSnapshot(GameState state)
        {
            State = state != null ? state.Clone() : null;
            CanonicalHash = State != null ? State.ComputeCanonicalHash() : string.Empty;
        }
    }

    public sealed class CommandResult
    {
        public bool Success;
        public string CommandId;
        public long RevisionAfter;
        public bool WasIdempotentReplay;
        public CommandError Error;
        public GameSnapshot Snapshot;
        public List<string> EffectSummaries;

        public CommandResult()
        {
            EffectSummaries = new List<string>();
        }

        public static CommandResult Ok(string commandId, GameState nextState, List<string> summaries, bool replay)
        {
            CommandResult r = new CommandResult();
            r.Success = true;
            r.CommandId = commandId;
            r.RevisionAfter = nextState.Revision;
            r.WasIdempotentReplay = replay;
            r.Snapshot = new GameSnapshot(nextState);
            if (summaries != null) r.EffectSummaries.AddRange(summaries);
            return r;
        }

        public static CommandResult Fail(string commandId, string code, string message, bool retryable, long currentRevision)
        {
            CommandResult r = new CommandResult();
            r.Success = false;
            r.CommandId = commandId;
            r.RevisionAfter = currentRevision;
            r.Error = new CommandError(code, message, retryable, currentRevision);
            return r;
        }
    }

    public sealed class CommandReceipt
    {
        public string CommandId;
        public string RequestHash;
        public long RevisionAfter;
        public List<string> EffectSummaries;

        public CommandReceipt()
        {
            EffectSummaries = new List<string>();
        }

        public CommandReceipt Clone()
        {
            CommandReceipt c = new CommandReceipt();
            c.CommandId = CommandId;
            c.RequestHash = RequestHash;
            c.RevisionAfter = RevisionAfter;
            c.EffectSummaries.AddRange(EffectSummaries);
            return c;
        }
    }

    public sealed class SaveSlotSummary
    {
        public string SaveId;
        public string DisplayName;
        public string PlayerName;
        public int AgeYears;
        public int CalendarYear;
        public int QuarterOfYear;
        public long CashVnd;
        public long Revision;
        public string UpdatedAtUtc;
        public bool IsCorrupted;
        public string ErrorMessage;
    }

    public sealed class SaveEnvelope
    {
        public GameState State;
        public List<CommandReceipt> Receipts;
        public string ChecksumSha256;

        public SaveEnvelope()
        {
            Receipts = new List<CommandReceipt>();
        }

        public CommandReceipt FindReceipt(string commandId)
        {
            for (int i = 0; i < Receipts.Count; i++)
            {
                if (string.Equals(Receipts[i].CommandId, commandId, StringComparison.Ordinal))
                {
                    return Receipts[i];
                }
            }
            return null;
        }

        public SaveEnvelope Clone()
        {
            SaveEnvelope c = new SaveEnvelope();
            c.State = State != null ? State.Clone() : null;
            for (int i = 0; i < Receipts.Count; i++) c.Receipts.Add(Receipts[i].Clone());
            c.ChecksumSha256 = ChecksumSha256;
            return c;
        }
    }

    public sealed class DomainResult
    {
        public bool Success;
        public GameState NextState;
        public CommandError Error;
        public List<string> EffectSummaries;

        public DomainResult()
        {
            EffectSummaries = new List<string>();
        }

        public static DomainResult Ok(GameState nextState, List<string> summaries)
        {
            DomainResult r = new DomainResult();
            r.Success = true;
            r.NextState = nextState;
            if (summaries != null) r.EffectSummaries.AddRange(summaries);
            return r;
        }

        public static DomainResult Fail(string code, string message, bool retryable, long currentRevision)
        {
            DomainResult r = new DomainResult();
            r.Success = false;
            r.Error = new CommandError(code, message, retryable, currentRevision);
            return r;
        }
    }
}
