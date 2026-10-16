#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public class AudioTrimmerWindow : EditorWindow
{
    private AudioClip sourceClip;
    private float startTime = 0.0f;
    private float endTime = 1.0f;
    private AudioClip lastClip;

    [MenuItem("Tools/Audio Trimmer")]
    public static void ShowWindow()
    {
        GetWindow<AudioTrimmerWindow>("Audio Trimmer");
    }

    void OnGUI()
    {
        GUILayout.Label("Trim AudioClip to WAV", EditorStyles.boldLabel);
        sourceClip = (AudioClip)EditorGUILayout.ObjectField("Audio Clip", sourceClip, typeof(AudioClip), false);

        if (sourceClip == null)
        {
            EditorGUILayout.HelpBox("Drag an AudioClip here to trim it.", MessageType.Info);
            return;
        }

        if (sourceClip != lastClip)
        {
            startTime = 0.0f;
            endTime = sourceClip.length;
            lastClip = sourceClip;
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField($"Clip Length: {sourceClip.length:F3} seconds");
        startTime = EditorGUILayout.Slider("Start Time (s)", startTime, 0.0f, endTime);
        endTime = EditorGUILayout.Slider("End Time (s)", endTime, startTime, sourceClip.length);
        EditorGUILayout.LabelField($"New Duration: {(endTime - startTime):F3} seconds", EditorStyles.miniBoldLabel);
        EditorGUILayout.Space();

        if (GUILayout.Button("Save Trimmed Audio (.wav)", GUILayout.Height(32)))
        {
            TrimAndSaveWav(sourceClip, startTime, endTime);
        }
    }

    private void TrimAndSaveWav(AudioClip clip, float startSec, float endSec)
    {
        string assetPath = AssetDatabase.GetAssetPath(clip);
        AudioImporter importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;

        AudioClipLoadType originalLoadType = AudioClipLoadType.DecompressOnLoad;
        bool changedImporter = false;
        if (importer != null && importer.defaultSampleSettings.loadType != AudioClipLoadType.DecompressOnLoad)
        {
            var settings = importer.defaultSampleSettings;
            originalLoadType = settings.loadType;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
            changedImporter = true;
        }

        int frequency = clip.frequency;
        int channels = clip.channels;
        int startSample = Mathf.Clamp(Mathf.FloorToInt(startSec * frequency), 0, clip.samples - 1);
        int endSample = Mathf.Clamp(Mathf.FloorToInt(endSec * frequency), startSample + 1, clip.samples);
        int sampleCount = endSample - startSample;

        float[] samples = new float[sampleCount * channels];
        clip.GetData(samples, startSample);

        string directory = Path.GetDirectoryName(assetPath);
        string newPath = AssetDatabase.GenerateUniqueAssetPath(Path.Combine(directory, clip.name + "_Trimmed.wav"));

        using (FileStream fileStream = new FileStream(newPath, FileMode.Create))
        using (BinaryWriter writer = new BinaryWriter(fileStream))
        {
            int byteCount = samples.Length * 2;
            writer.Write(System.Text.Encoding.UTF8.GetBytes("RIFF"));
            writer.Write(36 + byteCount);
            writer.Write(System.Text.Encoding.UTF8.GetBytes("WAVE"));
            writer.Write(System.Text.Encoding.UTF8.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)channels);
            writer.Write(frequency);
            writer.Write(frequency * channels * 2);
            writer.Write((short)(channels * 2));
            writer.Write((short)16);
            writer.Write(System.Text.Encoding.UTF8.GetBytes("data"));
            writer.Write(byteCount);

            for (int i = 0; i < samples.Length; i++)
            {
                short intSample = (short)(Mathf.Clamp(samples[i], -1.0f, 1.0f) * short.MaxValue);
                writer.Write(intSample);
            }
        }

        if (changedImporter && importer != null)
        {
            var settings = importer.defaultSampleSettings;
            settings.loadType = originalLoadType;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }

        AssetDatabase.Refresh();
    }
}
#endif