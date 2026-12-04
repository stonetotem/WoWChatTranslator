using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace WowChatTranslator
{
    /// <summary>
    /// Glosario de jerga de World of Warcraft y generador de respuestas rápidas contextuales.
    /// </summary>
    public static class WowGlossary
    {
        private struct ReplacementRule
        {
            public Regex Pattern;
            public string Replacement;
            public ReplacementRule(string pattern, string replacement)
            {
                Pattern = new Regex(pattern, RegexOptions.Compiled | RegexOptions.IgnoreCase);
                Replacement = replacement;
            }
        }

        // Expande abreviaturas de WoW a inglés claro antes de traducir para evitar traducciones literales absurdas.
        private static readonly List<ReplacementRule> PreTranslateRules = new List<ReplacementRule>
        {
            new ReplacementRule(@"\blfm\b", "looking for more"),
            new ReplacementRule(@"\blfg\b", "looking for group"),
            new ReplacementRule(@"\blfw\b", "looking for work"),
            new ReplacementRule(@"\bwtb\b", "want to buy"),
            new ReplacementRule(@"\bwts\b", "want to sell"),
            new ReplacementRule(@"\bwtt\b", "want to trade"),
            new ReplacementRule(@"\bpst\b", "please whisper me"),
            new ReplacementRule(@"\bomw\b", "on my way"),
            new ReplacementRule(@"\bbrb\b", "be right back"),
            new ReplacementRule(@"\bafk\b", "away from keyboard"),
            new ReplacementRule(@"\bbio\b", "quick bathroom break"),
            new ReplacementRule(@"\boom\b", "out of mana"),
            new ReplacementRule(@"\bmb\b", "my bad"),
            new ReplacementRule(@"\bsry\b", "sorry"),
            new ReplacementRule(@"\btyvm\b", "thank you very much"),
            new ReplacementRule(@"\bty\b", "thank you"),
            new ReplacementRule(@"\bthx\b", "thanks"),
            new ReplacementRule(@"\bnp\b", "no problem"),
            new ReplacementRule(@"\bnvm\b", "never mind"),
            new ReplacementRule(@"\bidk\b", "I don't know"),
            new ReplacementRule(@"\bimo\b", "in my opinion"),
            new ReplacementRule(@"\brdy\b", "ready"),
            new ReplacementRule(@"(^|\s)r\?(\s|$)", "$1ready?$2"),
            new ReplacementRule(@"\binv\b", "invite"),
            new ReplacementRule(@"\bsumm?\b", "summon"),
            new ReplacementRule(@"\bpls\b", "please"),
            new ReplacementRule(@"\bplz\b", "please"),
            new ReplacementRule(@"\b(?:bl|lust|hero)\b", "Bloodlust"),
            new ReplacementRule(@"\b(?:cr|br|brez)\b", "combat resurrection"),
            new ReplacementRule(@"\b(?:cds)\b", "cooldowns"),
            new ReplacementRule(@"\bcd\b", "cooldown"),
            new ReplacementRule(@"\blos\b", "line of sight"),
            new ReplacementRule(@"\bkick\b", "interrupt"),
            new ReplacementRule(@"\bkicks\b", "interrupts"),
            new ReplacementRule(@"\binc\b", "incoming"),
            new ReplacementRule(@"\bpug\b", "random group"),
            new ReplacementRule(@"\bm\+", "Mythic+"),
            new ReplacementRule(@"\bhc\b", "Heroic"),
            new ReplacementRule(@"\bgg\b", "good game"),
            new ReplacementRule(@"\bwp\b", "well played"),
            new ReplacementRule(@"\bglhf\b", "good luck have fun"),
            new ReplacementRule(@"\bgl\b", "good luck"),
            new ReplacementRule(@"\bw/\b", "with"),
            new ReplacementRule(@"\bsec\b", "second"),
            new ReplacementRule(@"\bmin\b", "minute")
        };

        // Correcciones en español post-traducción para terminología de WoW en español
        private static readonly List<ReplacementRule> PostTranslateEsRules = new List<ReplacementRule>
        {
            new ReplacementRule(@"\blujuria de sangre\b", "Ansia de sangre"),
            new ReplacementRule(@"\bsed de sangre\b", "Ansia de sangre"),
            new ReplacementRule(@"\bbloodlust\b", "Ansia de sangre"),
            new ReplacementRule(@"\blujuria\b", "Ansia de sangre"),
            new ReplacementRule(@"\bpatada\b", "corte (interrupt)"),
            new ReplacementRule(@"\bpatear\b", "cortar (interrupt)"),
            new ReplacementRule(@"\blimpiar\b(?=\s+(?:en|el|este|al)\s+jefe)", "hacer wipe"),
            new ReplacementRule(@"\btoallita\b", "wipe"),
            new ReplacementRule(@"\bllave\s*\+(\d+)", "piedra/llave +$1"),
            new ReplacementRule(@"\btanque\b", "tank"),
            new ReplacementRule(@"\bsanador\b", "healer"),
            new ReplacementRule(@"\bcurador\b", "healer")
        };

        public static string PreprocessEnglish(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return text;
            string result = text;
            foreach (var rule in PreTranslateRules)
            {
                result = rule.Pattern.Replace(result, rule.Replacement);
            }
            return result;
        }

        public static string PostprocessSpanish(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return text;
            string result = text;
            foreach (var rule in PostTranslateEsRules)
            {
                result = rule.Pattern.Replace(result, rule.Replacement);
            }
            return result;
        }

        /// <summary>
        /// Genera 2-3 sugerencias de respuesta rápida en inglés natural de WoW según el contexto del mensaje.
        /// </summary>
        public static List<SuggestedReply> GenerateContextualReplies(string originalEnglish)
        {
            var replies = new List<SuggestedReply>();
            if (string.IsNullOrWhiteSpace(originalEnglish)) return replies;

            string lower = originalEnglish.ToLowerInvariant();

            if (Regex.IsMatch(lower, @"\b(ready|rdy|rc|pull|go\?)\b|(^|\s)r\?"))
            {
                replies.Add(new SuggestedReply("Yes, ready!", "Sí, ¡listo!"));
                replies.Add(new SuggestedReply("1 sec pls, mana/buffs", "1 seg por favor, maná/bufos"));
                replies.Add(new SuggestedReply("Ready whenever you are", "Listo cuando tú digas"));
            }
            else if (Regex.IsMatch(lower, @"\b(lust|bloodlust|hero|heroism|bl)\b"))
            {
                replies.Add(new SuggestedReply("Got lust ready", "Tengo Ansia lista"));
                replies.Add(new SuggestedReply("When do you want lust?", "¿Cuándo quieres Ansia?"));
                replies.Add(new SuggestedReply("I'll lust on first pull", "Tiro Ansia en el primer pull"));
            }
            else if (Regex.IsMatch(lower, @"\b(sum|summ|summon|stone|closet|portal|omw)\b"))
            {
                replies.Add(new SuggestedReply("Omw!", "¡En camino!"));
                replies.Add(new SuggestedReply("Can I get a summon pls?", "¿Me pueden invocar por favor?"));
                replies.Add(new SuggestedReply("Helping summon now", "Ayudando a invocar ahora"));
            }
            else if (Regex.IsMatch(lower, @"\b(kick|interrupt|cc|stun|dispel|soak|stack|spread|los)\b"))
            {
                replies.Add(new SuggestedReply("Got it, on it!", "¡Entendido, me encargo!"));
                replies.Add(new SuggestedReply("My interrupt is on CD", "Mi corte está en cooldown"));
                replies.Add(new SuggestedReply("I'll get the next one", "Yo hago el siguiente"));
            }
            else if (Regex.IsMatch(lower, @"\b(sry|sorry|mb|my bad|oops|wipe|rip)\b"))
            {
                replies.Add(new SuggestedReply("Np, all good!", "Sin problema, ¡todo bien!"));
                replies.Add(new SuggestedReply("Don't worry, let's go again", "Tranquilo, vamos de nuevo"));
                replies.Add(new SuggestedReply("Happens, we got this", "Suele pasar, podemos con esto"));
            }
            else if (Regex.IsMatch(lower, @"\b(brb|afk|bio|sec|wait|oom|mana)\b"))
            {
                replies.Add(new SuggestedReply("Np, take your time", "Sin problema, tómate tu tiempo"));
                replies.Add(new SuggestedReply("Ok, waiting here", "Ok, esperamos aquí"));
            }
            else if (Regex.IsMatch(lower, @"\b(gg|ty|thx|thanks|tyvm|wp|good run|great)\b"))
            {
                replies.Add(new SuggestedReply("gg ty all!", "¡Buena partida, gracias a todos!"));
                replies.Add(new SuggestedReply("Thanks for the run!", "¡Gracias por la run!"));
                replies.Add(new SuggestedReply("You're welcome! gl", "¡De nada! Suerte"));
            }
            else if (Regex.IsMatch(lower, @"\b(lfm|need|inv|invite|key|dps|heal|healer|tank|ilvl|spec)\b"))
            {
                replies.Add(new SuggestedReply("Inv pls!", "¡Invita por favor!"));
                replies.Add(new SuggestedReply("Still need one?", "¿Aún necesitan uno?"));
                replies.Add(new SuggestedReply("Omw to the dungeon", "En camino a la mazmorra"));
            }
            else if (Regex.IsMatch(lower, @"\b(skip|route|left|right|follow|careful|watch)\b"))
            {
                replies.Add(new SuggestedReply("Got it, following you", "Entendido, te sigo"));
                replies.Add(new SuggestedReply("Ok, thanks for the callout", "Ok, gracias por avisar"));
            }
            else if (lower.Contains("?"))
            {
                replies.Add(new SuggestedReply("Yes", "Sí"));
                replies.Add(new SuggestedReply("No, sorry", "No, perdón"));
                replies.Add(new SuggestedReply("Sure, sounds good!", "¡Claro, me parece bien!"));
            }
            else
            {
                replies.Add(new SuggestedReply("Got it!", "¡Entendido!"));
                replies.Add(new SuggestedReply("Thanks!", "¡Gracias!"));
                replies.Add(new SuggestedReply("One sec", "Un segundo"));
            }

            return replies;
        }
    }
}
