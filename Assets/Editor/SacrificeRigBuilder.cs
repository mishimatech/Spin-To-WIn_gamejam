using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Creates the sacrifice rig: anchor transforms, placeholder materials, and a
/// wired SacrificeSequence.
///
/// Anchors are positioned from the actual chair, camera and slot machine in the
/// scene, so they land roughly right. They are plain empties - drag them in the
/// Scene view until the throw looks good.
///
/// Run: Tools > Spin To Lose > Build Sacrifice Rig
/// Safe to re-run; it replaces the previous rig.
/// </summary>
public static class SacrificeRigBuilder
{
    const string RigName = "SacrificeRig";
    const string MaterialFolder = "Assets/Art/Materials";

    [MenuItem("Tools/Spin To Lose/Build Sacrifice Rig")]
    public static void Build()
    {
        List<string> log = new List<string>();

        Material blood = CreateMaterial("Blood_Particle", BloodVFX.Arterial, log, unlit: true);
        Material flesh = CreateMaterial("Flesh_Placeholder", new Color(0.55f, 0.28f, 0.28f), log);
        Material card = CreateMaterial("Card_Placeholder", new Color(0.88f, 0.85f, 0.78f), log);

        GameObject existing = GameObject.Find(RigName);
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
            log.Add("Replaced the previous SacrificeRig.");
        }

        GameObject rig = new GameObject(RigName);
        Undo.RegisterCreatedObjectUndo(rig, "Build Sacrifice Rig");

        // --- Work out sensible anchor positions from the real scene -----------
        Transform chair = FindByName("chair");
        Transform machine = FindMachineRoot();
        Camera cam = Camera.main;

        // Sever point: roughly where a strapped-in arm would be - in front of and
        // below the camera, offset toward the machine side.
        Vector3 severPos = cam != null
            ? cam.transform.position + cam.transform.forward * 0.75f + Vector3.down * 0.45f + cam.transform.right * 0.3f
            : (chair != null ? chair.position + Vector3.up * 0.6f : Vector3.zero);

        // Intake: the face of the machine nearest the player.
        Vector3 intakePos;
        if (machine != null)
        {
            Renderer machineRenderer = machine.GetComponentInChildren<Renderer>();
            Bounds b = machineRenderer != null ? machineRenderer.bounds : new Bounds(machine.position, Vector3.one);
            intakePos = new Vector3(b.center.x, b.center.y + b.extents.y * 0.15f, b.max.z);
        }
        else
        {
            intakePos = severPos + Vector3.forward * 2f;
        }

        Vector3 ejectPos = intakePos + Vector3.down * 0.35f;
        Quaternion ejectRot = cam != null
            ? Quaternion.LookRotation((cam.transform.position - ejectPos).normalized, Vector3.up)
            : Quaternion.identity;

        Transform sever = MakeAnchor(rig.transform, "SeverPoint", severPos, Quaternion.identity);
        Transform intake = MakeAnchor(rig.transform, "MachineIntake", intakePos, Quaternion.identity);
        Transform eject = MakeAnchor(rig.transform, "CardEjectPoint", ejectPos, ejectRot);

        SacrificeSequence seq = rig.AddComponent<SacrificeSequence>();
        seq.severPoint = sever;
        seq.machineIntake = intake;
        seq.cardEjectPoint = eject;
        seq.machineRoot = machine;
        seq.bloodMaterial = blood;
        seq.fleshMaterial = flesh;
        seq.cardMaterial = card;

        log.Add($"SeverPoint at {severPos}, MachineIntake at {intakePos}, CardEjectPoint at {ejectPos}.");
        if (machine == null)
            log.Add("WARNING: could not find the slot machine root - the machine will not shudder. " +
                    "Assign SacrificeSequence.machineRoot by hand.");
        if (cam == null)
            log.Add("WARNING: no Camera tagged MainCamera - anchor placement fell back to defaults.");

        log.Add("OrganSystem now routes through this instead of the cut-to-black. " +
                "Delete the SacrificeRig to fall back to the blackout.");

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        Debug.Log("[SpinToLose] Sacrifice rig built:\n  - " + string.Join("\n  - ", log));
        Selection.activeGameObject = rig;
    }

    static Transform MakeAnchor(Transform parent, string name, Vector3 position, Quaternion rotation)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, rotation);
        return go.transform;
    }

    static Transform FindByName(string name)
    {
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
        {
            if (go.name == name) return go.transform;
        }
        return null;
    }

    /// <summary>The machine root is whatever SlotMachineLogic lives on.</summary>
    static Transform FindMachineRoot()
    {
        SlotMachineLogic slot = Object.FindAnyObjectByType<SlotMachineLogic>(FindObjectsInactive.Include);
        return slot != null ? slot.transform : null;
    }

    /// <summary>
    /// Creates a real material asset rather than a runtime Shader.Find, which can
    /// fail in a player build because the shader gets stripped when nothing
    /// references it.
    /// </summary>
    static Material CreateMaterial(string name, Color color, List<string> log, bool unlit = false)
    {
        string path = $"{MaterialFolder}/{name}.mat";

        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        if (!Directory.Exists(MaterialFolder))
        {
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();
        }

        Shader shader = unlit
            ? Shader.Find("Universal Render Pipeline/Particles/Unlit")
            : Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material mat = new Material(shader);
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (!unlit)
        {
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
        }

        AssetDatabase.CreateAsset(mat, path);
        log.Add($"Created {path}");
        return mat;
    }
}
