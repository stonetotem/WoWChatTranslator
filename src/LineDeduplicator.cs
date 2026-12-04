using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace WowChatTranslator
{
    public class ParsedChatLine
    {
        public string RawLine { get; set; }
        public string ChannelTag { get; set; }
        public string Speaker { get; set; }
        public string Body { get; set; }
    }

    /// <summary>
    /// Agrupa líneas partidas del chat de WoW, separa canal/jugador/mensaje y filtra duplicados
    /// (incluso con pequeñas variaciones de 1-2 caracteres por OCR).
    /// </summary>
    public class LineDeduplicator
    {
        private class SeenEntry
        {
            public string Normalized;
            public DateTime LastSeenUtc;
        }

        private readonly List<SeenEntry> _recentEntries = new List<SeenEntry>();
        private readonly int _maxHistory;

        // Ejemplos típicos de WoW:
        // [Party] [Tankzor]: ready for boss?
        // [2. Trade] [Goblinx]: WTS +10 key
        // 18:24 [Guild] [Elune]: anyone for M+?
        // [Tankzor] whispers: inv pls
        // Tankzor says: wait a sec
        private static readonly Regex RxBracketChat = new Regex(
            @"^(?:\d{1,2}:\d{2}(?::\d{2})?\s*)?(?:\[(?<chan>[^\]]{1,26})\]\s*)?\[(?<speaker>[^\]]{2,32})\](?:\s*(?<verb>says|whispers|yells|dice|susurra|grita))?\s*[:：]\s*(?<body>.+)$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex RxPlainSpeaker = new Regex(
            @"^(?:\d{1,2}:\d{2}(?::\d{2})?\s*)?(?<speaker>[A-Za-zÀ-ÿ][A-Za-zÀ-ÿ0-9\-]{1,24})\s+(?<verb>says|whispers|yells)\s*[:：]\s*(?<body>.+)$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex RxSimpleColon = new Regex(
            @"^(?:\d{1,2}:\d{2}(?::\d{2})?\s*)?(?<speaker>[A-Za-zÀ-ÿ][A-Za-zÀ-ÿ0-9_\-\[\]]{1,24})\s*[:：]\s*(?<body>.+)$",
            RegexOptions.Compiled);

        // Permite espacios dentro del canal (ej. [2. Trade], [1. General], [Party Leader], [Raid Leader])
        private static readonly Regex RxLineStarter = new Regex(
            @"^(?:\d{1,2}:\d{2}|\[[^\]\r\n]{1,26}|[A-Za-zÀ-ÿ][A-Za-zÀ-ÿ0-9\-]{1,20}\s+(?:says|whispers|yells):|[A-Za-zÀ-ÿ][A-Za-zÀ-ÿ0-9\-]{1,20}:)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex RxBrokenCloseBracket = new Regex(
            @"\[([A-Za-zÀ-ÿ0-9\.\-\s]{1,26}?)[lI1\|](?=[\s:：])",
            RegexOptions.Compiled);

        private static readonly Regex RxOcrLfm = new Regex(@"\bIf([mgw])\b", RegexOptions.Compiled);
        private static readonly Regex RxOcrPls = new Regex(@"\b[pP][I1]s\b|\bPIS\b", RegexOptions.Compiled);
        private static readonly Regex RxOcrRdy = new Regex(@"\brdy[7Q]\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex RxOcrParty = new Regex(@"\[Patty\]", RegexOptions.Compiled);

        public LineDeduplicator(int maxHistory = 60)
        {
            _maxHistory = maxHistory;
        }

        public void Clear()
        {
            _recentEntries.Clear();
        }

        public List<ParsedChatLine> ExtractNewMessages(List<string> rawOcrLines)
        {
            var results = new List<ParsedChatLine>();
            if (rawOcrLines == null || rawOcrLines.Count == 0) return results;

            // 1. Reconstruir líneas que WoW dividió en 2 renglones
            var merged = MergeWrappedLines(rawOcrLines);

            // 2. Filtrar ruido y duplicados
            foreach (string raw in merged)
            {
                string cleaned = CleanOcrArtifacts(raw);
                if (cleaned.Length < 2) continue;

                ParsedChatLine parsed = ParseLine(cleaned);
                if (string.IsNullOrWhiteSpace(parsed.Body) || parsed.Body.Length < 2) continue;

                // Ignorar líneas que son solo números/símbolos sin letras (ruido de UI)
                if (!ContainsLetters(parsed.Body)) continue;

                string norm = NormalizeForComparison(parsed.Speaker + " " + parsed.Body);
                if (norm.Length < 2) continue;

                if (IsDuplicate(norm)) continue;

                Remember(norm);
                results.Add(parsed);
            }

            return results;
        }

        private static List<string> MergeWrappedLines(List<string> lines)
        {
            var merged = new List<string>();
            foreach (string l in lines)
            {
                string trimmed = l.Trim();
                if (trimmed.Length == 0) continue;

                bool looksLikeNewMessage = RxLineStarter.IsMatch(trimmed);
                if (!looksLikeNewMessage && merged.Count > 0 && merged[merged.Count - 1].Length < 180)
                {
                    merged[merged.Count - 1] = merged[merged.Count - 1] + " " + trimmed;
                }
                else
                {
                    merged.Add(trimmed);
                }
            }
            return merged;
        }

        public static ParsedChatLine ParseLine(string line)
        {
            var parsed = new ParsedChatLine
            {
                RawLine = line,
                ChannelTag = "",
                Speaker = "",
                Body = line
            };

            Match m = RxBracketChat.Match(line);
            if (m.Success)
            {
                parsed.ChannelTag = m.Groups["chan"].Value.Trim();
                parsed.Speaker = m.Groups["speaker"].Value.Trim();
                string verb = m.Groups["verb"].Value.Trim();
                if (string.IsNullOrEmpty(parsed.ChannelTag) && !string.IsNullOrEmpty(verb))
                {
                    parsed.ChannelTag = verb;
                }
                parsed.Body = m.Groups["body"].Value.Trim();
                return parsed;
            }

            m = RxPlainSpeaker.Match(line);
            if (m.Success)
            {
                parsed.ChannelTag = m.Groups["verb"].Value.Trim();
                parsed.Speaker = m.Groups["speaker"].Value.Trim();
                parsed.Body = m.Groups["body"].Value.Trim();
                return parsed;
            }

            m = RxSimpleColon.Match(line);
            if (m.Success)
            {
                string sp = m.Groups["speaker"].Value.Trim('[', ']');
                string body = m.Groups["body"].Value.Trim();
                if (body.Length >= 2)
                {
                    parsed.Speaker = sp;
                    parsed.Body = body;
                }
            }

            return parsed;
        }

        private static string CleanOcrArtifacts(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            string cleaned = s.Replace("  ", " ").Trim();
            // Corregir corchetes de cierre ']' que OCR lee frecuentemente como 'l', 'I', '1' o '|' en WoW
            cleaned = RxBrokenCloseBracket.Replace(cleaned, "[$1]");
            // Corregir 'Ifm' / 'Ifg' -> 'lfm' / 'lfg', 'PIS' -> 'pls', 'rdy7' -> 'rdy?', '[Patty]' -> '[Party]'
            cleaned = RxOcrLfm.Replace(cleaned, "lf$1");
            cleaned = RxOcrPls.Replace(cleaned, "pls");
            cleaned = RxOcrRdy.Replace(cleaned, "rdy?");
            cleaned = RxOcrParty.Replace(cleaned, "[Party]");
            cleaned = cleaned.Replace("|", "I").Trim();
            return cleaned;
        }

        private static bool ContainsLetters(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                if (char.IsLetter(s[i])) return true;
            }
            return false;
        }

        private static string NormalizeForComparison(string s)
        {
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = char.ToLowerInvariant(s[i]);
                if (char.IsLetterOrDigit(c) || c == ' ')
                {
                    sb.Append(c);
                }
            }
            return Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
        }

        private bool IsDuplicate(string normalized)
        {
            DateTime now = DateTime.UtcNow;

            // Expirar mensajes que ya no se han visto por más de 90 segundos (permite repetir "ready?", "omw", etc. en el siguiente jefe)
            for (int i = _recentEntries.Count - 1; i >= 0; i--)
            {
                if ((now - _recentEntries[i].LastSeenUtc).TotalSeconds > 90)
                {
                    _recentEntries.RemoveAt(i);
                }
            }

            for (int i = 0; i < _recentEntries.Count; i++)
            {
                SeenEntry entry = _recentEntries[i];
                string prev = entry.Normalized;

                if (prev == normalized)
                {
                    entry.LastSeenUtc = now; // Sigue visible en la caja de chat: refrescar tiempo
                    return true;
                }

                // Si la nueva línea es casi idéntica a una reciente (OCR varió 1-2 letras)
                int maxLen = Math.Max(prev.Length, normalized.Length);
                if (maxLen >= 6)
                {
                    int dist = LevenshteinDistance(prev, normalized);
                    double similarity = 1.0 - ((double)dist / maxLen);
                    if (similarity >= 0.86)
                    {
                        entry.LastSeenUtc = now;
                        return true;
                    }
                }
            }
            return false;
        }

        private void Remember(string normalized)
        {
            _recentEntries.Add(new SeenEntry { Normalized = normalized, LastSeenUtc = DateTime.UtcNow });
            while (_recentEntries.Count > _maxHistory)
            {
                _recentEntries.RemoveAt(0);
            }
        }

        private static int LevenshteinDistance(string a, string b)
        {
            int n = a.Length;
            int m = b.Length;
            if (Math.Abs(n - m) > Math.Max(n, m) / 3 + 2) return Math.Max(n, m);

            int[] prev = new int[m + 1];
            int[] curr = new int[m + 1];

            for (int j = 0; j <= m; j++) prev[j] = j;

            for (int i = 1; i <= n; i++)
            {
                curr[0] = i;
                for (int j = 1; j <= m; j++)
                {
                    int cost = (a[i - 1] == b[j - 1]) ? 0 : 1;
                    int del = prev[j] + 1;
                    int ins = curr[j - 1] + 1;
                    int sub = prev[j - 1] + cost;
                    curr[j] = Math.Min(Math.Min(del, ins), sub);
                }
                int[] tmp = prev;
                prev = curr;
                curr = tmp;
            }
            return prev[m];
        }
    }
}
