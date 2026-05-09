var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations.
builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddProblemDetails();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Register HttpClient for exchange rate service (uses frankfurter.app - free, no API key needed)
builder.Services.AddHttpClient("frankfurter", client =>
{
    client.BaseAddress = new Uri("https://api.frankfurter.app/");
});

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

string[] summaries = ["Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"];

app.MapGet("/", () => "API service is running. Navigate to /weatherforecast or /exchangerate/USD/INR");

app.MapGet("/weatherforecast", () =>
{
    var forecast = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

// GET /exchangerate/{from}/{to} - Get current exchange rate
app.MapGet("/exchangerate/{from}/{to}", async (string from, string to, IHttpClientFactory httpClientFactory) =>
{
    var client = httpClientFactory.CreateClient("frankfurter");
    var response = await client.GetAsync($"latest?from={from.ToUpper()}&to={to.ToUpper()}");

    if (!response.IsSuccessStatusCode)
        return Results.BadRequest(new { error = $"Could not fetch exchange rate for {from} to {to}." });

    var data = await response.Content.ReadFromJsonAsync<FrankfurterResponse>();
    if (data?.Rates is null || !data.Rates.ContainsKey(to.ToUpper()))
        return Results.NotFound(new { error = $"Currency '{to.ToUpper()}' not found." });

    var rate = data.Rates[to.ToUpper()];
    return Results.Ok(new ExchangeRateResult(
        From: from.ToUpper(),
        To: to.ToUpper(),
        Rate: rate,
        Date: data.Date,
        Description: $"1 {from.ToUpper()} = {rate} {to.ToUpper()}"
    ));
})
.WithName("GetExchangeRate");

// GET /exchangerate/{from}/{to}/{amount} - Convert a specific amount
app.MapGet("/exchangerate/{from}/{to}/{amount}", async (string from, string to, decimal amount, IHttpClientFactory httpClientFactory) =>
{
    var client = httpClientFactory.CreateClient("frankfurter");
    var response = await client.GetAsync($"latest?amount={amount}&from={from.ToUpper()}&to={to.ToUpper()}");

    if (!response.IsSuccessStatusCode)
        return Results.BadRequest(new { error = $"Could not fetch exchange rate for {from} to {to}." });

    var data = await response.Content.ReadFromJsonAsync<FrankfurterResponse>();
    if (data?.Rates is null || !data.Rates.ContainsKey(to.ToUpper()))
        return Results.NotFound(new { error = $"Currency '{to.ToUpper()}' not found." });

    var convertedAmount = data.Rates[to.ToUpper()];
    return Results.Ok(new ConversionResult(
        From: from.ToUpper(),
        To: to.ToUpper(),
        OriginalAmount: amount,
        ConvertedAmount: convertedAmount,
        Date: data.Date,
        Description: $"{amount} {from.ToUpper()} = {convertedAmount} {to.ToUpper()}"
    ));
})
.WithName("ConvertCurrency");

// GET /currencies - Get list of available currencies
app.MapGet("/currencies", async (IHttpClientFactory httpClientFactory) =>
{
    var client = httpClientFactory.CreateClient("frankfurter");
    var response = await client.GetAsync("currencies");

    if (!response.IsSuccessStatusCode)
        return Results.BadRequest(new { error = "Could not fetch currencies." });

    var data = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
    return Results.Ok(data);
})
.WithName("GetCurrencies");

app.MapDefaultEndpoints();

app.Run();

// --- Records ---

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}

record ExchangeRateResult(string From, string To, decimal Rate, string Date, string Description);

record ConversionResult(string From, string To, decimal OriginalAmount, decimal ConvertedAmount, string Date, string Description);

// frankfurter.app response shape
record FrankfurterResponse(string Base, string Date, Dictionary<string, decimal> Rates);

