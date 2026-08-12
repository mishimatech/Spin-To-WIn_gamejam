/// <summary>
/// Card data. Deliberately plain C# with no UnityEngine dependency so the
/// balance simulator can use the exact same definitions the game does.
///
/// This is the first piece of the Core/Game split described in the roadmap.
/// When the ScriptableObject content pipeline lands in M1, CardDefinition
/// assets will populate these rather than the hardcoded CardLibrary.
/// </summary>
public enum CardType { ReduceJackpot, RegainOrgan, LockReel, WeightShift }

[System.Serializable]
public class PowerupCard
{
    public CardType type;
    public string description;

    /// <summary>
    /// Meaning depends on type: signed odds delta for ReduceJackpot and
    /// WeightShift, organ count for RegainOrgan, unused for LockReel.
    /// </summary>
    public float value;

    public bool isSuper;

    /// <summary>Duration in pulls, for the timed cards.</summary>
    public int duration = 1;
}
