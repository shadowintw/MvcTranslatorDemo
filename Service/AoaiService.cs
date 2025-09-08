using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace MvcTranslatorDemo.Services
{
    public class AoaiService
    {
        private readonly HttpClient _http;

        private readonly string _endpointBase = null!;
        private readonly string _chatDeployment = null!;
        private readonly string _apiKey = null!;
        private readonly string _chatApiVersion = null!;

        private readonly string _whisperDeployment = null!;
        private readonly string _audioApiVersion = null!;

        public AoaiService(HttpClient http, IConfiguration config)
        {
            _http = http;

            _endpointBase = (config["AzureOpenAI:Endpoint"]
                             ?? throw new InvalidOperationException("缺少 AzureOpenAI:Endpoint"))
                             .TrimEnd('/') + "/";

            _chatDeployment = config["AzureOpenAI:Deployment"]
                              ?? throw new InvalidOperationException("缺少 AzureOpenAI:Deployment");

            _apiKey = config["AzureOpenAI:Key"]
                      ?? throw new InvalidOperationException("缺少 AzureOpenAI:Key");

            _chatApiVersion = string.IsNullOrWhiteSpace(config["AzureOpenAI:ApiVersion"])
                ? "2024-02-15-preview"
                : config["AzureOpenAI:ApiVersion"]!;

            _whisperDeployment = config["AzureOpenAI:WhisperDeployment"]
                                 ?? throw new InvalidOperationException("缺少 AzureOpenAI:WhisperDeployment");

            _audioApiVersion = string.IsNullOrWhiteSpace(config["AzureOpenAI:AudioApiVersion"])
                ? "2024-02-15-preview"
                : config["AzureOpenAI:AudioApiVersion"]!;
        }

        // --- Chat Completions（一次對話） ---
        private async Task<string> ChatOnceAsync(string systemPrompt, string userPrompt, int maxTokens = 500)
        {
            var url = $"{_endpointBase}openai/deployments/{_chatDeployment}/chat/completions?api-version={_chatApiVersion}";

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
                throw new InvalidOperationException($"AOAI Chat 失敗：{resp.StatusCode} - {body}");

            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.GetProperty("choices")[0]
                                  .GetProperty("message")
                                  .GetProperty("content")
                                  .GetString() ?? "";
        }

        // 任意語言 -> 繁中
        public Task<string> TranslateToChineseAsync(string input, string sourceLang)
        {
            var sys = "你是一個專業且嚴謹的翻譯助手，只輸出翻譯結果，不要額外解釋或加格式。";
            var usr = $"請將以下{sourceLang}文字翻譯成繁體中文：\n\n{input}";
            return ChatOnceAsync(sys, usr);
        }

        // 繁中 -> 指定語言
        public Task<string> TranslateFromChineseAsync(string input, string targetLang)
        {
            var sys = "你是一個專業且嚴謹的翻譯助手，只輸出翻譯結果，不要額外解釋或加格式。";
            var usr = $"請將以下繁體中文翻譯成{targetLang}：\n\n{input}";
            return ChatOnceAsync(sys, usr);
        }

        // Whisper：語音 -> 文字
        // 新增在 AoaiService.cs 最上方（namespace 內）
        public record TranscriptionResult(string Text, string Language);

        public async Task<TranscriptionResult> TranscribeAsync(byte[] audioBytes, string fileName)
        {
            var url = $"{_endpointBase}openai/deployments/{_whisperDeployment}/audio/transcriptions?api-version={_audioApiVersion}";

            using var form = new MultipartFormDataContent();
            var file = new ByteArrayContent(audioBytes);
            file.Headers.ContentType = new MediaTypeHeaderValue(GetMime(fileName));
            form.Add(file, "file", fileName);

            // 由 json -> verbose_json，拿到 language 等附加欄位
            form.Add(new StringContent("verbose_json"), "response_format");

            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            req.Headers.Add("api-key", _apiKey);
            req.Content = form;

            using var resp = await _http.SendAsync(req);
            var text = await resp.Content.ReadAsStringAsync();
            if (!resp.IsSuccessStatusCode)
                throw new InvalidOperationException($"AOAI Whisper 失敗：{resp.StatusCode} - {text}");

            using var doc = JsonDocument.Parse(text);
            var transcript = doc.RootElement.GetProperty("text").GetString() ?? "";
            var lang = doc.RootElement.TryGetProperty("language", out var langEl) ? (langEl.GetString() ?? "") : "";

            return new TranscriptionResult(transcript, lang);
        }

        // （選用）把 ISO 語言碼轉成人看得懂的名稱
        public static string HumanizeLang(string code) => (code ?? "").ToLowerInvariant() switch
        {
            "en" => "English",
            "ja" => "Japanese",
            "ko" => "Korean",
            "zh" => "Chinese",
            "fr" => "French",
            "de" => "German",
            "es" => "Spanish",
            "th" => "Thai",
            "vi" => "Vietnamese",
            _ => ""
        };


        private static string GetMime(string fileName)
        {
            return Path.GetExtension(fileName).ToLowerInvariant() switch
            {
                ".wav" => "audio/wav",
                ".mp3" => "audio/mpeg",
                ".m4a" => "audio/mp4",
                ".ogg" => "audio/ogg",
                ".webm" => "audio/webm",
                _ => "application/octet-stream"
            };
        }
    }
}
