namespace WordImposter.Web.Data.Entities;

public enum GamePhase
{
    Setup,
    RevealingRoles,
    Discussion,
    Voting,
    FinalGuess,
    Completed,
}

public enum WinnerSide
{
    Crew,
    Imposters,
}

public enum WinReason
{
    CrewByElimination,
    ImposterAttrition,
    ImposterSelfRevealCorrect,
    ImposterFinalGuessCorrect,
    ImposterFinalGuessWrongAttrition,
}

public enum GuessTrigger
{
    VotedOut,
    SelfReveal,
}

public enum EliminationReason
{
    Voted,
    SelfRevealFailed,
}
