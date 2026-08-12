/// <summary>
/// The single definition of what cards exist.
///
/// Both CardSystem (the game) and RunSimulator (the balance harness) read from
/// here. Previously the pools lived as private arrays inside CardSystem, which
/// meant any simulator would have had to duplicate them and would have silently
/// drifted out of sync the first time a value was tuned.
///
/// Plain C#, no UnityEngine dependency.
/// </summary>
public static class CardLibrary
{
    public static readonly PowerupCard[] Normal =
    {
        new PowerupCard { type = CardType.ReduceJackpot, description = "-10% jackpot chance",          value = -0.10f },
        new PowerupCard { type = CardType.ReduceJackpot, description = "-8% jackpot chance",           value = -0.08f },
        new PowerupCard { type = CardType.RegainOrgan,   description = "Regain 1 organ",               value = 1f },
        new PowerupCard { type = CardType.LockReel,      description = "Lock a reel (1 pull)",         value = 1f, duration = 1 },
        new PowerupCard { type = CardType.WeightShift,   description = "-15% jackpot for 2 pulls",     value = -0.15f, duration = 2 },
    };

    public static readonly PowerupCard[] Super =
    {
        new PowerupCard { type = CardType.ReduceJackpot, description = "SUPER: -25% jackpot chance",   value = -0.25f, isSuper = true },
        new PowerupCard { type = CardType.ReduceJackpot, description = "SUPER: -20% jackpot chance",   value = -0.20f, isSuper = true },
        new PowerupCard { type = CardType.RegainOrgan,   description = "SUPER: Regain 2 organs",       value = 2f,     isSuper = true },
        new PowerupCard { type = CardType.LockReel,      description = "SUPER: Lock a reel (3 pulls)", value = 1f,     isSuper = true, duration = 3 },
        new PowerupCard { type = CardType.WeightShift,   description = "SUPER: -30% jackpot, 3 pulls", value = -0.30f, isSuper = true, duration = 3 },
    };

    public static PowerupCard[] Pool(bool isSuper) => isSuper ? Super : Normal;
}
