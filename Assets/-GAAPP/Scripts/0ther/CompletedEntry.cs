using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>
/// One completed item of a user. Serialized as a compact JSON array: ["ID","Type","Timestamp"].
/// Also reads the legacy "Type,ID,Timestamp" string format so old save files and server rows keep working.
/// </summary>
[Serializable]
[JsonConverter(typeof(CompletedEntryConverter))]
public class CompletedEntry
{
    public const string TaskType = "Task";
    /// <summary>Type used when the completed task is the root task of an adventure.</summary>
    public const string AdventureType = "Adventure";
    public const string PasswordType = "Password";
    public const string PhotoFindType = "PhotoFind";
    public const string DragNDropType = "DragNDrop";

    /// <summary>Separator used by the legacy string format and by "Type,ID" references.</summary>
    public const char LegacySeparator = ',';

    private const int LegacyTypeIndex = 0;
    private const int LegacyIdIndex = 1;
    private const int LegacyTimestampIndex = 2;
    private const int LegacyPartCount = 3;

    /// <summary>ID of the completed task or component (e.g. "0-vsQUmJ6").</summary>
    public string Id;

    /// <summary>Type of the completed item (e.g. "Task", "Password").</summary>
    public string Type;

    /// <summary>Completion time in Unix milliseconds.</summary>
    public long Timestamp;

    public CompletedEntry() { }

    /// <summary>Creates an entry for the given type, ID and Unix-ms timestamp.</summary>
    public CompletedEntry(string type, string id, long timestamp)
    {
        Type = type;
        Id = id;
        Timestamp = timestamp;
    }

    /// <summary>"Type,ID" reference, the same format used in Components / Locks lists.</summary>
    [JsonIgnore]
    public string Reference => Type + LegacySeparator + Id;

    /// <summary>Completion time in Unix seconds (matches what Local.StampString2Int returns).</summary>
    [JsonIgnore]
    public int TimestampSeconds => (int)(Timestamp / 1000);

    /// <summary>Returns true when this entry has exactly the given type and ID.</summary>
    public bool Matches(string type, string id) => Type == type && Id == id;

    /// <summary>Returns true when the given type is a task completion ("Task" or "Adventure").</summary>
    public static bool IsTaskOrAdventureType(string type) => type == TaskType || type == AdventureType;

    /// <summary>
    /// Returns true when this entry is a completion of the given task ID, saved either as
    /// "Task" (regular task / legacy saves) or "Adventure" (adventure root task).
    /// </summary>
    public bool MatchesTask(string taskId) => IsTaskOrAdventureType(Type) && Id == taskId;

    /// <summary>
    /// Returns true when both entries describe the same completed item.
    /// "Task" and "Adventure" entries with the same ID count as the same item.
    /// </summary>
    public bool IsSameCompletion(CompletedEntry other)
    {
        if (other == null) return false;
        if (Matches(other.Type, other.Id)) return true;
        return IsTaskOrAdventureType(other.Type) && MatchesTask(other.Id);
    }

    /// <summary>Key used to de-duplicate entries; Task and Adventure entries of the same ID share one key.</summary>
    [JsonIgnore]
    public string DeduplicationKey => IsTaskOrAdventureType(Type) ? TaskType + LegacySeparator + Id : Reference;

    /// <summary>
    /// Returns true when this entry matches a "Type,ID" reference.
    /// "Task,ID" and "Adventure,ID" references are treated as equivalent.
    /// </summary>
    public bool MatchesReference(string reference)
    {
        if (reference == null) return false;

        string trimmedReference = reference.Trim();
        if (Reference == trimmedReference) return true;

        int separatorIndex = trimmedReference.IndexOf(LegacySeparator);
        if (separatorIndex < 0) return false;

        string referenceType = trimmedReference.Substring(0, separatorIndex).Trim();
        string referenceId = trimmedReference.Substring(separatorIndex + 1).Trim();
        return IsTaskOrAdventureType(referenceType) && MatchesTask(referenceId);
    }

    /// <summary>Legacy "Type,ID,Timestamp" representation (used for logs and the Hasura string column).</summary>
    public override string ToString() => Reference + LegacySeparator + Timestamp;

