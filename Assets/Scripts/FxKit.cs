using UnityEngine;

// Builds its particle systems in code so the project needs no FX assets, then
// fires them off GameEvents. Each burst is a small pool of one system that is
// repositioned and replayed.
public class FxKit : MonoBehaviour
{
    [SerializeField] Color cyan = new Color(0f, 0.9f, 1f);
    [SerializeField] Color magenta = new Color(1f, 0.18f, 0.58f);
    [SerializeField] Color amber = new Color(1f, 0.7f, 0f);
    [SerializeField] Transform player;

    ParticleSystem landBurst;
    ParticleSystem deathBurst;
    ParticleSystem dashPuff;
    ParticleSystem collectBurst;
    ParticleSystem checkpointBurst;
    ParticleSystem motes;

    Material particleMaterial;

    void Awake()
    {
        particleMaterial = BuildParticleMaterial();

        landBurst = BuildBurst("FX Land", cyan, 18, 0.55f, 3.2f, 0.13f, ParticleSystemShapeType.Circle, 0.45f);
        deathBurst = BuildBurst("FX Death", magenta, 60, 0.8f, 8.5f, 0.16f, ParticleSystemShapeType.Sphere, 0.3f);
        dashPuff = BuildBurst("FX Dash", cyan, 14, 0.4f, 2.2f, 0.1f, ParticleSystemShapeType.Sphere, 0.25f);
        collectBurst = BuildBurst("FX Collect", amber, 26, 0.7f, 4.5f, 0.11f, ParticleSystemShapeType.Sphere, 0.2f);
        checkpointBurst = BuildBurst("FX Checkpoint", cyan, 40, 1.1f, 5f, 0.14f, ParticleSystemShapeType.Circle, 0.8f);

        motes = BuildMotes();
    }

    void OnEnable()
    {
        GameEvents.Landed += OnLanded;
        GameEvents.Died += OnDied;
        GameEvents.Dashed += OnDashed;
        GameEvents.Collected += OnCollected;
        GameEvents.CheckpointReached += OnCheckpoint;
    }

    void OnDisable()
    {
        GameEvents.Landed -= OnLanded;
        GameEvents.Died -= OnDied;
        GameEvents.Dashed -= OnDashed;
        GameEvents.Collected -= OnCollected;
        GameEvents.CheckpointReached -= OnCheckpoint;
    }

    void Update()
    {
        // Keep the ambient motes around the player so the volume can stay small.
        if (motes != null && player != null)
            motes.transform.position = player.position + Vector3.up * 2f;
    }

    void OnLanded(Vector3 at, float impact)
    {
        if (impact < 4f) return;
        Fire(landBurst, at + Vector3.down * 0.25f, Mathf.Clamp01(impact / 20f));
    }

    void OnDied(Vector3 at) { Fire(deathBurst, at, 1f); }
    void OnDashed(Vector3 at) { Fire(dashPuff, at, 1f); }
    void OnCollected(Vector3 at) { Fire(collectBurst, at, 1f); }
    void OnCheckpoint(string label, Vector3 at) { Fire(checkpointBurst, at, 1f); }

    void Fire(ParticleSystem system, Vector3 position, float scale)
    {
        if (system == null) return;

        system.transform.position = position;
        var main = system.main;
        main.startSizeMultiplier = Mathf.Lerp(0.06f, 0.16f, scale);
        system.Play();
    }

    // ---------- construction ----------

    static Material BuildParticleMaterial()
    {
        // Additive so particles bloom against the dark environment.
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        var material = new Material(shader) { name = "FX Additive" };
        material.SetFloat("_Surface", 1f);          // transparent
        material.SetFloat("_Blend", 1f);            // additive
        material.SetFloat("_ZWrite", 0f);
        material.renderQueue = 3000;
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        return material;
    }

    ParticleSystem BuildBurst(string name, Color color, int count, float lifetime,
                              float speed, float size, ParticleSystemShapeType shapeType, float radius)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);

        var system = go.AddComponent<ParticleSystem>();
        system.Stop();

        var main = system.main;
        main.duration = 1f;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = color;
        main.gravityModifier = 0.25f;
        main.maxParticles = count * 2;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = system.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = system.shape;
        shape.shapeType = shapeType;
        shape.radius = radius;

        var colorOverLife = system.colorOverLifetime;
        colorOverLife.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        colorOverLife.color = new ParticleSystem.MinMaxGradient(gradient);

        var sizeOverLife = system.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.material = particleMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        return system;
    }

    ParticleSystem BuildMotes()
    {
        var go = new GameObject("FX Motes");
        go.transform.SetParent(transform, false);

        var system = go.AddComponent<ParticleSystem>();
        system.Stop();

        var main = system.main;
        main.duration = 5f;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.35f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.07f);
        main.startColor = new ParticleSystem.MinMaxGradient(cyan * 0.7f, new Color(0.6f, 0.4f, 1f));
        main.maxParticles = 260;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = system.emission;
        emission.rateOverTime = 26f;

        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(46f, 26f, 34f);

        var noise = system.noise;
        noise.enabled = true;
        noise.strength = 0.35f;
        noise.frequency = 0.22f;

        var colorOverLife = system.colorOverLifetime;
        colorOverLife.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.75f, 0.25f),
                    new GradientAlphaKey(0.75f, 0.7f), new GradientAlphaKey(0f, 1f) });
        colorOverLife.color = new ParticleSystem.MinMaxGradient(gradient);

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.material = particleMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        system.Play();
        return system;
    }
}
