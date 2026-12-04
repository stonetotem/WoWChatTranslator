using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace WowChatTranslator
{
    [DataContract]
    public class AppConfig
    {
        [DataMember] public int CaptureX { get; set; }
        [DataMember] public int CaptureY { get; set; }
        [DataMember] public int CaptureWidth { get; set; }
        [DataMember] public int CaptureHeight { get; set; }

        [DataMember] public int OverlayX { get; set; }
        [DataMember] public int OverlayY { get; set; }
        [DataMember] public int OverlayWidth { get; set; }
        [DataMember] public int OverlayHeight { get; set; }
        [DataMember] public double OverlayOpacity { get; set; }

        [DataMember] public int PollIntervalMs { get; set; }
        [DataMember] public string SourceLang { get; set; }
        [DataMember] public string TargetLang { get; set; }

        // "free" | "gemini" | "openai_compatible"
        [DataMember] public string TranslationProvider { get; set; }
        [DataMember] public string ApiKey { get; set; }
        [DataMember] public string CustomEndpoint { get; set; }
        [DataMember] public string CustomModel { get; set; }

        [DataMember] public bool UseWowGlossary { get; set; }
        [DataMember] public bool WatchClipboard { get; set; }
        [DataMember] public bool ShowOriginalText { get; set; }
        [DataMember] public bool TranslucentChat { get; set; }
        [DataMember] public bool AutoHideHeader { get; set; }
        [DataMember] public bool HideFromStream { get; set; }
        [DataMember] public string RaceTheme { get; set; }
        [DataMember] public float FontSize { get; set; }
        [DataMember] public string FontFamilyName { get; set; }
        [DataMember] public bool FontBold { get; set; }
        // "normal" | "thick" | "shadow" | "none"
        [DataMember] public string TextOutlineStyle { get; set; }
        // "" = automático según máscara racial, o "#RRGGBB"
        [DataMember] public string CustomMessageColorHex { get; set; }

        public AppConfig()
        {
            CaptureX = 20;
            CaptureY = 650;
            CaptureWidth = 480;
            CaptureHeight = 260;

            OverlayX = 520;
            OverlayY = 650;
            OverlayWidth = 460;
            OverlayHeight = 360;
            OverlayOpacity = 0.94;

            PollIntervalMs = 900;
            SourceLang = "en";
            TargetLang = "es";

            TranslationProvider = "free";
            ApiKey = "";
            CustomEndpoint = "http://localhost:11434/v1/chat/completions";
            CustomModel = "llama3.2:3b";

            UseWowGlossary = true;
            WatchClipboard = false;
            ShowOriginalText = true;
            TranslucentChat = true;
            AutoHideHeader = true;
            HideFromStream = false;
            RaceTheme = "classic";
            FontSize = 9.8f;
            FontFamilyName = "Segoe UI";
            FontBold = false;
            TextOutlineStyle = "normal";
            CustomMessageColorHex = "";
        }

        [OnDeserializing]
        private void OnDeserializing(StreamingContext ctx)
        {
            // Garantizar que configs guardadas con versiones anteriores activen los nuevos valores por defecto
            TranslucentChat = true;
            AutoHideHeader = true;
            HideFromStream = false;
            RaceTheme = "classic";
            UseWowGlossary = true;
            ShowOriginalText = true;
            OverlayOpacity = 0.94;
            FontSize = 9.8f;
            FontFamilyName = "Segoe UI";
            FontBold = false;
            TextOutlineStyle = "normal";
            CustomMessageColorHex = "";
            PollIntervalMs = 900;
            SourceLang = "en";
            TargetLang = "es";
            TranslationProvider = "free";
        }

        public static Color? TryParseHexColor(string hex)
        {
            if (string.IsNullOrWhiteSpace(hex)) return null;
            try
            {
                return ColorTranslator.FromHtml(hex.Trim());
            }
            catch
            {
                return null;
            }
        }

        public static string ColorToHex(Color c)
        {
            return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
        }

        public Rectangle GetCaptureRect()
        {
            return new Rectangle(CaptureX, CaptureY, Math.Max(40, CaptureWidth), Math.Max(24, CaptureHeight));
        }

        public void SetCaptureRect(Rectangle r)
        {
            CaptureX = r.X;
            CaptureY = r.Y;
            CaptureWidth = Math.Max(40, r.Width);
            CaptureHeight = Math.Max(24, r.Height);
        }

        public static string GetConfigPath()
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            return Path.Combine(exeDir, "config.json");
        }

        public static AppConfig Load()
        {
            try
            {
                string path = GetConfigPath();
                if (!File.Exists(path)) return new AppConfig();
                byte[] bytes = File.ReadAllBytes(path);
                using (var ms = new MemoryStream(bytes))
                {
                    var ser = new DataContractJsonSerializer(typeof(AppConfig));
                    var cfg = ser.ReadObject(ms) as AppConfig;
                    return cfg ?? new AppConfig();
                }
            }
            catch
            {
                return new AppConfig();
            }
        }

        public void Save()
        {
            try
            {
                string path = GetConfigPath();
                using (var ms = new MemoryStream())
                {
                    var ser = new DataContractJsonSerializer(typeof(AppConfig));
                    ser.WriteObject(ms, this);
                    File.WriteAllBytes(path, ms.ToArray());
                }
            }
            catch
            {
                // Ignorar error de escritura silenciosamente
            }
        }
    }

    public class TranslatedMessage
    {
        public DateTime Timestamp { get; set; }
        public string ChannelTag { get; set; }
        public string Speaker { get; set; }
        public string OriginalText { get; set; }
        public string TranslatedText { get; set; }
        public List<SuggestedReply> Replies { get; set; }

        public TranslatedMessage()
        {
            Timestamp = DateTime.Now;
            ChannelTag = "";
            Speaker = "";
            OriginalText = "";
            TranslatedText = "";
            Replies = new List<SuggestedReply>();
        }
    }

    public class SuggestedReply
    {
        public string English { get; set; }
        public string SpanishHint { get; set; }

        public SuggestedReply(string english, string spanishHint)
        {
            English = english;
            SpanishHint = spanishHint;
        }
    }
}
