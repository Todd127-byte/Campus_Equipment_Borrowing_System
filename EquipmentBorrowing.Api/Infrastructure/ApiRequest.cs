using EquipmentBorrowing.Contracts;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EquipmentBorrowing.Api.Infrastructure;

public static class ApiRequest
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public static async Task<T> ReadJsonAsync<T>(HttpRequest request, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            return await JsonSerializer.DeserializeAsync<T>(request.Body, JsonOptions, cancellationToken)
                   ?? throw new ApiRequestException(400, "invalid_request", "A JSON request body is required.");
        }
        catch (JsonException exception)
        {
            throw new ApiRequestException(400, "invalid_json", "The request body is not valid JSON for this endpoint.", exception);
        }
    }

    public static bool TryParseDatabaseId(string? value, out int id) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out id) && id > 0;

    public static bool TryParseLocalDate(string? value, out DateOnly date) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    public static string DatabaseId(int id) => id.ToString(CultureInfo.InvariantCulture);

    public static void ValidateQueryKeys(IQueryCollection query, params string[] allowedKeys)
    {
        var allowed = new HashSet<string>(allowedKeys, StringComparer.OrdinalIgnoreCase);
        foreach (var key in query.Keys)
        {
            if (!allowed.Contains(key))
            {
                throw new ApiRequestException(400, "invalid_query", $"Unsupported query parameter '{key}'.");
            }
        }

        foreach (var key in allowedKeys)
        {
            if (query.TryGetValue(key, out var values) && values.Count != 1)
            {
                throw new ApiRequestException(400, "invalid_query", $"Query parameter '{key}' can be supplied only once.");
            }
        }
    }
}
