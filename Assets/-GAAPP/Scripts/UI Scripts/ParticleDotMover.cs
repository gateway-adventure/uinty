using UnityEngine;

/// <summary>
/// Drives a UI ParticleSystem so that calling SpawnAndMoveDot() bursts
/// dotCount dot particles outward from spawnPoint (a little "explosion"),
/// then either converges and animates them all toward targetPoint, or
/// (when behaviorMode is ExplodeAndPop) keeps each one flying outward on
/// its launch velocity while gravity arcs it downward, until it pops out
/// of existence at its own random time, like a firework spark. Wire
/// SpawnAndMoveDot() to a Button's OnClick event. Attach this to the
/// GameObject that owns the ParticleSystem component.
/// </summary>
[RequireComponent(typeof(ParticleSystem))]
public class ParticleDotMover : MonoBehaviour
{
    // Extra capacity per burst so a few rapid button presses can overlap
    // without particles being dropped.
    private const int BurstHeadroomMultiplier = 4;
    private const int MinLiveParticleCapacity = 64;

    /// <summary>
    /// ConvergeToTarget: existing behavior - explode outward from
    /// spawnPoint, then travel to and converge on targetPoint.
    /// ExplodeAndPop: burst outward from spawnPoint like a firework,
    /// keep flying on that launch velocity while gravity arcs each dot
    /// downward, until it randomly pops out of existence.
    /// </summary>
    public enum DotBehaviorMode
    {
        ConvergeToTarget,
        ExplodeAndPop
    }

    [Header("Behavior Mode")]
    public DotBehaviorMode behaviorMode = DotBehaviorMode.ConvergeToTarget;

    [Header("Travel Points")]
    public RectTransform spawnPoint;
    // Only used when behaviorMode is ConvergeToTarget.
    public RectTransform targetPoint;

    [Header("Burst")]
    // How many dots spawn per button press.
    public int dotCount = 8;
    // How far the dots scatter away from spawnPoint during the explosion.
    public float explosionRadius = 60f;
    // How long the explosion scatter lasts before the dots start traveling.
    public float explosionDuration = 0.15f;

    [Header("Timing")]
    // How long the travel phase (explosion end -> targetPoint) takes.
    // Only used when behaviorMode is ConvergeToTarget.
    public float travelDuration = 0.6f;
    // Delay between each successive dot starting its travel phase, so
    // they depart for targetPoint one after another instead of all at
    // once. 0 = all dots travel together. Only used when behaviorMode is
    // ConvergeToTarget.
    public float travelStagger = 0.08f;

    [Header("Explode And Pop (Firework)")]
    // Shortest time, after the explosion ends, before a dot can pop out
    // of existence. Only used when behaviorMode is ExplodeAndPop.
    public float minPopDelay = 0.2f;
    // Longest time, after the explosion ends, before a dot can pop out of
    // existence. Each dot rolls its own random delay between minPopDelay
    // and maxPopDelay. Only used when behaviorMode is ExplodeAndPop.
    public float maxPopDelay = 1.2f;
    // Downward acceleration applied on top of each dot's constant launch
    // velocity, in world units/second^2, so dots arc downward the longer
    // they fly instead of traveling in a perfectly straight line. Only
    // used when behaviorMode is ExplodeAndPop.
    public float fireworkGravity = 250f;

    [Header("Appearance")]
    public float dotSize = 3f;
    public Color dotColor = Color.white;
    // When enabled, each dot in a burst gets its own random color sampled
    // along a gradient built from themeController's palette, instead of
    // every dot sharing dotColor/the theme's single color slot.
    public bool randomizeDotColors = false;

    [Header("Theme")]
    // Auto-found via GetComponentInParent<ThemeController>() if left
    // unassigned, matching the convention used by Themeable.cs elsewhere
    // in this project. Assign explicitly since "prtical" is not nested
    // inside a themed page.
    public ThemeController themeController;
    // Which color slot in the ThemeController's palette this dot uses.
    [Range(0, 2)]
    public int c = 0;

