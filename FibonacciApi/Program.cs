using FluentValidation;
using FibonacciApi.Endpoints;
using FibonacciApi.Metrics;
using FibonacciApi.Models;
using FibonacciApi.Options;
using FibonacciApi.Services;
using FibonacciApi.Validators;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMemoryCache();


builder.Services.AddSingleton<ICacheService, MemoryCacheService>();

builder.Services.Configure<FibonacciOptions>(
    builder.Configuration.GetSection(FibonacciOptions.SectionName));

var fibonacciOptions = builder.Configuration
    .GetSection(FibonacciOptions.SectionName)
    .Get<FibonacciOptions>() ?? new FibonacciOptions();

if (fibonacciOptions.CheckpointCachingEnabled)
    builder.Services.AddSingleton<IFibonacciComputeStrategy, CheckpointComputeStrategy>();
else
    builder.Services.AddSingleton<IFibonacciComputeStrategy, ScratchComputeStrategy>();

builder.Services.AddSingleton<FibonacciService>();

builder.Services.AddSingleton<FibonacciMetrics>();

builder.Services.AddTransient<IValidator<FibonacciRequest>, FibonacciRequestValidator>();

Metrics.SuppressDefaultMetrics(new SuppressDefaultMetricOptions
{
    SuppressDebugMetrics = true,
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "Fibonacci API",
        Version = "v1",
        Description = "Returns the nth Fibonacci number. " +
                      "Uses long for n ≤ 93 and BigInteger for n > 93. " +
                      "Results are cached in-memory for O(1) repeated lookups."
    });
});
var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Fibonacci API v1");
    options.RoutePrefix = string.Empty;
});

app.UseHttpsRedirection();

app.UseHttpMetrics();

app.MapFibonacciEndpoints();

app.MapMetrics();

app.Run();
