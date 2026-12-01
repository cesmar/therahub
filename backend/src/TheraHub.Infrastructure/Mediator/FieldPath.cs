using System.Text.Json;

namespace TheraHub.Infrastructure.Mediator;

internal static class FieldPath
{
    /// <summary>
    /// Converts a FluentValidation property path to camelCase per segment,
    /// keeping indexers: <c>Members[0].RoleId</c> becomes <c>members[0].roleId</c>.
    /// </summary>
    public static string ToCamelCase(string path)
    {
        if (string.IsNullOrEmpty(path))
            return string.Empty;

        var segments = path.Split('.');

        for (var i = 0; i < segments.Length; i++)
        {
            var segment = segments[i];
            var bracket = segment.IndexOf('[');

            var name = bracket >= 0 ? segment[..bracket] : segment;
            var indexer = bracket >= 0 ? segment[bracket..] : string.Empty;

            segments[i] = JsonNamingPolicy.CamelCase.ConvertName(name) + indexer;
        }

        return string.Join('.', segments);
    }
}