    [Header("Trail")]
    // Fraction of each dot's total lifetime that its trail persists for.
    public float trailLifetimeFraction = 0.3f;
    // Base width of the trail, tapering to a point at its tail.
    public float trailWidth = 1.5f;
    // Dedicated material for the trail strip. Falls back to the dot's own
    // sprite material (sharedMaterial) if left unassigned.
    public Material trailMaterial;

    [Header("Draw Order")]
    // The Canvas is Screen Space - Camera, so its UI graphics sit at a fixed
    // world-space depth in front of renderCamera. This particle system is a
    // plain mesh renderer, not a Canvas graphic, so it is sorted against the
    // UI purely by camera distance; sitting at the exact same depth as the
    // canvas makes that sort a coin flip and the dots can end up drawn
    // behind everything. Nudging them this many world units toward the
    // camera makes them unambiguously nearer, so they always draw on top.
    public float cameraForwardOffset = 5f;
    // Falls back to Camera.main if left unassigned.
    public Camera renderCamera;

    private ParticleSystem dotParticleSystem;
    private ParticleSystem.Particle[] liveParticles;
    // Built from themeController's palette; randomizeDotColors samples a
    // random point along this to color each newly spawned dot.
    private Gradient themePaletteGradient;

    private void Awake()
    {
        dotParticleSystem = GetComponent<ParticleSystem>();
        int capacity = Mathf.Max(MinLiveParticleCapacity, dotCount * BurstHeadroomMultiplier);
        liveParticles = new ParticleSystem.Particle[capacity];
        if (renderCamera == null) renderCamera = Camera.main;
        SyncLayerToSpawnPoint();
        ConfigureParticleSystemModules(capacity);

        // ParticleSystem.Emit() is a no-op while the system is Stopped, so
        // it must be playing at all times for manual emits to take effect.
        // Looping keeps it playing indefinitely; emission stays disabled
        // below so no particles are created automatically.
        dotParticleSystem.Play();
    }

    private void OnEnable()
    {
        ThemeController.OnThemeChange += SyncThemeColor;
        FindThemeController();
        SyncThemeColor();
    }

    private void OnDisable()
    {
        ThemeController.OnThemeChange -= SyncThemeColor;
    }

    private void OnValidate()
    {
        FindThemeController();

        // Preview the themed color on the serialized field even in Edit
        // Mode; the live particle system itself is only touched at
        // runtime (see Awake/SyncThemeColor).
        if (themeController != null)
            dotColor = themeController.GetColor(c);
    }

    // Finds the nearest ThemeController this dot is a child of, by walking
    // up the hierarchy from this transform. Mirrors Themeable.cs.
    private void FindThemeController()
    {
        if (themeController != null) return;
        themeController = GetComponentInParent<ThemeController>();
    }

    /// <summary>
    /// Selects a different color slot from the ThemeController's palette
    /// and re-applies it. Mirrors Themeable.SetColor(int) so this
    /// component can be driven the same way from other scripts/UI.
    /// </summary>
    public void SetColor(int index)
    {
        c = index;
        SyncThemeColor();
    }

    /// <summary>
    /// Pulls the current color for slot c from themeController and applies
    /// it to dotColor, the particle system's default start color, and any
    /// dots currently in flight.
    /// </summary>
    public void SyncThemeColor()
    {
        if (themeController == null) return;
        dotColor = themeController.GetColor(c);
        BuildThemePaletteGradient();
        ApplyDotColor();
    }

