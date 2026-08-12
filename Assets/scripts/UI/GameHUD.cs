using System.Text;
using TMPro;
using UnityEngine;

/// <summary>
/// The three readouts the game was completely missing.
///
/// Every card in the game modifies a number the player had never been shown:
/// "-10% jackpot chance" is meaningless without knowing it was 42%. Likewise
/// nothing displayed how close the player was to escaping, or how close to dying.
///
/// Deliberately screen-space for the prototype. The design doc wants the odds
/// diegetic on the machine face and it should end up there - but not before
/// playtests confirm what information players actually need.
///
/// Polls rather than subscribing to events. These are three cheap property reads,
/// and text is only pushed to TMP when a value actually changes so the mesh is
/// not rebuilt every frame. Move to events when the event bus lands in M1.
/// </summary>
public class GameHUD : MonoBehaviour
{
    [Header("Sources")]
    public ShackleSystem shackleSystem;
    public OrganSystem organSystem;
    public SlotMachineLogic slotMachine;
    public CardSystem cardSystem;

    [Header("Readouts")]
    public TextMeshProUGUI shackleText;
    public TextMeshProUGUI oddsText;
    public TextMeshProUGUI organText;
    public TextMeshProUGUI statusText;

    [Header("Odds colouring")]
    [Tooltip("Odds at or below this read as safe.")]
    public float safeThreshold = 0.25f;
    [Tooltip("Odds at or above this read as lethal.")]
    public float dangerThreshold = 0.55f;
    public Color safeColor = new Color(0.35f, 0.9f, 0.45f);
    public Color warnColor = new Color(0.95f, 0.8f, 0.25f);
    public Color dangerColor = new Color(0.95f, 0.3f, 0.25f);

    readonly StringBuilder _sb = new StringBuilder(128);

    // Cached so TMP only regenerates when something really changed.
    int _lastUnlocked = -1;
    int _lastLostOrgans = -1;
    int _lastOddsPercent = -1;
    string _lastStatus = null;

    void Start() => RefreshAll();

    void Update()
    {
        RefreshShackles();
        RefreshOdds();
        RefreshOrgans();
        RefreshStatus();
    }

    void RefreshAll()
    {
        _lastUnlocked = _lastLostOrgans = _lastOddsPercent = -1;
        _lastStatus = null;
        Update();
    }

    void RefreshShackles()
    {
        if (shackleText == null || shackleSystem == null) return;

        int unlocked = shackleSystem.UnlockedCount;
        if (unlocked == _lastUnlocked) return;
        _lastUnlocked = unlocked;

        int total = shackleSystem.shackles != null ? shackleSystem.shackles.Length : 0;

        _sb.Clear();
        _sb.Append("SHACKLES  ");
        for (int i = 0; i < total; i++) _sb.Append(i < unlocked ? "[+]" : "[ ]");
        _sb.Append("   ").Append(unlocked).Append(" / ").Append(total).Append(" OPEN");

        shackleText.SetText(_sb);
    }

    void RefreshOdds()
    {
        if (oddsText == null || slotMachine == null) return;

        float chance = slotMachine.EffectiveChance;
        int percent = Mathf.RoundToInt(chance * 100f);
        if (percent == _lastOddsPercent) return;
        _lastOddsPercent = percent;

        _sb.Clear();
        _sb.Append("JACKPOT RISK  ").Append(percent).Append('%');

        oddsText.SetText(_sb);
        oddsText.color = chance <= safeThreshold ? safeColor
                       : chance >= dangerThreshold ? dangerColor
                       : warnColor;
    }

    void RefreshOrgans()
    {
        if (organText == null || organSystem == null) return;

        int lost = organSystem.GetLostCount();
        if (lost == _lastLostOrgans) return;
        _lastLostOrgans = lost;

        string[] names = organSystem.organNames;

        _sb.Clear();
        _sb.Append("BODY\n");
        for (int i = 0; i < names.Length; i++)
        {
            // Taken parts are struck through and dimmed rather than removed, so
            // the player can see exactly what has already gone.
            if (i < lost) _sb.Append("<color=#66333A><s>").Append(names[i]).Append("</s></color>");
            else _sb.Append(names[i]);

            if (i < names.Length - 1) _sb.Append('\n');
        }

        organText.SetText(_sb);
    }

    void RefreshStatus()
    {
        if (statusText == null) return;

        string status = BuildStatus();
        if (status == _lastStatus) return;
        _lastStatus = status;

        statusText.text = status;
    }

    string BuildStatus()
    {
        switch (GameState.Current)
        {
            case GameState.Phase.GameOver: return "";
            case GameState.Phase.Won:      return "";
            case GameState.Phase.Spinning: return "SPINNING...";
            case GameState.Phase.CardSelect: return "CHOOSE A CARD";
        }

        _sb.Clear();

        if (slotMachine != null && slotMachine.TempModifierPullsLeft > 0)
        {
            _sb.Append("WEIGHT SHIFT ")
               .Append(Mathf.RoundToInt(slotMachine.TempModifier * 100f))
               .Append("% - ")
               .Append(slotMachine.TempModifierPullsLeft)
               .Append(" PULL(S) LEFT");
        }

        if (cardSystem != null && cardSystem.LockedReel >= 0)
        {
            if (_sb.Length > 0) _sb.Append('\n');
            _sb.Append("REEL ").Append(cardSystem.LockedReel + 1)
               .Append(" LOCKED - ").Append(cardSystem.LockPullsLeft).Append(" PULL(S) LEFT");
        }

        if (_sb.Length == 0 && GameState.AcceptsPull)
            _sb.Append("PULL THE LEVER   [SPACE]");

        return _sb.ToString();
    }
}
