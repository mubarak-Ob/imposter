using WordImposter.Web.Data.Entities;
using WordImposter.Web.Services;
using Xunit;

namespace WordImposter.Tests;

public class GameEngineTests
{
    [Theory]
    [InlineData(4, 1)]
    [InlineData(5, 2)]
    [InlineData(6, 2)]
    [InlineData(7, 3)]
    [InlineData(8, 3)]
    public void MaxImposters_matches_expected_formula(int playerCount, int expectedMax)
    {
        Assert.Equal(expectedMax, GameRules.MaxImposters(playerCount));
    }

    [Theory]
    [InlineData(4, 1, true)]
    [InlineData(4, 2, false)] // parity at setup is invalid — imposters would already be at attrition threshold
    [InlineData(3, 1, false)] // below MinPlayers
    [InlineData(6, 3, false)] // exceeds MaxImposters(6) = 2
    [InlineData(6, 0, false)] // must have at least 1 imposter
    public void IsValidSetup_enforces_min_players_and_max_imposters(int playerCount, int imposterCount, bool expected)
    {
        Assert.Equal(expected, GameRules.IsValidSetup(playerCount, imposterCount));
    }

    [Fact]
    public void AssignRoles_produces_exact_requested_imposter_count()
    {
        var names = new[] { "أحمد", "سارة", "خالد", "منى", "يوسف", "ليلى" };
        var rng = new Random(42);

        var players = GameEngine.AssignRoles(names, imposterCount: 2, rng);

        Assert.Equal(6, players.Count);
        Assert.Equal(2, players.Count(p => p.IsImposter));
        Assert.Equal(names, players.OrderBy(p => p.TurnOrder).Select(p => p.Name));
    }

    [Fact]
    public void NextPlayerToReveal_returns_first_unrevealed_by_turn_order()
    {
        var players = new List<GameSessionPlayer>
        {
            new() { Id = 1, Name = "A", TurnOrder = 0, HasRevealedRole = true },
            new() { Id = 2, Name = "B", TurnOrder = 1, HasRevealedRole = false },
            new() { Id = 3, Name = "C", TurnOrder = 2, HasRevealedRole = false },
        };

        var next = GameEngine.NextPlayerToReveal(players);

        Assert.Equal(2, next!.Id);
    }

    [Fact]
    public void NextPlayerToReveal_returns_null_when_all_revealed()
    {
        var players = new List<GameSessionPlayer>
        {
            new() { Id = 1, Name = "A", TurnOrder = 0, HasRevealedRole = true },
            new() { Id = 2, Name = "B", TurnOrder = 1, HasRevealedRole = true },
        };

        Assert.Null(GameEngine.NextPlayerToReveal(players));
    }

    [Fact]
    public void ResolveVotes_eliminates_clear_top_vote_getter()
    {
        var votes = new List<Vote>
        {
            new() { VoterPlayerId = 1, VotedForPlayerId = 3 },
            new() { VoterPlayerId = 2, VotedForPlayerId = 3 },
            new() { VoterPlayerId = 4, VotedForPlayerId = 1 },
        };

        var outcome = GameEngine.ResolveVotes(votes);

        Assert.Equal(VoteOutcomeKind.Eliminated, outcome.Kind);
        Assert.Equal(3, outcome.EliminatedPlayerId);
    }

    [Fact]
    public void ResolveVotes_ties_result_in_no_elimination()
    {
        var votes = new List<Vote>
        {
            new() { VoterPlayerId = 1, VotedForPlayerId = 2 },
            new() { VoterPlayerId = 3, VotedForPlayerId = 4 },
        };

        var outcome = GameEngine.ResolveVotes(votes);

        Assert.Equal(VoteOutcomeKind.Tie, outcome.Kind);
        Assert.Null(outcome.EliminatedPlayerId);
    }

    [Fact]
    public void ResolveVotes_with_no_votes_is_a_tie()
    {
        var outcome = GameEngine.ResolveVotes([]);

        Assert.Equal(VoteOutcomeKind.Tie, outcome.Kind);
    }

    [Fact]
    public void CheckAttrition_crew_wins_when_no_imposters_remain()
    {
        var players = new List<GameSessionPlayer>
        {
            new() { Id = 1, Name = "A", IsImposter = false, IsEliminated = false },
            new() { Id = 2, Name = "B", IsImposter = true, IsEliminated = true },
            new() { Id = 3, Name = "C", IsImposter = false, IsEliminated = false },
        };

        Assert.Equal(AttritionResult.CrewWins, GameEngine.CheckAttrition(players));
    }

