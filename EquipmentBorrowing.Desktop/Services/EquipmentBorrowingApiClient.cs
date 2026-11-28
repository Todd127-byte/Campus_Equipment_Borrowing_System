using EquipmentBorrowing.Contracts;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace EquipmentBorrowing.Desktop.Services;

public sealed class EquipmentBorrowingApiClient(HttpClient httpClient)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public Task<IReadOnlyList<StudentDto>> GetStudentsAsync(string? search = null, CancellationToken cancellationToken = default)
    {
        var query = string.IsNullOrWhiteSpace(search) ? string.Empty : $"?search={Uri.EscapeDataString(search.Trim())}";
        return SendAsync<IReadOnlyList<StudentDto>>(HttpMethod.Get, $"api/v1/students{query}", null, cancellationToken);
    }

    public Task<StudentDto> GetStudentAsync(string id, CancellationToken cancellationToken = default) =>
        SendAsync<StudentDto>(HttpMethod.Get, $"api/v1/students/{Uri.EscapeDataString(id)}", null, cancellationToken);

    public Task<StudentDto> CreateStudentAsync(CreateStudentRequest request, CancellationToken cancellationToken = default) =>
        SendAsync<StudentDto>(HttpMethod.Post, "api/v1/students", request, cancellationToken);

    public Task<StudentDto> UpdateStudentAsync(string id, UpdateStudentRequest request, CancellationToken cancellationToken = default) =>
        SendAsync<StudentDto>(HttpMethod.Put, $"api/v1/students/{Uri.EscapeDataString(id)}", request, cancellationToken);

    public Task<StudentDto> SetEligibilityAsync(string id, bool isEligible, CancellationToken cancellationToken = default) =>
        SendAsync<StudentDto>(
            HttpMethod.Patch,
            $"api/v1/students/{Uri.EscapeDataString(id)}/eligibility",
            new UpdateEligibilityRequest(isEligible),
            cancellationToken);

    public Task<IReadOnlyList<EquipmentDto>> GetEquipmentAsync(bool? available = null, CancellationToken cancellationToken = default)
    {
        var query = available.HasValue ? $"?available={available.Value.ToString().ToLowerInvariant()}" : string.Empty;
        return SendAsync<IReadOnlyList<EquipmentDto>>(HttpMethod.Get, $"api/v1/equipment{query}", null, cancellationToken);
    }

    public Task<EquipmentDto> GetEquipmentByIdAsync(string id, CancellationToken cancellationToken = default) =>
        SendAsync<EquipmentDto>(HttpMethod.Get, $"api/v1/equipment/{Uri.EscapeDataString(id)}", null, cancellationToken);

    public Task<EquipmentDto> CreateEquipmentAsync(CreateEquipmentRequest request, CancellationToken cancellationToken = default) =>
        SendAsync<EquipmentDto>(HttpMethod.Post, "api/v1/equipment", request, cancellationToken);

    public Task<EquipmentDto> UpdateEquipmentAsync(string id, UpdateEquipmentRequest request, CancellationToken cancellationToken = default) =>
        SendAsync<EquipmentDto>(HttpMethod.Put, $"api/v1/equipment/{Uri.EscapeDataString(id)}", request, cancellationToken);

    public Task<BorrowingDto> CreateBorrowingAsync(CreateBorrowingRequest request, CancellationToken cancellationToken = default) =>
        SendAsync<BorrowingDto>(HttpMethod.Post, "api/v1/borrowings", request, cancellationToken);

    public Task<CheckoutResponse> CreateCheckoutAsync(CreateCheckoutRequest request, CancellationToken cancellationToken = default) =>
        SendAsync<CheckoutResponse>(HttpMethod.Post, "api/v1/checkout-requests", request, cancellationToken);

    public Task<BorrowingDto> ReturnBorrowingAsync(string id, CancellationToken cancellationToken = default) =>
        SendAsync<BorrowingDto>(
            HttpMethod.Post,
            $"api/v1/borrowings/{Uri.EscapeDataString(id)}/return",
            new ReturnBorrowingRequest(),
            cancellationToken);

    public Task<BorrowingDto> GetBorrowingAsync(string id, CancellationToken cancellationToken = default) =>
        SendAsync<BorrowingDto>(HttpMethod.Get, $"api/v1/borrowings/{Uri.EscapeDataString(id)}", null, cancellationToken);

    public Task<IReadOnlyList<BorrowingDto>> GetBorrowingsAsync(
        string? search = null,
        string status = "All",
        string sort = "borrowedDate",
        string direction = "asc",
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>
        {
            $"status={Uri.EscapeDataString(status)}",
            $"sort={Uri.EscapeDataString(sort)}",
            $"direction={Uri.EscapeDataString(direction)}"
        };
        if (!string.IsNullOrWhiteSpace(search))
        {
            query.Add($"search={Uri.EscapeDataString(search.Trim())}");
        }

        return SendAsync<IReadOnlyList<BorrowingDto>>(
            HttpMethod.Get,
            $"api/v1/borrowings?{string.Join('&', query)}",
            null,
            cancellationToken);
    }

    public Task<IReadOnlyList<BorrowingDto>> GetStudentBorrowingsAsync(string id, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<BorrowingDto>>(
            HttpMethod.Get,
            $"api/v1/students/{Uri.EscapeDataString(id)}/borrowings",
            null,
            cancellationToken);

    public Task<IReadOnlyList<BorrowingDto>> GetEquipmentBorrowingsAsync(string id, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<BorrowingDto>>(
            HttpMethod.Get,
            $"api/v1/equipment/{Uri.EscapeDataString(id)}/borrowings",
            null,
            cancellationToken);

    private async Task<T> SendAsync<T>(HttpMethod method, string path, object? body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: JsonOptions);
        }

        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw CreateTransportException(method, exception);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw CreateTransportException(method, exception);
        }

        using (response)
        {
            string responseBody;
            try
            {
                responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            }
            catch (HttpRequestException exception)
            {
                throw CreateTransportException(method, exception);
            }
            catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
            {
                throw CreateTransportException(method, exception);
            }

            if (!response.IsSuccessStatusCode)
            {
                var error = TryReadError(responseBody);
                if (error?.Code == "outcome_unknown")
                {
                    throw new ApiOutcomeUnknownException(error.Message);
                }

                throw new ApiResponseException(
                    (int)response.StatusCode,
                    error?.Code ?? "http_error",
                    error?.Message ?? $"The API returned HTTP {(int)response.StatusCode}.");
            }

            try
            {
                return JsonSerializer.Deserialize<T>(responseBody, JsonOptions)
                       ?? throw new ApiResponseException((int)response.StatusCode, "empty_response", "The API returned an empty response body.");
            }
            catch (JsonException exception)
            {
                if (method != HttpMethod.Get)
                {
                    throw new ApiOutcomeUnknownException(
                        "The API accepted the request but returned an unreadable response. Refresh the current records before retrying.",
                        exception);
                }

                throw new ApiResponseException(
                    (int)response.StatusCode,
                    "invalid_response",
                    "The API response did not match the published JSON contract.",
                    exception);
            }
        }
    }

    private static Exception CreateTransportException(HttpMethod method, Exception exception) =>
        method == HttpMethod.Get
            ? new ApiConnectionException("The API could not be reached. Check that it is running and that its base URL is correct.", exception)
            : new ApiOutcomeUnknownException(
                "No HTTP response arrived for this change request. The change may have completed; refresh the current records before retrying.",
                exception);

    private static ApiErrorDto? TryReadError(string responseBody)
    {
        try
        {
            return JsonSerializer.Deserialize<ApiErrorDto>(responseBody, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