    /// <summary>
    /// Rebuilds themePaletteGradient from themeController's full colors
    /// array (evenly spaced across the gradient), so randomizeDotColors
    /// can sample a color anywhere between the theme's palette entries
    /// rather than being limited to a single slot.
    /// </summary>
    private void BuildThemePaletteGradient()
    {
        if (themePaletteGradient == null) themePaletteGradient = new Gradient();

        if (themeController == null || themeController.colors == null || themeController.colors.Length == 0)
        {
            themePaletteGradient.SetKeys(
                new GradientColorKey[] { new GradientColorKey(dotColor, 0f), new GradientColorKey(dotColor, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(dotColor.a, 0f), new GradientAlphaKey(dotColor.a, 1f) });
            return;
        }

        Color[] paletteColors = themeController.colors;
        int paletteCount = paletteColors.Length;
        GradientColorKey[] colorKeys = new GradientColorKey[Mathf.Max(paletteCount, 1)];
        GradientAlphaKey[] alphaKeys = new GradientAlphaKey[Mathf.Max(paletteCount, 1)];

        if (paletteCount == 1)
        {
            colorKeys[0] = new GradientColorKey(paletteColors[0], 0f);
            alphaKeys[0] = new GradientAlphaKey(paletteColors[0].a, 0f);
        }
        else
        {
            for (int i = 0; i < paletteCount; i++)
            {
                float t = (float)i / (paletteCount - 1);
                colorKeys[i] = new GradientColorKey(paletteColors[i], t);
                alphaKeys[i] = new GradientAlphaKey(paletteColors[i].a, t);
            }
        }

        themePaletteGradient.SetKeys(colorKeys, alphaKeys);
    }

    /// <summary>
    /// Pushes dotColor onto the particle system's default start color and
    /// onto every currently live particle, so an in-flight burst re-tints
    /// immediately when the theme changes.
    /// </summary>
    private void ApplyDotColor()
    {
        if (dotParticleSystem == null || liveParticles == null) return;

        ParticleSystem.MainModule main = dotParticleSystem.main;
        main.startColor = dotColor;

        // Each in-flight dot already rolled its own independent color at
        // spawn time; leave those alone instead of overwriting them here.
        if (randomizeDotColors) return;

        int liveCount = dotParticleSystem.GetParticles(liveParticles);
        for (int i = 0; i < liveCount; i++)
        {
            ParticleSystem.Particle particle = liveParticles[i];
            particle.startColor = dotColor;
            liveParticles[i] = particle;
        }
        if (liveCount > 0) dotParticleSystem.SetParticles(liveParticles, liveCount);
    }

    /// <summary>
    /// Puts this GameObject on the same Unity Layer as spawnPoint, so the
    /// particle is culled/rendered consistently with the object it visually
    /// belongs to (e.g. staying on the "UI" layer alongside the rest of the
    /// page) even if this effect gets moved or reused elsewhere.
    /// </summary>
    private void SyncLayerToSpawnPoint()
    {
        if (spawnPoint == null) return;
        gameObject.layer = spawnPoint.gameObject.layer;
    }

    /// <summary>
    /// Configures the particle system so it never emits or moves on its
    /// own; all emission and motion is driven manually by this script.
    /// </summary>
    private void ConfigureParticleSystemModules(int capacity)
    {
        ParticleSystem.MainModule main = dotParticleSystem.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = explosionDuration + Mathf.Max(travelDuration, maxPopDelay);
        main.startSpeed = 0f;
        main.startSize = dotSize;
        main.startColor = dotColor;
        main.maxParticles = capacity;

        ParticleSystem.EmissionModule emission = dotParticleSystem.emission;
        emission.enabled = false;

        ParticleSystem.ShapeModule shape = dotParticleSystem.shape;
        shape.enabled = false;

        ConfigureTrail();

        // Push this renderer to the very end of its sorting layer as a
        // second line of defense alongside the camera-forward nudge below.
        ParticleSystemRenderer renderer = GetComponent<ParticleSystemRenderer>();
        renderer.sortingOrder = short.MaxValue;
        renderer.trailMaterial = trailMaterial != null ? trailMaterial : renderer.sharedMaterial;
    }

    /// <summary>
    /// Enables and configures the particle system's built-in Trails
    /// module so each dot leaves a fading, tapering tail as it moves.
    /// Trails follow whatever position this script assigns each frame,
    /// so they work the same way during both the explosion and travel
    /// phases.
    /// </summary>
    private void ConfigureTrail()
    {
        ParticleSystem.TrailModule trails = dotParticleSystem.trails;
        trails.enabled = true;
        trails.mode = ParticleSystemTrailMode.PerParticle;
        trails.ratio = 1f;
        trails.worldSpace = true;
        trails.dieWithParticles = true;
        trails.minVertexDistance = 0.05f;
        trails.lifetime = new ParticleSystem.MinMaxCurve(trailLifetimeFraction);
        trails.textureMode = ParticleSystemTrailTextureMode.Stretch;
        trails.inheritParticleColor = true;

        AnimationCurve taperCurve = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(1f, 0f));
        trails.widthOverTrail = new ParticleSystem.MinMaxCurve(trailWidth, taperCurve);

        Gradient fadeGradient = new Gradient();
        fadeGradient.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        trails.colorOverTrail = new ParticleSystem.MinMaxGradient(fadeGradient);
    }

