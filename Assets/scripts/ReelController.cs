using System.Collections;
using UnityEngine;

/// <summary>
/// A single reel cylinder.
///
/// Previously this spun for a fixed 1.2s and snapped to whatever 45-degree step
/// it happened to land on, while SlotMachineLogic decided jackpot/no-jackpot
/// with a completely independent Random.value roll. The reels were decorative:
/// they never showed the result the player was actually given.
///
/// Now the outcome is decided first and the reel is told exactly which symbol
/// to land on, so the visual can never disagree with the logic.
/// </summary>
public class ReelController : MonoBehaviour
{
    [Tooltip("How many symbols are painted around the cylinder.")]
    public int symbolCount = 8;

    [Tooltip("Full revolutions before settling. Purely for feel.")]
    public int fullTurns = 3;

    [Tooltip("Set by the Lock Reel card. A locked reel holds its symbol and does not spin.")]
    public bool locked = false;

    public int CurrentSymbol { get; private set; }
    public bool IsSpinning { get; private set; }

    float StepDegrees => 360f / Mathf.Max(1, symbolCount);

    void Awake()
    {
        // Treat whatever pose the artist left the cylinder in as symbol 0.
        SnapTo(0);
    }

    /// <summary>
    /// Spins and lands exactly on <paramref name="symbol"/>. A locked reel
    /// ignores the request and holds its current symbol.
    /// </summary>
    public IEnumerator SpinTo(int symbol, float delay, float spinTime = 1.2f)
    {
        if (locked)
        {
            // Still wait out the stagger so the three reels stay in step visually.
            yield return new WaitForSeconds(delay);
            yield break;
        }

        symbol = Wrap(symbol);

        IsSpinning = true;
        yield return new WaitForSeconds(delay);

        float startZ = transform.localEulerAngles.z;
        float targetZ = symbol * StepDegrees;
        // Shortest forward sweep to the target, plus whole turns for weight.
        float sweep = Mathf.Repeat(targetZ - startZ, 360f) + 360f * Mathf.Max(0, fullTurns);

        float t = 0f;
        while (t < spinTime)
        {
            t += Time.deltaTime;
            // Ease-out cubic: fast off the line, settles rather than stopping dead.
            float p = Mathf.Clamp01(t / spinTime);
            SetZ(startZ + sweep * (1f - Mathf.Pow(1f - p, 3f)));
            yield return null;
        }

        SnapTo(symbol);
        IsSpinning = false;
    }

    public void SnapTo(int symbol)
    {
        CurrentSymbol = Wrap(symbol);
        SetZ(CurrentSymbol * StepDegrees);
    }

    int Wrap(int symbol)
    {
        int n = Mathf.Max(1, symbolCount);
        return ((symbol % n) + n) % n;
    }

    void SetZ(float z)
    {
        Vector3 e = transform.localEulerAngles;
        e.z = z;
        transform.localEulerAngles = e;
    }
}
