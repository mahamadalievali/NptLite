using System.Net.Http.Json;
using Polly;
using Polly.Retry;
using NptLite.Shared.Dtos;

namespace NptLite.Bank.Services;

public class GnsApiClient : IGnsApiClient
{
    private readonly HttpClient _http;
    private readonly ILogger<GnsApiClient> _logger;
    private readonly AsyncRetryPolicy _getRetryPolicy;

    public GnsApiClient(HttpClient http, ILogger<GnsApiClient> logger)
    {
        _http = http;
        _logger = logger;

        // Ретраи только для GET-запросов. POST /payment НИКОГДА не ретраится
        // автоматически — иначе есть риск задвоить подтверждение уже списанного
        // платежа. Повтор подтверждения делается только вручную через
        // PaymentService.RetryConfirmationAsync.
        _getRetryPolicy = Policy
            .Handle<HttpRequestException>()
            .Or<TaskCanceledException>()
            .WaitAndRetryAsync(3, _ => TimeSpan.FromSeconds(5));
    }

    public async Task<List<GnsNptDto>> GetUnansweredAsync()
    {
        return await _getRetryPolicy.ExecuteAsync(async () =>
        {
            var response = await _http.GetAsync("api/npt/unanswered");
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<List<GnsNptDto>>() ?? new();
        });
    }

    public async Task<GnsNptDetailDto?> GetNptDetailAsync(string number)
    {
        try
        {
            return await _getRetryPolicy.ExecuteAsync(async () =>
            {
                var response = await _http.GetAsync($"api/npt/{number}");
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadFromJsonAsync<GnsNptDetailDto>();
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "GET /api/npt/{Number} failed", number);
            throw;
        }
    }

    public async Task<GnsPaymentResultDto?> SendPaymentAsync(string nptNumber, decimal sum)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/npt/payment", new PaymentRequestDto(nptNumber, sum));
            if (response.IsSuccessStatusCode)
                return await response.Content.ReadFromJsonAsync<GnsPaymentResultDto>();
            if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                return await response.Content.ReadFromJsonAsync<GnsPaymentResultDto>();

            _logger.LogError("POST /payment: {Code}", response.StatusCode);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "POST /payment failed for {Number}", nptNumber);
            return null;
        }
    }
}