using System.Diagnostics;
using System.Text;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Runs RunSimulator over thousands of runs and reports the numbers.
///
/// Open: Tools > Spin To Lose > Balance Simulator
///
/// Tune here first, then move the value into the scene. Ten seconds of compute
/// beats a week of guessing, and the compounding probability in this game makes
/// intuition unreliable in a way that is genuinely hard to feel.
/// </summary>
public class BalanceSimulatorWindow : EditorWindow
{
    int _runs = 20000;
    int _seed = 12345;
    float _baseChance = 0.42f;
    int _shackles = 6;
    int _organs = 6;
    int _offerSize = 3;
    bool _forceFirstPullSafe = true;
    float _escalation = 0f;
    bool _allowOrganRegain = true;

    string _output = "Press Run to simulate.";
    Vector2 _scroll;

    [MenuItem("Tools/Spin To Lose/Balance Simulator")]
    public static void Open()
    {
        BalanceSimulatorWindow window = GetWindow<BalanceSimulatorWindow>("Balance Sim");
        window.minSize = new Vector2(460f, 460f);
        window.PullFromScene();
    }

    /// <summary>Seed the window from whatever the scene is currently set to.</summary>
    void PullFromScene()
    {
        SlotMachineLogic slot = FindAnyObjectByType<SlotMachineLogic>(FindObjectsInactive.Include);
        if (slot != null)
        {
            _baseChance = slot.jackpotChance;
            _forceFirstPullSafe = slot.forceFirstPullSafe;
            _escalation = slot.escalationPerShackle;
        }

        ShackleSystem shackleSystem = FindAnyObjectByType<ShackleSystem>(FindObjectsInactive.Include);
        if (shackleSystem != null && shackleSystem.shackles != null && shackleSystem.shackles.Length > 0)
            _shackles = shackleSystem.shackles.Length;

        OrganSystem organSystem = FindAnyObjectByType<OrganSystem>(FindObjectsInactive.Include);
        if (organSystem != null && organSystem.organNames != null && organSystem.organNames.Length > 0)
            _organs = organSystem.organNames.Length;

        CardSystem cardSystem = FindAnyObjectByType<CardSystem>(FindObjectsInactive.Include);
        if (cardSystem != null)
        {
            _offerSize = cardSystem.offerSize;
            _allowOrganRegain = cardSystem.allowOrganRegain;
        }
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("Run parameters", EditorStyles.boldLabel);

        _baseChance = EditorGUILayout.Slider("Base jackpot chance", _baseChance, 0f, 1f);
        _shackles = EditorGUILayout.IntSlider("Shackles required", _shackles, 1, 12);
        _organs = EditorGUILayout.IntSlider("Organs", _organs, 1, 12);
        _offerSize = EditorGUILayout.IntSlider("Cards offered", _offerSize, 1, 5);
        _forceFirstPullSafe = EditorGUILayout.Toggle("Force first pull safe", _forceFirstPullSafe);
        _escalation = EditorGUILayout.Slider("Escalation / shackle", _escalation, 0f, 0.30f);
        _allowOrganRegain = EditorGUILayout.Toggle("Allow organ regain", _allowOrganRegain);

        EditorGUILayout.Space();
        _runs = EditorGUILayout.IntField("Runs per strategy", _runs);
        _seed = EditorGUILayout.IntField("Seed", _seed);

        EditorGUILayout.Space();
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Run simulation", GUILayout.Height(28f))) RunSimulation();
            if (GUILayout.Button("Pull from scene", GUILayout.Height(28f), GUILayout.Width(130f))) PullFromScene();
        }

        if (GUILayout.Button("Sweep base chance 20% - 70%")) RunSweep();