    /// <summary>
    /// Returns worldPosition moved slightly toward renderCamera, so this
    /// particle's depth is never tied with the Canvas UI it travels over.
    /// </summary>
    private Vector3 BiasTowardCamera(Vector3 worldPosition)
    {
        if (renderCamera == null) return worldPosition;
        Vector3 towardCamera = (renderCamera.transform.position - worldPosition).normalized;
        return worldPosition + towardCamera * cameraForwardOffset;
    }

    /// <summary>
    /// Bursts dotCount dots outward from spawnPoint. In ConvergeToTarget
    /// mode they then travel toward targetPoint; in ExplodeAndPop mode
    /// they instead hold at their scattered position and each pops out
    /// of existence at its own random time. Wire this to a Button's
    /// OnClick event.
    /// </summary>
    public void SpawnAndMoveDot()
    {
        if (spawnPoint == null)
        {
            Debug.LogWarning("ParticleDotMover: spawnPoint is not assigned.", this);
            return;
        }
        if (behaviorMode == DotBehaviorMode.ConvergeToTarget && targetPoint == null)
        {
            Debug.LogWarning("ParticleDotMover: targetPoint is not assigned.", this);
            return;
        }

        Vector3 origin = spawnPoint.position;

        for (int i = 0; i < dotCount; i++)
        {
            // The explosion scatter direction and distance fraction for
            // this dot are packed into "velocity" (unused by our manual
            // simulation otherwise) so LateUpdate can recover them later
            // without needing a separate per-particle tracking structure.
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float radiusScale = Random.Range(0.4f, 1f);
            Vector3 scatterDirection = spawnPoint.right * Mathf.Cos(angle) + spawnPoint.up * Mathf.Sin(angle);

            float totalLifetime;
            float packedRotation;

            if (behaviorMode == DotBehaviorMode.ExplodeAndPop)
            {
                // Each dot rolls its own random delay before popping out
                // of existence; the particle system removes it
                // automatically once its lifetime runs out, so no extra
                // per-particle state needs to be packed for this mode.
                float popDelay = Random.Range(minPopDelay, maxPopDelay);
                packedRotation = 0f;
                totalLifetime = explosionDuration + popDelay;
            }
            else
            {
                // Each dot waits travelStagger seconds longer than the one
                // before it before starting its travel phase, so the burst
                // departs for targetPoint one dot at a time. The delay is
                // packed into "rotation" (also unused here - a radially
                // symmetric sprite looks identical at any rotation) and the
                // particle's total lifetime is extended to cover the wait.
                float travelStartDelay = i * travelStagger;
                packedRotation = travelStartDelay;
                totalLifetime = explosionDuration + travelStartDelay + travelDuration;
            }

            ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
            {
                position = BiasTowardCamera(origin),
                velocity = scatterDirection * radiusScale,
                rotation = packedRotation,
                startLifetime = totalLifetime,
                startSize = dotSize,
                startColor = GetDotColor()
            };
            dotParticleSystem.Emit(emitParams, 1);
        }
    }

    /// <summary>
    /// Returns the color to use for the next spawned dot: a random point
    /// along themePaletteGradient (built from themeController's palette)
    /// when randomizeDotColors is enabled, otherwise dotColor (which
    /// itself follows the theme when themeController is assigned).
    /// </summary>
    private Color GetDotColor()
    {
        if (!randomizeDotColors) return dotColor;
        if (themePaletteGradient == null) BuildThemePaletteGradient();
        return themePaletteGradient.Evaluate(Random.value);
    }

