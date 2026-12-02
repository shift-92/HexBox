using Confluent.Kafka;
using System.IdentityModel.Tokens.Jwt;
using System.Text.Json.Serialization;

namespace Back.Services;

public class KafkaProducerService
{
    private readonly ILogger<KafkaProducerService> _logger;
    private readonly IProducer<string, string> _producer;
    private readonly Token _token;
    private readonly string _topic;

    public KafkaProducerService(ILogger<KafkaProducerService> logger, IConfiguration configuration, IHttpClientFactory clientFactory)
    {
        var clientId = configuration.GetSection("Kafka:ClientId").Value ?? throw new Exception("Не найден Kafka.ClientId.");
        _logger = logger;
        _token = new Token(clientFactory, clientId, PassWorkService.Decrypt(configuration.GetSection("Kafka:Token").Value ?? throw new Exception("Не найден Kafka.Token.")), configuration.GetSection("Kafka:TokenUrl").Value ?? throw new Exception("Не найден Kafka.TokenUrl."));
        _topic = configuration.GetSection("Kafka:Topic").Value ?? throw new Exception("Не найден Kafka.Topic.");
        _producer = new ProducerBuilder<string, string>(new ProducerConfig
        {
            BootstrapServers = configuration.GetSection("Kafka:BootstrapServers").Value ?? throw new Exception("Не найден Kafka.BootstrapServers."),
            ClientId = clientId,
            SecurityProtocol = SecurityProtocol.SaslSsl,
            SaslMechanism = SaslMechanism.OAuthBearer,
            Acks = Acks.All,
            EnableIdempotence = true
        }).SetOAuthBearerTokenRefreshHandler(async (client, xs) =>
        {
            try
            {
                var token = await _token.GetToken();
                client.OAuthBearerSetToken(token.AccessToken, token.ExpiredAt, clientId);
            }
            catch (Exception ex)
            {
                client.OAuthBearerSetTokenFailure(ex.Message);
            }
        }).Build();
    }
    public async Task SendMessageAsync(string type, Guid userId, string data)
    {
        try
        {
            await _producer.ProduceAsync(_topic, new Message<string, string>
            {
                Key = type,
                Value = data,
                Headers = [new("userId", userId.ToByteArray())]
            });
        }
        catch (Exception ex)
        {
            _logger.LogError("{ex}", ex);
            throw;
        }
    }

    private class Token(IHttpClientFactory clientFactory, string clientId, string secret, string tokenUrl)
    {
        private readonly string _clientId = clientId;
        private readonly string _secret = secret;
        private readonly string _tokenUrl = tokenUrl;
        private readonly IHttpClientFactory _clientFactory = clientFactory;
        private Result? _token;
        private bool _load;

        public async Task<Result> GetToken()
        {
            while (_load) await Task.Delay(100);
            if (_token == null || _token.ExpiredAt <= ToUnixTimeMilliseconds(DateTime.UtcNow.AddSeconds(10))) _token = await GetResult();
            if (_token == null) throw new Exception("Не удалось получить токен");
            return _token;
        }

        private async Task<Result?> GetResult()
        {
            _load = true;
            try
            {
                using var httpClient = _clientFactory.CreateClient();
                var form = new Dictionary<string, string?>()
                {
                    { "grant_type", "client_credentials" },
                    { "client_id", _clientId },
                    { "client_secret", _secret }
                };
                using var request = new HttpRequestMessage(HttpMethod.Post, _tokenUrl) { Content = new FormUrlEncodedContent(form) };
                using var response = await httpClient.SendAsync(request);
                var token = response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<Result>() : null;
                token?.ExpiredAt = ToUnixTimeMilliseconds(GetValidTo(token.AccessToken));
                return token;
            }
            catch
            {
                return null;
            }
            finally
            {
                _load = false;
            }
        }

        private static DateTime GetValidTo(string token)
        {
            try
            {
                return new JwtSecurityToken(token).ValidTo;
            }
            catch
            {
                return DateTime.MinValue;
            }
        }

        private static long ToUnixTimeMilliseconds(DateTime datetime) => ((DateTimeOffset)datetime).ToUnixTimeMilliseconds();
        public class Result
        {
            [JsonPropertyName("access_token")]
            public string AccessToken { get; set; } = string.Empty;
            public long ExpiredAt { get; set; }
        }
    }
}