using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.Json;

namespace RadioButtons
{
    public class CurrencyConverter
    {
        private readonly HttpClient _httpClient;
        private readonly CurrencyStorage _storage;

        // Moedas exibidas nos Pickers. Para aceitar mais moedas,
        // basta incluir o código (ISO 4217) nesta lista.
        public static readonly IReadOnlyList<string> SupportedCurrencies = new List<string>
        {
            "BRL", "USD", "EUR", "GBP", "JPY", "ARS",
            "CAD", "AUD", "CHF", "CNY", "MXN", "CLP", "UYU", "PYG"
        };

        // Moedas base que têm cotação baixada e salva em arquivo (3 arquivos).
        private static readonly string[] BaseCurrencies = { "USD", "BRL", "EUR" };

        private readonly Dictionary<string, CurrencyRates> _rates = new();

        public CurrencyRates ratesUSD;
        public string USDtoEUR;
        public string USDtoBRL;


        public CurrencyRates ratesBRL;
        public string BRLtoUSD;
        public string BRLtoEUR;


        public CurrencyRates ratesEUR;
        public string EURtoBRL;
        public string EURtoUSD;

        // Task que termina quando as cotações foram carregadas (online ou do arquivo).
        public Task InitializationTask { get; }

        // true se alguma cotação veio dos arquivos salvos (modo offline).
        public bool UsingCachedData { get; private set; }

        // true se existe ao menos a cotação em USD (usada como base de conversão).
        public bool IsReady => _rates.ContainsKey("USD");

        public CurrencyConverter()
        {
            _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            _storage = new CurrencyStorage();

            InitializationTask = GetAllCurrencyRates();
        }

        public async Task<CurrencyRates> GetRatesAsync(string baseCurrency)
        {
            string? jsonString = null;

            // 1. Tenta buscar online e salvar o JSON no dispositivo
            try
            {
                var url = $"https://open.er-api.com/v6/latest/{baseCurrency}";

                HttpResponseMessage response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();

                jsonString = await response.Content.ReadAsStringAsync();

                var rates = JsonSerializer.Deserialize<CurrencyRates>(jsonString);

                if (rates?.rates != null)
                {
                    await _storage.SaveAsync(baseCurrency, jsonString);
                    return rates;
                }
            }
            catch (Exception)
            {
                // Sem internet ou API fora do ar: cai para o arquivo salvo.
            }

            // 2. Offline: lê o último JSON salvo no dispositivo
            try
            {
                jsonString = await _storage.ReadAsync(baseCurrency);

                if (jsonString != null)
                {
                    var cached = JsonSerializer.Deserialize<CurrencyRates>(jsonString);

                    if (cached?.rates != null)
                    {
                        UsingCachedData = true;
                        return cached;
                    }
                }
            }
            catch (Exception)
            {
            }

            throw new Exception($"Falha ao obter as cotações de {baseCurrency} (sem internet e sem dados salvos).");
        }

        private async Task GetAllCurrencyRates()
        {
            foreach (string currency in BaseCurrencies)
            {
                try
                {
                    _rates[currency] = await GetRatesAsync(currency);
                }
                catch (Exception)
                {
                    // Mantém as demais moedas funcionando.
                }
            }

            _rates.TryGetValue("USD", out ratesUSD);
            _rates.TryGetValue("BRL", out ratesBRL);
            _rates.TryGetValue("EUR", out ratesEUR);
        }

        public decimal ConvertValue(decimal amount, string from, string to)
        {
            if (from == to)
                return amount;

            // 1. Cotação direta, se a moeda de origem for uma das moedas base
            if (_rates.TryGetValue(from, out var fromRates) &&
                fromRates.rates.TryGetValue(to, out decimal direct))
                return amount * direct;

            // 2. Qualquer outra moeda: conversão cruzada usando o USD como ponte
            if (_rates.TryGetValue("USD", out var usd) &&
                usd.rates.TryGetValue(from, out decimal usdToFrom) &&
                usd.rates.TryGetValue(to, out decimal usdToTo) &&
                usdToFrom != 0)
                return amount * usdToTo / usdToFrom;

            throw new InvalidOperationException($"Cotação indisponível para {from} → {to}.");
        }
    }
}
