using UnityEngine;

public class FlickeringSpotlight : MonoBehaviour
{
    public bool forceLookDownwards = true;
    public float maxAngleOffset = 3.0f;
    public float moveSpeed = 10.0f;
    public float positionJitter = 0.02f;

    public bool flickerIntensity = true;
    public float minIntensity = 0.6f;
    public float maxIntensity = 1.4f;
    public float flickerSpeed = 20.0f;

    private Quaternion baseRotation;
    private Vector3 basePosition;
    private Light spotLight;
    private float randomSeed;

    void Start()
    {
        spotLight = GetComponentInChildren<Light>();

        if (forceLookDownwards)
        {
            transform.localRotation = Quaternion.Euler(90.0f, 0.0f, 0.0f);
        }

        baseRotation = transform.localRotation;
        basePosition = transform.localPosition;
        randomSeed = Random.Range(0.0f, 1000.0f);
    }

    void Update()
    {
        float noiseX = (Mathf.PerlinNoise(Time.time * moveSpeed, randomSeed) - 0.5f) * 2.0f;
        float noiseY = (Mathf.PerlinNoise(randomSeed, Time.time * moveSpeed) - 0.5f) * 2.0f;

        Quaternion rotationalJitter = Quaternion.Euler(noiseX * maxAngleOffset, noiseY * maxAngleOffset, 0.0f);
        transform.localRotation = baseRotation * rotationalJitter;

        transform.localPosition = basePosition + new Vector3(noiseX * positionJitter, 0.0f, noiseY * positionJitter);

        if (flickerIntensity && spotLight != null && spotLight.enabled)
        {
            float flickerNoise = Mathf.PerlinNoise(Time.time * flickerSpeed, randomSeed + 50.0f);
            spotLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, flickerNoise);
        }
    }
}