    /// <summary>Parses a legacy "Type,ID,Timestamp" string. Returns null when it is malformed.</summary>
    public static CompletedEntry FromLegacyString(string legacy)
    {
        if (string.IsNullOrWhiteSpace(legacy)) return null;

        string[] parts = legacy.Split(LegacySeparator);
        if (parts.Length < LegacyPartCount) return null;

        return new CompletedEntry(parts[LegacyTypeIndex], parts[LegacyIdIndex], ParseTimestamp(parts[LegacyTimestampIndex]));
    }

    /// <summary>Parses a Unix-ms timestamp, falling back to an ISO date string. Returns 0 when invalid.</summary>
    public static long ParseTimestamp(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return 0;

        if (long.TryParse(value, out long unixMilliseconds))
            return unixMilliseconds;

        if (DateTime.TryParse(value, null, DateTimeStyles.RoundtripKind, out DateTime parsed))
            return new DateTimeOffset(parsed).ToUnixTimeMilliseconds();

        return 0;
    }

    /// <summary>
    /// Merges two completion lists, keeping only the newest entry per Type,ID
    /// (Task and Adventure entries of the same ID are treated as one item).
    /// Entries that exist on only one side are never lost.
    /// </summary>
    public static List<CompletedEntry> MergeNewest(IEnumerable<CompletedEntry> localList, IEnumerable<CompletedEntry> remoteList)
    {
        var newestByReference = new Dictionary<string, CompletedEntry>();

        IEnumerable<CompletedEntry> allEntries =
            (localList ?? Enumerable.Empty<CompletedEntry>()).Concat(remoteList ?? Enumerable.Empty<CompletedEntry>());

        foreach (CompletedEntry entry in allEntries)
        {
            if (entry == null || string.IsNullOrEmpty(entry.Id)) continue;

            if (!newestByReference.TryGetValue(entry.DeduplicationKey, out CompletedEntry existing) ||
                entry.Timestamp > existing.Timestamp)
            {
                newestByReference[entry.DeduplicationKey] = entry;
            }
        }

        return newestByReference.Values.ToList();
    }

    /// <summary>Reads a JSON array of completion entries in either the new or the legacy format.</summary>
    public static List<CompletedEntry> ListFromToken(JToken token)
    {
        if (token == null || token.Type != JTokenType.Array)
            return new List<CompletedEntry>();

        return token.ToObject<List<CompletedEntry>>()?.Where(entry => entry != null).ToList()
               ?? new List<CompletedEntry>();
    }
}

/// <summary>
/// Writes a <see cref="CompletedEntry"/> as ["ID","Type","Timestamp"] and reads both that array
/// and the legacy "Type,ID,Timestamp" string.
/// </summary>
public class CompletedEntryConverter : JsonConverter<CompletedEntry>
{
    private const int IdIndex = 0;
    private const int TypeIndex = 1;
    private const int TimestampIndex = 2;
    private const int ArrayLength = 3;

    /// <summary>Writes the entry as a three-element JSON array.</summary>
    public override void WriteJson(JsonWriter writer, CompletedEntry value, JsonSerializer serializer)
    {
        if (value == null)
        {
            writer.WriteNull();
            return;
        }

        writer.WriteStartArray();
        writer.WriteValue(value.Id);
        writer.WriteValue(value.Type);
        writer.WriteValue(value.Timestamp.ToString(CultureInfo.InvariantCulture));
        writer.WriteEndArray();
    }

    /// <summary>Reads either the array format or the legacy comma-separated string.</summary>
    public override CompletedEntry ReadJson(JsonReader reader, Type objectType, CompletedEntry existingValue,
                                            bool hasExistingValue, JsonSerializer serializer)
    {
        JToken token = JToken.Load(reader);

        switch (token.Type)
        {
            case JTokenType.String:
                return CompletedEntry.FromLegacyString(token.ToString());

            case JTokenType.Array:
                var array = (JArray)token;
                if (array.Count < ArrayLength) return null;
                return new CompletedEntry(
                    array[TypeIndex].ToString(),
                    array[IdIndex].ToString(),
                    CompletedEntry.ParseTimestamp(array[TimestampIndex].ToString()));

            default:
                return null;
        }
    }
}
