using System.Net.Http;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace MvcTranslatorDemo.Services
{
    public class AoaiService
    {
        private readonly HttpClient _http;
        private readonly string _endpointBase;
        private readonly string _deployment;
        private readonly string _apiKey;
        private readonly string _apiVersion;

        public AoaiService(HttpClient http, IConfiguration config)
        {
            _http = http;

            _endpointBase = (config["AzureOpenAI:Endpoint"] ?? throw new InvalidOperationException(
                "缺少 AzureOpenAI:Endpoint（請在 VS 的『管理使用者密碼』設定）")).TrimEnd('/') + "/";

            _deployment = config["AzureOpenAI:Deployment"] ?? throw new InvalidOperationException(
                "缺少 AzureOpenAI:Deployment（請在 VS 的『管理使用者密碼』設定）");

            _apiKey = config["AzureOpenAI:Key"] ?? throw new InvalidOperationException(
                "缺少 AzureOpenAI:Key（請在 VS 的『管理使用者密碼』設定）");

            // 可在 secrets.json 設定 AzureOpenAI:ApiVersion；未設定就用這個預設值
            _apiVersion = string.IsNullOrWhiteSpace(config["AzureOpenAI:ApiVersion"])
                ? "2024-02-15-preview"
                : config["AzureOpenAI:ApiVersion"]!;
        }

        private async Task<string> ChatOnceAsync(string systemPrompt, string userPrompt, int maxTokens = 500)
        {
            var url = $"{_endpointBase}openai/deployments/{_deployment}/chat/completions?api-version={_apiVersion}";

            var payload = new
            {
                messages = new object[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user",   content = userPrompt }
                },
                temperature = 0.2,
                max_tokens = maxTokens
            };

            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            req.Headers.Add("api-key", _apiKey);
            req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var resp = await _http.SendAsync(req);
            var body = await resp.Content.ReadAsStringAsync();

            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"AOAI 呼叫失敗：{resp.StatusCode} - {body}");
            }

            using var doc = JsonDocument.Parse(body);
            var content = doc.RootElement
                             .GetProperty("choices")[0]
                             .GetProperty("message")
                             .GetProperty("content")
                             .GetString();
            return content ?? string.Empty;
        }

        public Task<string> TranslateToChineseAsync(string input, string sourceLang)
        {
            string sys = "你是一個專業且嚴謹的翻譯助手，只輸出翻譯結果，不要額外解釋或加格式。";
            string usr = $"請將以下{sourceLang}文字翻譯成繁體中文：\n\n{input}";
            return ChatOnceAsync(sys, usr);
        }

        public Task<string> TranslateFromChineseAsync(string input, string targetLang)
        {
            string sys = "你是一個專業且嚴謹的翻譯助手，只輸出翻譯結果，不要額外解釋或加格式。";
            string usr = $"請將以下繁體中文翻譯成{targetLang}：\n\n{input}";
            return ChatOnceAsync(sys, usr);
        }
    }
}
