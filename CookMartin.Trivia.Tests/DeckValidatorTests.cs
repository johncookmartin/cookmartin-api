using System.Text.Json;
using CookMartin.Trivia.Decks;

namespace CookMartin.Trivia.Tests;

public class DeckValidatorTests
{
    private static SlideDefinition Question(
        string type = "multipleChoice",
        List<string>? options = null,
        string? answer = "A",
        decimal? points = null,
        string? photoUrl = null,
        string? videoUrl = null,
        string? audioUrl = null,
        string kind = "question") =>
        new(kind, null, "Q?", photoUrl, videoUrl, audioUrl, type, options ?? ["A", "B"], answer, null, points);

    private static DeckDefinition ValidDeck(SlideDefinition? slide = null) =>
        new("Deck", [new RoundDefinition("Round 1", [slide ?? Question()])]);

    private static IReadOnlyList<string> Errors(SlideDefinition slide) => DeckValidator.Validate(ValidDeck(slide));

    [Fact]
    public void ValidDeck_HasNoErrors() => Assert.Empty(DeckValidator.Validate(ValidDeck()));

    [Fact]
    public void MultipleChoice_AnswerNotInOptions_Fails() =>
        Assert.Contains(Errors(Question(answer: "C")), e => e.Contains("rounds[0].slides[0].answer"));

    [Fact]
    public void MultipleChoice_FewerThanTwoOptions_Fails() =>
        Assert.Contains(Errors(Question(options: ["A"])), e => e.Contains("rounds[0].slides[0].options"));

    [Fact]
    public void TrueFalse_AnswerNotTrueOrFalse_Fails() =>
        Assert.Contains(Errors(Question("trueFalse", null, "maybe")), e => e.Contains(".answer"));

    [Theory]
    [InlineData("1975ish")]
    [InlineData("")]
    public void Number_NonNumericAnswer_Fails(string answer) =>
        Assert.Contains(Errors(Question("number", null, answer)), e => e.Contains(".answer"));

    [Fact]
    public void FreeText_MissingAnswer_Fails() =>
        Assert.Contains(Errors(Question("freeText", null, null)), e => e.Contains(".answer"));

    [Fact]
    public void Round_WithNoQuestions_Fails()
    {
        var info = new SlideDefinition("info", "Hi", null, null, null, null, null, null, null, null, null);
        var errors = DeckValidator.Validate(new DeckDefinition("Deck", [new RoundDefinition("R", [info])]));
        Assert.Contains(errors, e => e.Contains("rounds[0]"));
    }

    [Fact]
    public void Deck_WithNoRounds_Fails() =>
        Assert.NotEmpty(DeckValidator.Validate(new DeckDefinition("Deck", [])));

    [Fact]
    public void Deck_WithBlankTitle_Fails() =>
        Assert.NotEmpty(DeckValidator.Validate(ValidDeck() with { Title = " " }));

    [Fact]
    public void UnknownType_Fails() =>
        Assert.Contains(Errors(Question("essay")), e => e.Contains(".type"));

    [Fact]
    public void UnknownKind_Fails() =>
        Assert.Contains(Errors(Question(kind: "poll")), e => e.Contains(".kind"));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Points_ZeroOrNegative_Fails(int points) =>
        Assert.Contains(Errors(Question(points: points)), e => e.Contains(".points"));

    [Fact]
    public void Slide_WithBothVideoAndAudio_Fails() =>
        Assert.NotEmpty(Errors(Question(videoUrl: "https://x.com/a.mp4", audioUrl: "https://x.com/a.mp3")));

    [Theory]
    [InlineData("clip.mp4", true)]
    [InlineData("ftp://x/y.mp4", true)]
    [InlineData("https://youtu.be/abc", false)]
    public void MediaUrl_NotAbsoluteHttp_Fails(string url, bool fails) =>
        Assert.Equal(fails, Errors(Question(videoUrl: url)).Any(e => e.Contains(".videoUrl")));

    [Fact]
    public void Deck_WithNumberAndBooleanAnswers_DeserializesAsStrings()
    {
        const string json = """
            {"title":"Deck","rounds":[{"title":"R","slides":[
              {"kind":"question","type":"number","answer":1995,"accept":[1995.5,true]},
              {"kind":"question","type":"trueFalse","answer":true},
              {"kind":"question","type":"multipleChoice","options":[1,2,false],"answer":2}
            ]}]}
            """;

        var deck = JsonSerializer.Deserialize<DeckDefinition>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        var slides = deck.Rounds[0].Slides;

        Assert.Equal("1995", slides[0].Answer);
        Assert.Equal(["1995.5", "true"], slides[0].Accept!);
        Assert.Equal("true", slides[1].Answer);
        Assert.Equal(["1", "2", "false"], slides[2].Options!);
        Assert.Equal("2", slides[2].Answer);
    }

    [Fact]
    public void Deck_WithExponentNumberAnswer_ImportsAsPlainNumber()
    {
        const string json = """
            {"title":"T","rounds":[{"title":"R","slides":[
              {"kind":"question","text":"Y?","type":"number","answer":1E3,"points":1}
            ]}]}
            """;

        var deck = JsonSerializer.Deserialize<DeckDefinition>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

        Assert.Equal("1000", deck.Rounds[0].Slides[0].Answer);
        Assert.Empty(DeckValidator.Validate(deck));
    }

    [Fact]
    public void Accept_WithNullEntry_FailsNamingTheEntry() =>
        Assert.Contains(Errors(Question("freeText", null, "Jaws") with { Accept = ["Jaws 1975", null!] }),
            e => e.StartsWith("rounds[0].slides[0].accept[1]"));

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Options_WithBlankEntry_FailsNamingTheEntry(string blank) =>
        Assert.Contains(Errors(Question(options: ["A", blank])), e => e.StartsWith("rounds[0].slides[0].options[1]"));

    [Fact]
    public void Strings_LongerThanTheirColumns_Fail()
    {
        var slide = Question(answer: new string('a', 501), options: [new string('a', 501), "B"]) with
        {
            Title = new string('t', 301),
            Text = new string('x', 2001),
            PhotoUrl = "https://x.com/" + new string('p', 1000),
        };
        var deck = new DeckDefinition(new string('d', 201), [new RoundDefinition(new string('r', 301), [slide])]);

        var errors = DeckValidator.Validate(deck);

        Assert.Contains("title: at most 200 characters", errors);
        Assert.Contains("rounds[0].title: at most 300 characters", errors);
        Assert.Contains("rounds[0].slides[0].title: at most 300 characters", errors);
        Assert.Contains("rounds[0].slides[0].text: at most 2000 characters", errors);
        Assert.Contains("rounds[0].slides[0].photoUrl: at most 1000 characters", errors);
        Assert.Contains("rounds[0].slides[0].answer: at most 500 characters", errors);
    }

    [Fact]
    public void Strings_AtTheirColumnSize_Pass()
    {
        var slide = Question(answer: new string('a', 500), options: [new string('a', 500), "B"]) with
        {
            Title = new string('t', 300),
            Text = new string('x', 2000),
        };
        Assert.Empty(DeckValidator.Validate(new DeckDefinition(new string('d', 200), [new RoundDefinition(new string('r', 300), [slide])])));
    }
}
