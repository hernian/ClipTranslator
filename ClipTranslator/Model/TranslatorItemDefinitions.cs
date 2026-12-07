using System.Collections.Immutable;

namespace ClipTranslator.Model
{
    public static class TranslatorItemDefinitions
    {
        public static readonly TranslatorItem CHATGPT = new(Id: "ChatGPT", DisplayName: "ChatGPT", Url: "https://chatgpt.com/ja-JP/");
        public static readonly TranslatorItem CLAUDE = new(Id: "Claude", DisplayName: "Claude", Url: "https://claude.ai/new");
        public static readonly TranslatorItem GROK = new(Id: "Grok", DisplayName: "Grok", Url: "https://grok.com/");
        public static readonly TranslatorItem GEMINI = new(Id: "Gemini", DisplayName: "Gemini", Url: "https://gemini.google.com/app");

        public static readonly TranslatorItem DEFAULT = GEMINI;
        public static readonly ImmutableArray<TranslatorItem> ITEMS = [
            CHATGPT,
            CLAUDE,
            GROK,
            GEMINI
            ];
    }
}