        EditorGUILayout.Space();
        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        EditorGUILayout.TextArea(_output, GUILayout.ExpandHeight(true));
        EditorGUILayout.EndScrollView();
    }

    RunSimulator.Config BuildConfig(RunSimulator.Strategy strategy) => new RunSimulator.Config
    {
        baseJackpotChance = _baseChance,
        shacklesRequired = _shackles,
        organCount = _organs,
        offerSize = _offerSize,
        forceFirstPullSafe = _forceFirstPullSafe,
        strategy = strategy,
        escalationPerShackle = _escalation,
        allowOrganRegain = _allowOrganRegain
    };

    void RunSimulation()
    {
        Stopwatch sw = Stopwatch.StartNew();
        StringBuilder sb = new StringBuilder();

        sb.AppendLine($"{_runs:N0} runs per strategy   |   base jackpot {_baseChance:P0}   |   " +
                      $"{_shackles} shackles   |   {_organs} organs");
        sb.AppendLine(new string('-', 66));

        foreach (RunSimulator.Strategy strategy in
                 new[] { RunSimulator.Strategy.Random, RunSimulator.Strategy.Greedy })
        {
            RunSimulator.Summary s = RunSimulator.Simulate(BuildConfig(strategy), _runs, _seed);

            sb.AppendLine();
            sb.AppendLine(strategy == RunSimulator.Strategy.Random
                ? "RANDOM PICKS  (player who does not understand the cards)"
                : "GREEDY PICKS  (player who always takes the best option)");
            sb.AppendLine($"  Win rate            {s.WinRate:P1}");
            sb.AppendLine($"  Avg pulls per run   {s.AveragePulls:F1}");
            sb.AppendLine($"  Avg organs lost     {s.AverageOrgansLost:F2} of {_organs}");
            sb.AppendLine($"  Avg shackles (loss) {s.AverageShacklesOnLoss:F2} of {_shackles}");
            sb.AppendLine($"  Avg final odds      {s.AverageFinalChance:P1}");
            sb.AppendLine("  Shackles at run end:");

            int max = 1;
            for (int i = 0; i < s.ShackleHistogram.Length; i++) max = Mathf.Max(max, s.ShackleHistogram[i]);

            for (int i = 0; i < s.ShackleHistogram.Length; i++)
            {
                int count = s.ShackleHistogram[i];
                int bars = Mathf.RoundToInt(count / (float)max * 40f);
                sb.AppendLine($"    {i,2}  {new string('#', bars),-40} {count,7:N0}  ({count / (float)_runs:P1})");
            }
        }

        sw.Stop();
        sb.AppendLine();
        sb.AppendLine($"Simulated in {sw.ElapsedMilliseconds} ms.");
        sb.AppendLine();
        sb.AppendLine("Target for a roguelike floor: 25-30% win rate on Greedy.");
        sb.AppendLine("If Random is near 0% and Greedy is healthy, card choice carries the skill");
        sb.AppendLine("expression - that is the shape you want. If both are near 0%, the run is");
        sb.AppendLine("unwinnable regardless of play and the numbers need changing, not the player.");

        _output = sb.ToString();
        Repaint();
    }

    void RunSweep()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"Base chance sweep   |   {_shackles} shackles, {_organs} organs, " +
                      $"{_offerSize} cards offered   |   {_runs:N0} runs each");
        sb.AppendLine();
        sb.AppendLine("  base    random win    greedy win    greedy avg pulls");
        sb.AppendLine(new string('-', 56));

        float restore = _baseChance;
        for (float c = 0.20f; c <= 0.7051f; c += 0.05f)
        {
            _baseChance = c;
            RunSimulator.Summary rnd = RunSimulator.Simulate(
                BuildConfig(RunSimulator.Strategy.Random), _runs, _seed);
            RunSimulator.Summary grd = RunSimulator.Simulate(
                BuildConfig(RunSimulator.Strategy.Greedy), _runs, _seed);

            string marker = grd.WinRate >= 0.25f && grd.WinRate <= 0.30f ? "   <-- target band" : "";
            sb.AppendLine($"  {c,5:P0}   {rnd.WinRate,9:P1}   {grd.WinRate,11:P1}   {grd.AveragePulls,15:F1}{marker}");
        }
        _baseChance = restore;

        _output = sb.ToString();
        Debug.Log("[SpinToLose] Balance sweep complete - see the Balance Simulator window.");
        Repaint();
    }
}
