namespace AspireApp1.Web;

public class ConversionApiClient(HttpClient httpClient)
{
    public async Task<ConversionResult?> ConvertAsync(string from, string to, decimal amount, CancellationToken cancellationToken = default)
    {
        return await httpClient.GetFromJsonAsync<ConversionResult>($"/exchangerate/{from}/{to}/{amount}", cancellationToken);
    }

    public async Task<ExchangeRateResult?> GetRateAsync(string from, string to, CancellationToken cancellationToken = default)
    {
        return await httpClient.GetFromJsonAsync<ExchangeRateResult>($"/exchangerate/{from}/{to}", cancellationToken);
    }
    
    public async Task<Dictionary<string, string>?> GetCurrenciesAsync(CancellationToken cancellationToken = default)
    {
        return await httpClient.GetFromJsonAsync<Dictionary<string, string>>("/currencies", cancellationToken);
    }
}

public record ConversionResult(string From, string To, decimal OriginalAmount, decimal ConvertedAmount, string Date, string Description);

public record ExchangeRateResult(string From, string To, decimal Rate, string Date, string Description);
