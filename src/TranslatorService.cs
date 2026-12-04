using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace WowChatTranslator
{
    public class TranslationOutcome
    {
        public string TranslatedText { get; set; }
        public List<SuggestedReply> Replies { get; set; }
        public string ProviderUsed { get; set; }
        public string ErrorMessage { get; set; }

        public TranslationOutcome()
        {
            TranslatedText = "";
            Replies = new List<SuggestedReply>();
            ProviderUsed = "";
            ErrorMessage = "";
        }
    }

    public class TranslatorService : IDisposable
    {
        private readonly HttpClient _http;
        private readonly Dictionary<string, string> _cache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Queue<string> _cacheOrder = new Queue<string>();
        private const int MaxCacheEntries = 300;

        public TranslatorService()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            _http = new HttpClient();
            _http.Timeout = TimeSpan.FromSeconds(10);
            _http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
        }

        public async Task<TranslationOutcome> TranslateIncomingAsync(string text, AppConfig config)
        {
            var outcome = new TranslationOutcome();
            if (string.IsNullOrWhiteSpace(text)) return outcome;

            string provider = (config.TranslationProvider ?? "free").Trim().ToLowerInvariant();
            string src = string.IsNullOrEmpty(config.SourceLang) ? "en" : config.SourceLang;
            string dst = string.IsNullOrEmpty(config.TargetLang) ? "es" : config.TargetLang;

            // Respuestas rápidas instantáneas base (se reemplazan si la IA genera mejores)
            outcome.Replies = WowGlossary.GenerateContextualReplies(text);

            try
            {
                if (provider == "gemini" && !string.IsNullOrWhiteSpace(config.ApiKey))
                {
                    await TranslateWithGeminiAsync(text, src, dst, config, outcome).ConfigureAwait(false);
                    if (!string.IsNullOrWhiteSpace(outcome.TranslatedText)) return outcome;
                }
                else if (provider == "openai_compatible" && !string.IsNullOrWhiteSpace(config.CustomEndpoint))
                {
                    await TranslateWithOpenAiCompatibleAsync(text, src, dst, config, outcome).ConfigureAwait(false);
                    if (!string.IsNullOrWhiteSpace(outcome.TranslatedText)) return outcome;
                }

                // Modo gratuito por defecto (o fallback si falló la API configurada)
                string prepared = (config.UseWowGlossary && src.StartsWith("en", StringComparison.OrdinalIgnoreCase))
                    ? WowGlossary.PreprocessEnglish(text)
                    : text;

                string translated = await TranslateFreeWithCacheAsync(prepared, src, dst).ConfigureAwait(false);
                if (config.UseWowGlossary && dst.StartsWith("es", StringComparison.OrdinalIgnoreCase))
                {
                    translated = WowGlossary.PostprocessSpanish(translated);
                }

                outcome.TranslatedText = translated;
                outcome.ProviderUsed = "free";
            }
            catch (Exception ex)
            {
                outcome.ErrorMessage = ex.Message;
                outcome.TranslatedText = "[Error de traducción] " + text;
            }

            return outcome;
        }

        /// <summary>
        /// Traduce una respuesta escrita por el jugador en español a inglés natural de WoW.
        /// </summary>
        public async Task<string> TranslateReplyToEnglishAsync(string spanishText, AppConfig config)
        {
            if (string.IsNullOrWhiteSpace(spanishText)) return "";

            string src = string.IsNullOrEmpty(config.TargetLang) ? "es" : config.TargetLang;
            string dst = string.IsNullOrEmpty(config.SourceLang) ? "en" : config.SourceLang;
            string provider = (config.TranslationProvider ?? "free").Trim().ToLowerInvariant();

            try
            {
                if (provider == "gemini" && !string.IsNullOrWhiteSpace(config.ApiKey))
                {
                    string prompt = "Translate this World of Warcraft player chat reply into short, natural gamer English (use WoW slang naturally if appropriate). Output ONLY the translated English sentence, nothing else: " + spanishText;
                    string res = await CallGeminiRawAsync(prompt, config.ApiKey, string.IsNullOrWhiteSpace(config.CustomModel) ? "gemini-2.5-flash" : config.CustomModel).ConfigureAwait(false);
                    if (!string.IsNullOrWhiteSpace(res)) return res.Trim().Trim('"');
                }
                else if (provider == "openai_compatible" && !string.IsNullOrWhiteSpace(config.CustomEndpoint))
                {
                    string prompt = "Translate this World of Warcraft chat reply into short, natural gamer English. Return ONLY the English text: " + spanishText;
                    string res = await CallOpenAiCompatibleRawAsync(prompt, config).ConfigureAwait(false);
                    if (!string.IsNullOrWhiteSpace(res)) return res.Trim().Trim('"');
                }

                return await TranslateFreeWithCacheAsync(spanishText, src, dst).ConfigureAwait(false);
            }
            catch
            {
                return spanishText;
            }
        }

        private async Task<string> TranslateFreeWithCacheAsync(string text, string src, string dst)
        {
            string cacheKey = src + "|" + dst + "|" + text.Trim();
            lock (_cache)
            {
                string cached;
                if (_cache.TryGetValue(cacheKey, out cached))
                {
                    return cached;
                }
            }

            string translated = null;
            bool googleFailed = false;
            try
            {
                translated = await CallGoogleTranslateFreeAsync(text, src, dst).ConfigureAwait(false);
            }
            catch
            {
                googleFailed = true;
            }

            if (googleFailed || string.IsNullOrWhiteSpace(translated))
            {
                // Intentar respaldo con MyMemory
                translated = await CallMyMemoryFreeAsync(text, src, dst).ConfigureAwait(false);
            }

            if (string.IsNullOrWhiteSpace(translated))
            {
                translated = text;
            }

            lock (_cache)
            {
                if (!_cache.ContainsKey(cacheKey))
                {
                    _cache[cacheKey] = translated;
                    _cacheOrder.Enqueue(cacheKey);
                    while (_cacheOrder.Count > MaxCacheEntries)
                    {
                        string oldest = _cacheOrder.Dequeue();
                        _cache.Remove(oldest);
                    }
                }
            }

            return translated;
        }

        private async Task<string> CallGoogleTranslateFreeAsync(string text, string src, string dst)
        {
            string url = string.Format(
                "https://translate.googleapis.com/translate_a/single?client=gtx&sl={0}&tl={1}&dt=t&q={2}",
                Uri.EscapeDataString(src),
                Uri.EscapeDataString(dst),
                Uri.EscapeDataString(text));

            string body = await _http.GetStringAsync(url).ConfigureAwait(false);
            return ParseGoogleTranslateArray(body);
        }

        private async Task<string> CallMyMemoryFreeAsync(string text, string src, string dst)
        {
            string url = string.Format(
                "https://api.mymemory.translated.net/get?q={0}&langpair={1}|{2}",
                Uri.EscapeDataString(text),
                Uri.EscapeDataString(src),
                Uri.EscapeDataString(dst));

            string body = await _http.GetStringAsync(url).ConfigureAwait(false);
            Match m = Regex.Match(body, "\"translatedText\"\\s*:\\s*\"(?<t>(?:\\\\.|[^\"\\\\])*)\"");
            if (m.Success)
            {
                return UnescapeJsonString(m.Groups["t"].Value);
            }
            return text;
        }

        private async Task TranslateWithGeminiAsync(string text, string src, string dst, AppConfig config, TranslationOutcome outcome)
        {
            string model = string.IsNullOrWhiteSpace(config.CustomModel) ? "gemini-2.5-flash" : config.CustomModel.Trim();
            string prompt =
                "You are a World of Warcraft real-time chat translator. " +
                "Translate the following WoW chat message from " + src + " to natural gamer " + dst + " (keep WoW terms like tank, healer, pull, wipe, cooldowns, Mythic+, Bloodlust->Ansia de sangre). " +
                "Also suggest 2 short, practical English replies the player could send back. " +
                "Reply STRICTLY in this 3-line format without markdown:\n" +
                "TRANS: <translation>\n" +
                "R1: <english reply 1> | <short spanish meaning>\n" +
                "R2: <english reply 2> | <short spanish meaning>\n\n" +
                "Message: " + text;

            string raw = await CallGeminiRawAsync(prompt, config.ApiKey.Trim(), model).ConfigureAwait(false);
            ParseStructuredAiResponse(raw, outcome, "gemini");
        }

        private async Task<string> CallGeminiRawAsync(string prompt, string apiKey, string model)
        {
            string url = string.Format(
                "https://generativelanguage.googleapis.com/v1beta/models/{0}:generateContent?key={1}",
                Uri.EscapeDataString(model),
                Uri.EscapeDataString(apiKey));

            string payload = "{\"contents\":[{\"parts\":[{\"text\":\"" + EscapeJsonString(prompt) + "\"}]}]}";
            using (var content = new StringContent(payload, Encoding.UTF8, "application/json"))
            {
                HttpResponseMessage resp = await _http.PostAsync(url, content).ConfigureAwait(false);
                resp.EnsureSuccessStatusCode();
                string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                Match m = Regex.Match(json, "\"text\"\\s*:\\s*\"(?<t>(?:\\\\.|[^\"\\\\])*)\"");
                return m.Success ? UnescapeJsonString(m.Groups["t"].Value) : "";
            }
        }

        private async Task TranslateWithOpenAiCompatibleAsync(string text, string src, string dst, AppConfig config, TranslationOutcome outcome)
        {
            string prompt =
                "Translate this World of Warcraft chat message from " + src + " to natural gamer " + dst + " and suggest 2 short English replies. " +
                "Respond STRICTLY in 3 lines:\n" +
                "TRANS: <translation>\n" +
                "R1: <english reply 1> | <spanish hint>\n" +
                "R2: <english reply 2> | <spanish hint>\n\n" +
                "Message: " + text;

            string raw = await CallOpenAiCompatibleRawAsync(prompt, config).ConfigureAwait(false);
            ParseStructuredAiResponse(raw, outcome, "local/openai");
        }

        private async Task<string> CallOpenAiCompatibleRawAsync(string prompt, AppConfig config)
        {
            string model = string.IsNullOrWhiteSpace(config.CustomModel) ? "llama3.2:3b" : config.CustomModel.Trim();
            string payload = "{\"model\":\"" + EscapeJsonString(model) +
                "\",\"temperature\":0.2,\"messages\":[{\"role\":\"user\",\"content\":\"" + EscapeJsonString(prompt) + "\"}]}";

            using (var req = new HttpRequestMessage(HttpMethod.Post, config.CustomEndpoint.Trim()))
            {
                if (!string.IsNullOrWhiteSpace(config.ApiKey))
                {
                    req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + config.ApiKey.Trim());
                }
                req.Content = new StringContent(payload, Encoding.UTF8, "application/json");
                HttpResponseMessage resp = await _http.SendAsync(req).ConfigureAwait(false);
                resp.EnsureSuccessStatusCode();
                string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                Match m = Regex.Match(json, "\"content\"\\s*:\\s*\"(?<t>(?:\\\\.|[^\"\\\\])*)\"");
                return m.Success ? UnescapeJsonString(m.Groups["t"].Value) : "";
            }
        }

        private static void ParseStructuredAiResponse(string raw, TranslationOutcome outcome, string providerName)
        {
            if (string.IsNullOrWhiteSpace(raw)) return;
            var aiReplies = new List<SuggestedReply>();
            string[] lines = raw.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string line in lines)
            {
                string trimmed = line.Trim();
                if (trimmed.StartsWith("TRANS:", StringComparison.OrdinalIgnoreCase))
                {
                    outcome.TranslatedText = trimmed.Substring(6).Trim();
                    outcome.ProviderUsed = providerName;
                }
                else if (trimmed.StartsWith("R1:", StringComparison.OrdinalIgnoreCase) ||
                         trimmed.StartsWith("R2:", StringComparison.OrdinalIgnoreCase) ||
                         trimmed.StartsWith("R3:", StringComparison.OrdinalIgnoreCase))
                {
                    string part = trimmed.Substring(3).Trim();
                    int sep = part.IndexOf('|');
                    if (sep > 0)
                    {
                        string en = part.Substring(0, sep).Trim();
                        string es = part.Substring(sep + 1).Trim();
                        if (en.Length > 0) aiReplies.Add(new SuggestedReply(en, es));
                    }
                    else if (part.Length > 0)
                    {
                        aiReplies.Add(new SuggestedReply(part, ""));
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(outcome.TranslatedText))
            {
                outcome.TranslatedText = lines[0].Trim();
                outcome.ProviderUsed = providerName;
            }

            if (aiReplies.Count > 0)
            {
                outcome.Replies = aiReplies;
            }
        }

        /// <summary>
        /// Extrae de forma segura todos los segmentos traducidos del arreglo JSON de Google Translate gtx.
        /// Formato: [[["hola","hello",null,null,10],[" mundo"," world",...]],null,"en",...]
        /// </summary>
        public static string ParseGoogleTranslateArray(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return "";
            var sb = new StringBuilder();

            // Encontrar el primer subarray [[...]]
            int i = 0;
            while (i < json.Length && json[i] != '[') i++;
            i++; // entrar al nivel 1
            while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
            if (i >= json.Length || json[i] != '[') return "";
            i++; // entrar al nivel 2 (lista de segmentos)

            while (i < json.Length)
            {
                while (i < json.Length && (char.IsWhiteSpace(json[i]) || json[i] == ',')) i++;
                if (i >= json.Length || json[i] == ']') break;
                if (json[i] != '[') break;
                i++; // entrar a un segmento ["traducido", "original", ...]

                while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
                if (i < json.Length && json[i] == '"')
                {
                    string segment = ReadJsonString(json, ref i);
                    sb.Append(segment);
                }

                // Saltar el resto de este segmento hasta su ']'
                int depth = 1;
                while (i < json.Length && depth > 0)
                {
                    if (json[i] == '"')
                    {
                        ReadJsonString(json, ref i);
                        continue;
                    }
                    if (json[i] == '[') depth++;
                    else if (json[i] == ']') depth--;
                    i++;
                }
            }

            return sb.ToString().Trim();
        }

        private static string ReadJsonString(string s, ref int idx)
        {
            if (idx >= s.Length || s[idx] != '"') return "";
            idx++; // saltar comilla inicial
            var sb = new StringBuilder();
            while (idx < s.Length)
            {
                char c = s[idx++];
                if (c == '"') break;
                if (c == '\\' && idx < s.Length)
                {
                    char next = s[idx++];
                    switch (next)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (idx + 4 <= s.Length)
                            {
                                string hex = s.Substring(idx, 4);
                                int code;
                                if (int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out code))
                                {
                                    sb.Append((char)code);
                                }
                                idx += 4;
                            }
                            break;
                        default: sb.Append(next); break;
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private static string EscapeJsonString(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\")
                    .Replace("\"", "\\\"")
                    .Replace("\r", "\\r")
                    .Replace("\n", "\\n")
                    .Replace("\t", "\\t");
        }

        private static string UnescapeJsonString(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            int idx = 0;
            return ReadJsonString("\"" + s + "\"", ref idx);
        }

        public void Dispose()
        {
            _http.Dispose();
        }
    }
}
