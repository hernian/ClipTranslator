namespace ClipTranslator.Model
{
    public static class TranslatorItemDefinitions
    {
        public static readonly TranslatorItem CHATGPT = new(DisplayName: "ChapGPT", Url: "https://chatgpt.com/ja-JP/");
        public static readonly TranslatorItem CLAUDE = new(DisplayName: "Claude", Url: "https://claude.ai/new");
        public static readonly TranslatorItem GROK = new(DisplayName: "Grok", Url: "https://grok.com/");
        public static readonly TranslatorItem GEMINI = new(DisplayName: "Gemini", Url: "https://gemini.google.com/app");

        public static readonly TranslatorItem DEFAULT = GEMINI;
    }
}
