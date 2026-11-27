using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AutoWorkshop.Contracts.Customers;
using AutoWorkshop.Contracts.RepairJobs;

namespace AutoWorkshop.Web.Services;

/// <summary>
/// Typed HTTP client wrapper for all AutoWorkshop REST endpoints with RFC 7807 error parsing.
/// </summary>
public sealed class WorkshopApiClient(HttpClient httpClient) : IWorkshopApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    public Task<IReadOnlyList<CustomerDto>> GetCustomersAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<CustomerDto>>("api/customers", cancellationToken);

    public Task<CustomerDto> GetCustomerByIdAsync(int id, CancellationToken cancellationToken = default) =>
        GetAsync<CustomerDto>($"api/customers/{id}", cancellationToken);

    public Task<IReadOnlyList<RepairJobDto>> GetCustomerRepairJobsAsync(
        int customerId,
        CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<RepairJobDto>>($"api/customers/{customerId}/repair-jobs", cancellationToken);

    public Task<CustomerDto> CreateCustomerAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken = default) =>
        SendWithBodyAsync<CreateCustomerRequest, CustomerDto>(HttpMethod.Post, "api/customers", request, cancellationToken);

    public Task<CustomerDto> UpdateCustomerAsync(
        int id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken = default) =>
        SendWithBodyAsync<UpdateCustomerRequest, CustomerDto>(HttpMethod.Put, $"api/customers/{id}", request, cancellationToken);

    public Task DeleteCustomerAsync(int id, CancellationToken cancellationToken = default) =>
        DeleteAsync($"api/customers/{id}", cancellationToken);

    public Task<IReadOnlyList<RepairJobDto>> GetRepairJobsAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<RepairJobDto>>("api/repair-jobs", cancellationToken);

    public Task<RepairJobDto> GetRepairJobByIdAsync(int id, CancellationToken cancellationToken = default) =>
        GetAsync<RepairJobDto>($"api/repair-jobs/{id}", cancellationToken);

    public Task<RepairJobDto> CreateRepairJobAsync(
        CreateRepairJobRequest request,
        CancellationToken cancellationToken = default) =>
        SendWithBodyAsync<CreateRepairJobRequest, RepairJobDto>(HttpMethod.Post, "api/repair-jobs", request, cancellationToken);

    public Task<RepairJobDto> UpdateRepairJobAsync(
        int id,
        UpdateRepairJobRequest request,
        CancellationToken cancellationToken = default) =>
        SendWithBodyAsync<UpdateRepairJobRequest, RepairJobDto>(HttpMethod.Put, $"api/repair-jobs/{id}", request, cancellationToken);

    public Task<RepairJobDto> UpdateRepairJobStatusAsync(
        int id,
        UpdateRepairJobStatusRequest request,
        CancellationToken cancellationToken = default) =>
        SendWithBodyAsync<UpdateRepairJobStatusRequest, RepairJobDto>(
            HttpMethod.Patch,
            $"api/repair-jobs/{id}/status",
            request,
            cancellationToken);

    public Task DeleteRepairJobAsync(int id, CancellationToken cancellationToken = default) =>
        DeleteAsync($"api/repair-jobs/{id}", cancellationToken);

    private async Task<TResponse> GetAsync<TResponse>(string url, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await ExecuteAsync(
            () => httpClient.GetAsync(url, cancellationToken),
            cancellationToken);

        return await ReadSuccessAsync<TResponse>(response, cancellationToken);
    }

    private async Task<TResponse> SendWithBodyAsync<TRequest, TResponse>(
        HttpMethod method,
        string url,
        TRequest payload,
        CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(method, url)
        {
            Content = JsonContent.Create(payload, options: JsonOptions)
        };

        using HttpResponseMessage response = await ExecuteAsync(
            () => httpClient.SendAsync(request, cancellationToken),
            cancellationToken);

        return await ReadSuccessAsync<TResponse>(response, cancellationToken);
    }

    private async Task DeleteAsync(string url, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await ExecuteAsync(
            () => httpClient.DeleteAsync(url, cancellationToken),
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw await ProblemDetailsParser.ParseAsync(response, cancellationToken);
        }
    }

    private static async Task<HttpResponseMessage> ExecuteAsync(
        Func<Task<HttpResponseMessage>> action,
        CancellationToken cancellationToken)
    {
        try
        {
            return await action();
        }
        catch (HttpRequestException ex)
        {
            throw new ApiException(
                HttpStatusCode.ServiceUnavailable,
                "Nem sikerült kapcsolódni a szerverhez. Ellenőrizze, hogy az AutoWorkshop API fut-e.",
                innerException: ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ApiException(
                HttpStatusCode.RequestTimeout,
                "A szerver válasza túllépte az időkorlátot. Kérjük, próbálja újra.",
                innerException: ex);
        }
    }

    private static async Task<TResponse> ReadSuccessAsync<TResponse>(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw await ProblemDetailsParser.ParseAsync(response, cancellationToken);
        }

        try
        {
            TResponse? data = await response.Content.ReadFromJsonAsync<TResponse>(JsonOptions, cancellationToken);
            return data ?? throw new ApiException(
                HttpStatusCode.InternalServerError,
                "A szerver üres választ küldött vissza.");
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            throw new ApiException(
                HttpStatusCode.BadGateway,
                "A szerver érvénytelen formátumú választ küldött vissza.",
                innerException: ex);
        }
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        JsonSerializerOptions options = new(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