    private void LateUpdate()
    {
        int liveCount = dotParticleSystem.GetParticles(liveParticles);
        if (liveCount == 0) return;

        Vector3 origin = spawnPoint.position;

        if (behaviorMode == DotBehaviorMode.ExplodeAndPop)
        {
            UpdateExplodeAndPopParticles(liveCount, origin);
        }
        else
        {
            UpdateConvergeToTargetParticles(liveCount, origin);
        }

        dotParticleSystem.SetParticles(liveParticles, liveCount);
    }

    /// <summary>
    /// Advances every live particle through the explosion scatter and
    /// then the converge-on-targetPoint travel phase (ConvergeToTarget
    /// mode).
    /// </summary>
    private void UpdateConvergeToTargetParticles(int liveCount, Vector3 origin)
    {
        Vector3 destination = targetPoint.position;

        for (int i = 0; i < liveCount; i++)
        {
            ParticleSystem.Particle particle = liveParticles[i];
            float elapsed = particle.startLifetime - particle.remainingLifetime;
            float travelStartDelay = particle.rotation;
            float travelStart = explosionDuration + travelStartDelay;
            Vector3 scatterOffset = particle.velocity * explosionRadius;
            Vector3 scatteredPosition = origin + scatterOffset;

            Vector3 position;
            if (elapsed < explosionDuration)
            {
                // Explosion phase: ease outward from the origin.
                float t = explosionDuration > 0f ? elapsed / explosionDuration : 1f;
                float eased = 1f - (1f - t) * (1f - t);
                position = origin + scatterOffset * eased;
            }
            else if (elapsed < travelStart)
            {
                // Waiting phase: hold at the scattered position until
                // this dot's turn to depart for targetPoint.
                position = scatteredPosition;
            }
            else
            {
                // Travel phase: converge from the scattered position to
                // the destination.
                float t = travelDuration > 0f ? (elapsed - travelStart) / travelDuration : 1f;
                t = Mathf.Clamp01(t);
                float smooth = t * t * (3f - 2f * t);
                position = Vector3.Lerp(scatteredPosition, destination, smooth);
            }

            particle.position = BiasTowardCamera(position);
            liveParticles[i] = particle;
        }
    }

    /// <summary>
    /// Advances every live particle outward from spawnPoint at its
    /// constant launch velocity while gravity steadily pulls it downward
    /// (ExplodeAndPop / firework mode) - the dot never holds in place,
    /// it keeps flying and arcs downward the longer it's alive, until
    /// its randomly rolled lifetime runs out and the particle system
    /// removes it, i.e. it pops out of existence mid-flight.
    /// </summary>
    private void UpdateExplodeAndPopParticles(int liveCount, Vector3 origin)
    {
        // particle.velocity packs (scatterDirection * radiusScale) at spawn
        // time; explosionRadius/explosionDuration converts that into an
        // actual world-units/second speed, so the dot covers
        // explosionRadius world units over explosionDuration seconds and
        // then simply keeps going at that same speed instead of stopping.
        float explosionSpeed = explosionDuration > 0f ? explosionRadius / explosionDuration : explosionRadius;

        for (int i = 0; i < liveCount; i++)
        {
            ParticleSystem.Particle particle = liveParticles[i];
            float elapsed = particle.startLifetime - particle.remainingLifetime;
            Vector3 launchVelocity = particle.velocity * explosionSpeed;

            // Standard projectile motion: constant launch velocity plus a
            // downward offset that grows with the square of elapsed time,
            // so the dot's path curves into a falling arc the longer it
            // flies rather than staying a straight line.
            Vector3 gravityOffset = Vector3.down * (0.5f * fireworkGravity * elapsed * elapsed);
            Vector3 position = origin + launchVelocity * elapsed + gravityOffset;

            particle.position = BiasTowardCamera(position);
            liveParticles[i] = particle;
        }
    }
}
