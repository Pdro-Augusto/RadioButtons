using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Maui.Storage;

namespace RadioButtons
{
    /// 
    /// Salva e lê as cotações no armazenamento do dispositivo,
    /// em arquivos de texto contendo a string JSON retornada pela API.
    /// Um arquivo para cada moeda base (ex.: rates_USD.json).
    /// Permite que o aplicativo funcione Online e Offline.
    /// 
    public class CurrencyStorage
    {
        private readonly string _directory;

        public CurrencyStorage()
        {
            _directory = FileSystem.AppDataDirectory;
        }

        private string GetFilePath(string baseCurrency)
            => Path.Combine(_directory, $"rates_{baseCurrency.ToUpperInvariant()}.json");

        /// Salva a string JSON da cotação da moeda base no dispositivo.
        public async Task SaveAsync(string baseCurrency, string json)
        {
            await File.WriteAllTextAsync(GetFilePath(baseCurrency), json);
        }

        /// 
        /// Lê a string JSON salva da moeda base.
        /// Retorna null se ainda não existir arquivo salvo.
        /// 
        public async Task<string?> ReadAsync(string baseCurrency)
        {
            string path = GetFilePath(baseCurrency);

            if (!File.Exists(path))
                return null;

            return await File.ReadAllTextAsync(path);
        }

        /// Salva o JSON de todas as moedas (chave = moeda base).
        public async Task SaveAllAsync(Dictionary<string, string> jsonByCurrency)
        {
            foreach (var item in jsonByCurrency)
                await SaveAsync(item.Key, item.Value);
        }

        /// Lê o JSON de todas as moedas informadas que tenham arquivo salvo.
        public async Task<Dictionary<string, string>> ReadAllAsync(IEnumerable<string> baseCurrencies)
        {
            var result = new Dictionary<string, string>();

            foreach (string currency in baseCurrencies)
            {
                string? json = await ReadAsync(currency);
                if (json != null)
                    result[currency] = json;
            }

            return result;
        }
    }
}
