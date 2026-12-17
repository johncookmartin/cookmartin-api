using CookMartin.Trivia.Grading;

namespace CookMartin.Trivia.Decks;

public static class DeckValidator
{
    private const string QuestionKind = "question";
    private const string InfoKind = "info";
    private const int DeckTitleMax = 200, SlideTitleMax = 300, TextMax = 2000, UrlMax = 1000, AnswerMax = 500;

    /// <summary>Returns "path: message" errors for a deck, empty when valid.</summary>
    public static IReadOnlyList<string> Validate(DeckDefinition deck)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(deck.Title)) errors.Add("title: required");
        ValidateLength(deck.Title, DeckTitleMax, "title", errors);
        if (deck.Rounds.Count == 0) errors.Add("rounds: at least one round required");

        for (var r = 0; r < deck.Rounds.Count; r++)
        {
            var round = deck.Rounds[r];
            var roundPath = $"rounds[{r}]";
            if (string.IsNullOrWhiteSpace(round.Title)) errors.Add($"{roundPath}.title: required");
            ValidateLength(round.Title, SlideTitleMax, $"{roundPath}.title", errors);
            if (!round.Slides.Any(s => s.Kind == QuestionKind))
                errors.Add($"{roundPath}: round needs at least one question slide");

            for (var s = 0; s < round.Slides.Count; s++)
                ValidateSlide(round.Slides[s], $"{roundPath}.slides[{s}]", errors);
        }

        return errors;
    }

    /// <summary>Maps a deck type string to <see cref="QuestionType"/>; throws on unknown values.</summary>
    public static QuestionType ParseType(string type) => type switch
    {
        "multipleChoice" => QuestionType.MultipleChoice,
        "trueFalse" => QuestionType.TrueFalse,
        "freeText" => QuestionType.FreeText,
        "number" => QuestionType.Number,
        _ => throw new ArgumentException($"Unknown question type '{type}'", nameof(type)),
    };

    private static void ValidateSlide(SlideDefinition slide, string path, List<string> errors)
    {
        if (slide.Kind != QuestionKind && slide.Kind != InfoKind)
            errors.Add($"{path}.kind: must be '{QuestionKind}' or '{InfoKind}'");

        ValidateLength(slide.Title, SlideTitleMax, $"{path}.title", errors);
        ValidateLength(slide.Text, TextMax, $"{path}.text", errors);
        ValidateLength(slide.Answer, AnswerMax, $"{path}.answer", errors);

        if (slide.VideoUrl is not null && slide.AudioUrl is not null)
            errors.Add($"{path}: videoUrl and audioUrl are mutually exclusive");
        ValidateUrl(slide.PhotoUrl, $"{path}.photoUrl", errors);
        ValidateUrl(slide.VideoUrl, $"{path}.videoUrl", errors);
        ValidateUrl(slide.AudioUrl, $"{path}.audioUrl", errors);

        if (slide.Kind != QuestionKind) return;

        if (slide.Points is <= 0) errors.Add($"{path}.points: must be greater than zero");
        ValidateEntries(slide.Options, $"{path}.options", errors);
        ValidateEntries(slide.Accept, $"{path}.accept", errors);

        QuestionType type;
        try { type = ParseType(slide.Type ?? ""); }
        catch (ArgumentException)
        {
            errors.Add($"{path}.type: must be multipleChoice, trueFalse, freeText or number");
            return;
        }

        switch (type)
        {
            case QuestionType.MultipleChoice:
                if (slide.Options is null || slide.Options.Count < 2)
                    errors.Add($"{path}.options: at least two options required");
                if (string.IsNullOrWhiteSpace(slide.Answer) || slide.Options?.Contains(slide.Answer) != true)
                    errors.Add($"{path}.answer: must match one of the options");
                break;
            case QuestionType.TrueFalse:
                if (!string.Equals(slide.Answer, "true", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(slide.Answer, "false", StringComparison.OrdinalIgnoreCase))
                    errors.Add($"{path}.answer: must be true or false");
                break;
            case QuestionType.FreeText:
                if (string.IsNullOrWhiteSpace(slide.Answer)) errors.Add($"{path}.answer: required");
                break;
            case QuestionType.Number:
                if (!AnswerParsing.TryParseNumber(slide.Answer, out _)) errors.Add($"{path}.answer: must be a number");
                break;
        }
    }

    private static void ValidateLength(string? value, int max, string path, List<string> errors)
    {
        if (value?.Length > max) errors.Add($"{path}: at most {max} characters");
    }

    private static void ValidateEntries(List<string>? entries, string path, List<string> errors)
    {
        if (entries is null) return;
        for (var k = 0; k < entries.Count; k++)
            if (string.IsNullOrWhiteSpace(entries[k])) errors.Add($"{path}[{k}]: must not be empty");
    }

    private static void ValidateUrl(string? url, string path, List<string> errors)
    {
        if (url is null) return;
        ValidateLength(url, UrlMax, path, errors);
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            errors.Add($"{path}: must be an absolute http(s) URL");
    }
}
