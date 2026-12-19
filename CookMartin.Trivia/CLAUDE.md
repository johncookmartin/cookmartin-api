<!-- Updated: 2026-12-18 12:00:00 UTC -->
# CookMartin.Trivia

Business logic for the Movie Trivia party game. The host imports a JSON deck, runs one live game at a time, and players answer on their phones while the display shows slides, recaps and scoreboards. All live state is in the `trivia` schema; nothing is held in memory.

## Folder Structure

```
CookMartin.Trivia/
├── DependencyInjection.cs
├── AvatarIds.cs                # Allowed player avatar ids
├── QuestionType.cs
├── Decks/                      # Deck JSON model, validation, lenient string converters
├── Flow/                       # GameFlow: pure phase and slide transitions
├── Grading/                    # Answer matching, number parsing, Grader
├── Scoring/                    # Scoreboard ranking and winners
└── Services/
    ├── Interfaces/
    │   └── ITriviaService.cs
    ├── GameSnapshot.cs         # One game's state, read once, with the host, display and player views
    ├── StateModels.cs          # View records returned to the API
    └── TriviaService.cs
```

## Patterns

- `Flow`, `Grading` and `Scoring` are pure static code with no data access; tests cover them directly.
- `TriviaService` reads first, through `GameSnapshot.LoadAsync`, then writes inside one `ITransactionRunner.ExecuteAsync`.
- Players are not tied to a game. Every non-removed player is in every game; a name is unique across non-removed players. Answers carry the game they were saved in: `stp_UpsertAnswer` takes the active game, and the grade procs take `@GameId`, so a replayed deck keeps each game's answers apart.
- A player renames or changes avatar at any time through `UpdatePlayerAsync` (`PUT /trivia/players/{playerId}`, `X-Device-Token` header, `stp_UpdatePlayer`). It shares `ValidateProfile` with join, throws "That name is taken" (409) when another current player has the name in any case, and the proc throws 50021 for a wrong token or removed player.
- State reads (host, display, player, show winners) use the current game: the active game, else the most recent game of the last 24 hours unless the host dismissed it. A valid player with no current game gets a valid state with a null `GameId`. Joining and removing a player work with no game; every other write needs the active game.
- `DismissGameAsync` (`POST /trivia/host/dismiss`, `stp_DismissGame`) sets `Games.DismissedDate` on the ended current game, sending every screen back to the welcome state; it throws "End the game first" (409) while the game is active, and the proc throws 50022. With no current game, the display state's `Players` lists every current player and its `LastGame` carries the final results of the most recent ended game of the last 24 hours, else null; it is null during a game. Results and the winners board still include dismissed games.
- `StartGameAsync` creates the game and moves it straight to the first slide; players never see a lobby.
- Host flow actions (next, previous, lock, recap, scoreboard, end) take the `FlowState` the client last saw (`HostState.Flow`) and throw "The game moved on, try again" (409) when the game is elsewhere. Moves then call `UpdateGameFlowAsync` with the phase and position they read; the proc throws 50020 when another move landed first, or when the move enters an unshown slide of a locked round. `LockRoundAsync` passes the position it read; `stp_LockRound` throws 50020 when the game moved.
- Rule violations throw `InvalidOperationException` (409) or `ArgumentException` (400); `TriviaEndpoints.Fail` maps them.

## Dependencies

- `CookMartin.Data`: `ITriviaRepository`, `ITransactionRunner`, and the Trivia DTOs

## Tests

`CookMartin.Trivia.Tests` (xUnit). Service tests run against `Fakes/FakeTriviaRepository`, an in-memory repository that mirrors the procs' filtering, and a pass-through transaction runner.

## Dependency Injection (`DependencyInjection.cs`)

```csharp
services.AddScoped<ITriviaService, TriviaService>();
```

Called from `CookMartin.API` as `services.AddTriviaServices()`.
