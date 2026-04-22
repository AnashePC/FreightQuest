namespace FreightQuest.Web.Services
{
    // ── Strategy Pattern ─────────────────────────────────────────────────────
    // ICurrencyStrategy defines the contract for any conversion algorithm.
    // CurrencyService holds a reference to the interface and delegates
    // the conversion to whichever strategy is injected.
    // Swapping from live API to fallback requires zero changes to CurrencyService.

    public interface ICurrencyStrategy
    {
        Task<decimal> GetUsdToZarRateAsync();
    }

    // ConcreteStrategy 1: calls the live ExchangeRate-API
    public class ExchangeRateApiStrategy : ICurrencyStrategy
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<ExchangeRateApiStrategy> _logger;

        // Free tier — no API key required for this endpoint
        private const string ApiUrl = "https://open.er-api.com/v6/latest/USD";

        public ExchangeRateApiStrategy(HttpClient httpClient, ILogger<ExchangeRateApiStrategy> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<decimal> GetUsdToZarRateAsync()
        {
            var response = await _httpClient.GetFromJsonAsync<ExchangeRateResponse>(ApiUrl);

            if (response?.Rates == null || !response.Rates.TryGetValue("ZAR", out var rate))
                throw new InvalidOperationException("ZAR rate not found in API response.");

            _logger.LogInformation("Live USD/ZAR rate: {Rate}", rate);
            return rate;
        }
    }

    // ConcreteStrategy 2: fallback with a hardcoded rate if the API is down
    public class FallbackRateStrategy : ICurrencyStrategy
    {
        private readonly ILogger<FallbackRateStrategy> _logger;
        private const decimal FallbackRate = 18.50m; // approximate rate

        public FallbackRateStrategy(ILogger<FallbackRateStrategy> logger)
        {
            _logger = logger;
        }

        public async Task<decimal> GetUsdToZarRateAsync()
        {
            _logger.LogWarning("Using fallback USD/ZAR rate of {Rate}", FallbackRate);
            return await Task.FromResult(FallbackRate);
        }
    }

    // Response shape from open.er-api.com
    public class ExchangeRateResponse
    {
        public Dictionary<string, decimal> Rates { get; set; } = new();
    }

    // ── Context ──────────────────────────────────────────────────────────────
    // CurrencyService holds an ICurrencyStrategy reference.
    // It never knows which concrete strategy it is using.

    public interface ICurrencyService
    {
        Task<decimal> GetRateAsync();
        Task<decimal> ConvertUsdToZarAsync(decimal usdAmount);
        void SetStrategy(ICurrencyStrategy strategy);
    }

    public class CurrencyService : ICurrencyService
    {
        private ICurrencyStrategy _strategy;
        private readonly ILogger<CurrencyService> _logger;

        public CurrencyService(ICurrencyStrategy strategy, ILogger<CurrencyService> logger)
        {
            _strategy = strategy;
            _logger = logger;
        }

        // Allows runtime swap — e.g. swap to fallback if live API throws
        public void SetStrategy(ICurrencyStrategy strategy)
        {
            _strategy = strategy;
        }

        public async Task<decimal> GetRateAsync()
        {
            try
            {
                return await _strategy.GetUsdToZarRateAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Primary currency strategy failed. Switching to fallback.");
                // Strategy pattern swap at runtime
                _strategy = new FallbackRateStrategy(
                    LoggerFactory.Create(b => b.AddConsole())
                               .CreateLogger<FallbackRateStrategy>());
                return await _strategy.GetUsdToZarRateAsync();
            }
        }

        public async Task<decimal> ConvertUsdToZarAsync(decimal usdAmount)
        {
            var rate = await GetRateAsync();
            return Math.Round(usdAmount * rate, 2);
        }
    }
}
