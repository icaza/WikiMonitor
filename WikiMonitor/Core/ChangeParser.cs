using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace WikiMonitor.Core;

/// <summary>Turns a raw JSON payload of the stream into a <see cref="ChangeEvent"/>.</summary>
public static partial class ChangeParser
{
    private const int MaxTitle = 512;
    private const int MaxUser = 256;
    private const int MaxComment = 1000;

    private static readonly JsonDocumentOptions Options = new() { MaxDepth = 32 };

    // Best-effort, multilingual detection based on the edit summary.
    [GeneratedRegex(
        @"\b(revert(ed|ing|s)?|undid|undo|rvv?|rollback|rolled back)\b|annulation|révocation|révoqu|zurückgesetzt|rückgängig|revertid[oa]|deshech[oa]|deshizo|desfeit[ao]|annullat[oa]|ripristinat[oa]|отмена|откат|取り消し|差し戻し|撤销|撤銷|回退|되돌",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex RevertPattern();

    /// <returns>False for malformed payloads and for Wikimedia's synthetic "canary" events.</returns>
    public static bool TryParse(string json, out ChangeEvent change)
    {
        change = null!;
        try
        {
            using JsonDocument doc = JsonDocument.Parse(json, Options);
            JsonElement root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return false;

            string domain = "", eventId = "";
            if (root.TryGetProperty("meta", out JsonElement meta) && meta.ValueKind == JsonValueKind.Object)
            {
                domain = Str(meta, "domain", 100);
                eventId = Str(meta, "id", 64);
            }

            if (domain == "canary") return false;

            string server = Str(root, "server_name", 100);
            if (server.Length > 0) domain = server;
            string wiki = Str(root, "wiki", 64);
            if (domain.Length == 0 || wiki.Length == 0) return false;

            ChangeType type = Str(root, "type", 32) switch
            {
                "edit" => ChangeType.Edit,
                "new" => ChangeType.New,
                "log" => ChangeType.Log,
                "categorize" => ChangeType.Categorize,
                _ => ChangeType.Other
            };

            string user = Str(root, "user", MaxUser);
            bool bot = Bool(root, "bot");
            string comment = Str(root, "comment", MaxComment);
            (ProjectKind project, string language) = Classify(domain);

            int? oldLen = null, newLen = null;
            if (root.TryGetProperty("length", out JsonElement len) && len.ValueKind == JsonValueKind.Object)
            {
                oldLen = Int(len, "old");
                newLen = Int(len, "new");
            }

            long? oldRev = null, newRev = null;
            if (root.TryGetProperty("revision", out JsonElement rev) && rev.ValueKind == JsonValueKind.Object)
            {
                oldRev = Long(rev, "old");
                newRev = Long(rev, "new");
            }

            change = new ChangeEvent
            {
                Timestamp = Long(root, "timestamp") ?? DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                Domain = domain,
                Wiki = wiki,
                Project = project,
                Language = language,
                Type = type,
                Namespace = Int(root, "namespace") ?? 0,
                Title = Str(root, "title", MaxTitle),
                User = user,
                Actor = ClassifyActor(user, bot),
                Minor = Bool(root, "minor"),
                Patrolled = Bool(root, "patrolled"),
                OldLength = oldLen,
                NewLength = newLen,
                OldRevision = oldRev,
                NewRevision = newRev,
                Comment = comment,
                LogType = Str(root, "log_type", 64),
                LogAction = Str(root, "log_action", 64),
                IsRevert = type == ChangeType.Edit && IsRevertComment(comment),
                EventId = eventId
            };
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    public static bool IsRevertComment(string comment)
    {
        if (comment.Length == 0) return false;
        try { return RevertPattern().IsMatch(comment); }
        catch (RegexMatchTimeoutException) { return false; }
    }

    public static ActorKind ClassifyActor(string user, bool bot)
    {
        if (bot) return ActorKind.Bot;
        // Temporary accounts are named "~2026-12345-67".
        if (user.StartsWith("~2", StringComparison.Ordinal)) return ActorKind.Temporary;
        bool looksLikeIp = user.Contains(':') || user.Count(c => c == '.') == 3;
        return looksLikeIp && IPAddress.TryParse(user, out _) ? ActorKind.Anonymous : ActorKind.Human;
    }

    public static (ProjectKind, string) Classify(string domain)
    {
        if (domain == "commons.wikimedia.org") return (ProjectKind.Commons, "");
        if (domain.EndsWith("wikidata.org", StringComparison.Ordinal)) return (ProjectKind.Wikidata, "");

        string[] parts = domain.Split('.');
        if (parts.Length < 2) return (ProjectKind.Other, "");

        ProjectKind kind = parts[^2] switch
        {
            "wikipedia" => ProjectKind.Wikipedia,
            "wiktionary" => ProjectKind.Wiktionary,
            "wikisource" => ProjectKind.Wikisource,
            "wikiquote" => ProjectKind.Wikiquote,
            "wikivoyage" => ProjectKind.Wikivoyage,
            "wikibooks" => ProjectKind.Wikibooks,
            "wikinews" => ProjectKind.Wikinews,
            "wikiversity" => ProjectKind.Wikiversity,
            _ => ProjectKind.Other
        };

        string language = kind != ProjectKind.Other && parts.Length >= 3 ? parts[0] : "";
        return (kind, language);
    }

    private static string Str(JsonElement element, string name, int max)
    {
        if (!element.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.String) return "";
        string text = value.GetString() ?? "";
        if (text.Length <= max) return text;
        int cut = char.IsHighSurrogate(text[max - 1]) ? max - 1 : max;
        return text[..cut];
    }

    private static bool Bool(JsonElement element, string name) =>
        element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.True;

    private static int? Int(JsonElement element, string name) =>
        element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int i)
            ? i : null;

    private static long? Long(JsonElement element, string name) =>
        element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out long l)
            ? l : null;
}