    [Fact]
    public void CheckAttrition_imposters_win_at_parity_not_just_majority()
    {
        // 2 active imposters, 2 active crew -> parity -> imposters win
        var players = new List<GameSessionPlayer>
        {
            new() { Id = 1, Name = "A", IsImposter = true, IsEliminated = false },
            new() { Id = 2, Name = "B", IsImposter = true, IsEliminated = false },
            new() { Id = 3, Name = "C", IsImposter = false, IsEliminated = false },
            new() { Id = 4, Name = "D", IsImposter = false, IsEliminated = false },
        };

        Assert.Equal(AttritionResult.ImpostersWin, GameEngine.CheckAttrition(players));
    }

    [Fact]
    public void CheckAttrition_game_continues_when_crew_still_outnumbers_imposters()
    {
        var players = new List<GameSessionPlayer>
        {
            new() { Id = 1, Name = "A", IsImposter = true, IsEliminated = false },
            new() { Id = 2, Name = "B", IsImposter = false, IsEliminated = false },
            new() { Id = 3, Name = "C", IsImposter = false, IsEliminated = false },
        };

        Assert.Equal(AttritionResult.None, GameEngine.CheckAttrition(players));
    }

    [Theory]
    [InlineData("اسد", "أسد", true)] // alef normalization
    [InlineData("اسد ", " أَسَد", true)] // diacritics + whitespace
    [InlineData("قهوه", "قهوة", true)] // teh marbuta -> heh
    [InlineData("قطة", "كلب", false)]
    public void IsCorrectGuess_normalizes_arabic_before_comparing(string guess, string secret, bool expected)
    {
        Assert.Equal(expected, GameEngine.IsCorrectGuess(guess, secret));
    }

    [Fact]
    public void HaveAllActivePlayersVoted_is_false_until_every_active_player_has_a_vote_row()
    {
        var active = new List<GameSessionPlayer>
        {
            new() { Id = 1, Name = "A" },
            new() { Id = 2, Name = "B" },
        };
        var votes = new List<Vote> { new() { VoterPlayerId = 1, VotedForPlayerId = 2 } };

        Assert.False(GameEngine.HaveAllActivePlayersVoted(active, votes));

        votes.Add(new Vote { VoterPlayerId = 2, VotedForPlayerId = 1 });

        Assert.True(GameEngine.HaveAllActivePlayersVoted(active, votes));
    }

    [Fact]
    public void BuildGuessOptions_always_includes_the_correct_word()
    {
        var pool = new[] { "فيل", "قطة", "حصان", "دجاجة", "سمكة", "جمل", "ذئب" };
        var rng = new Random(1);

        var options = GameEngine.BuildGuessOptions("أسد", pool, optionCount: 6, rng);

        Assert.Contains("أسد", options);
    }

    [Fact]
    public void BuildGuessOptions_returns_requested_count_when_pool_is_large_enough()
    {
        var pool = new[] { "فيل", "قطة", "حصان", "دجاجة", "سمكة", "جمل", "ذئب" };
        var rng = new Random(1);

        var options = GameEngine.BuildGuessOptions("أسد", pool, optionCount: 6, rng);

        Assert.Equal(6, options.Count);
    }

    [Fact]
    public void BuildGuessOptions_has_no_duplicate_options()
    {
        var pool = new[] { "فيل", "قطة", "حصان", "دجاجة", "سمكة", "جمل", "ذئب" };
        var rng = new Random(7);

        var options = GameEngine.BuildGuessOptions("أسد", pool, optionCount: 6, rng);

        Assert.Equal(options.Count, options.Distinct().Count());
    }

    [Fact]
    public void BuildGuessOptions_shrinks_to_pool_size_plus_one_when_pool_is_smaller_than_requested()
    {
        var pool = new[] { "فيل", "قطة" };
        var rng = new Random(1);

        var options = GameEngine.BuildGuessOptions("أسد", pool, optionCount: 6, rng);

        Assert.Equal(3, options.Count); // correct word + only 2 available distractors
        Assert.Contains("أسد", options);
        Assert.Contains("فيل", options);
        Assert.Contains("قطة", options);
    }

    [Fact]
    public void BuildGuessOptions_is_deterministic_for_a_given_seed()
    {
        var pool = new[] { "فيل", "قطة", "حصان", "دجاجة", "سمكة", "جمل", "ذئب" };

        var first = GameEngine.BuildGuessOptions("أسد", pool, optionCount: 6, new Random(99));
        var second = GameEngine.BuildGuessOptions("أسد", pool, optionCount: 6, new Random(99));

        Assert.Equal(first, second);
    }
}
