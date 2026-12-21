using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Dtos.HttpClientOptions;
using Soenneker.Extensions.Configuration;
using Soenneker.OpenAI.Moderation.HttpClients.Abstract;
using Soenneker.OpenAI.Moderation.HttpClients.Constants;
using Soenneker.Utils.HttpClientCache.Abstract;

namespace Soenneker.OpenAI.Moderation.HttpClients;

/// <inheritdoc cref="IOpenAIModerationHttpClient" />
public sealed class OpenAIModerationHttpClient : IOpenAIModerationHttpClient
{
    private static readonly Uri _defaultBaseAddress = new(OpenAIModerationHttpClientDefaults.BaseUrl);
    private const string _cacheKey = nameof(OpenAIModerationHttpClient);
    private readonly IHttpClientCache _httpClientCache;
    private readonly IConfiguration _configuration;

    public OpenAIModerationHttpClient(IHttpClientCache httpClientCache, IConfiguration configuration)
    {
        _httpClientCache = httpClientCache;
        _configuration = configuration;
    }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        string apiKey = _configuration.GetStringStrict(OpenAIModerationHttpClientDefaults.ApiKeyConfigurationKey);
        return _httpClientCache.Get(_cacheKey, (config: _configuration, apiKey), static state =>
        {
            string? baseUrl = state.config.GetString("OpenAI:ClientBaseUrl");
            string header = state.config.GetString("OpenAI:AuthHeaderName") ?? "Authorization";
            string? template = state.config.GetString("OpenAI:AuthHeaderValueTemplate");

            return new HttpClientOptions
            {
                BaseAddress = baseUrl is null ? _defaultBaseAddress : new Uri(baseUrl),
                DefaultRequestHeaders = new Dictionary<string, string>(1)
                {
                    [header] = template is null ? "Bearer " + state.apiKey : template.Replace("{token}", state.apiKey, StringComparison.Ordinal)
                }
            };
        }, cancellationToken);
    }

    public void Dispose()
    {
    }

    public ValueTask DisposeAsync()
    {
        return ValueTask.CompletedTask;
    }
}
