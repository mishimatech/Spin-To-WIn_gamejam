using UnityEngine;

/// <summary>
/// Builds blood particle systems in code.
///
/// The project has no particle assets and no textures, so everything here is
/// constructed at runtime from primitives. That keeps the placeholder gore
/// self-contained - no art dependency, nothing to import, and it can be thrown
/// away wholesale when the real VFX pass happens.
/// </summary>
public static class BloodVFX
{
    public static readonly Color Arterial = new Color(0.45f, 0.02f, 0.03f, 1f);
    public static readonly Color Dark = new Color(0.22f, 0.01f, 0.02f, 1f);

    /// <summary>
    /// One-shot spray. Auto-destroys once the last particle dies.
    /// </summary>
    /// <param name="direction">Spray direction; Vector3.zero sprays outward in all directions.</param>
    public static ParticleSystem Burst(Vector3 position, Vector3 direction, Material material,
                                       int count = 60, float speed = 4f, float size = 0.06f,
                                       float lifetime = 1.4f, Transform parent = null)
    {
        GameObject go = new GameObject("BloodBurst");
        go.transform.position = position;
        if (parent != null) go.transform.SetParent(parent, true);
        if (direction.sqrMagnitude > 0.0001f) go.transform.rotation = Quaternion.LookRotation(direction);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.duration = 0.35f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.5f, lifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.4f, size);
        main.startColor = new ParticleSystem.MinMaxGradient(Arterial, Dark);
        main.gravityModifier = 1.6f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = Mathf.Max(count * 2, 200);
        main.playOnAwake = false;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });

        ParticleSystem.ShapeModule shape = ps.shape;
        if (direction.sqrMagnitude > 0.0001f)
        {
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = 0.05f;
        }
        else
        {
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.08f;
        }

        // Droplets thin out as they fall rather than vanishing at full size.
        ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
        sol.enabled = true;
        AnimationCurve shrink = new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(0.7f, 0.85f), new Keyframe(1f, 0.1f));
        sol.size = new ParticleSystem.MinMaxCurve(1f, shrink);

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Arterial, 0f), new GradientColorKey(Dark, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.65f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(g);

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.12f;
        renderer.lengthScale = 2.2f;
        renderer.material = material != null ? material : FallbackMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        ps.Play();
        Object.Destroy(go, lifetime + main.duration + 0.5f);
        return ps;
    }

    /// <summary>Continuous drip that follows a moving object. Caller destroys it.</summary>
    public static ParticleSystem Trail(Transform follow, Material material, float rate = 45f)
    {
        GameObject go = new GameObject("BloodTrail");
        go.transform.SetParent(follow, false);
        go.transform.localPosition = Vector3.zero;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
        main.startColor = new ParticleSystem.MinMaxGradient(Arterial, Dark);
        main.gravityModifier = 1.2f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = false;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = rate;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.06f;

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Arterial, 0f), new GradientColorKey(Dark, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(g);

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.1f;
        renderer.lengthScale = 2f;
        renderer.material = material != null ? material : FallbackMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        ps.Play();
        return ps;
    }

    static Material _fallback;

    /// <summary>
    /// Used only when the rig builder has not created the material asset. A
    /// runtime Shader.Find can fail in a player build because the shader may be
    /// stripped, so the rig builder creating a real asset is the correct path.
    /// </summary>
    static Material FallbackMaterial()
    {
        if (_fallback != null) return _fallback;

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        _fallback = new Material(shader) { color = Arterial };
        return _fallback;
    }
}
