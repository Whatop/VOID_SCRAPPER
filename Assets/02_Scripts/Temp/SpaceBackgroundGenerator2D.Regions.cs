using UnityEngine;

public partial class SpaceBackgroundGenerator2D
{
    [Header("Authored Region Plates")]
    [SerializeField] private SpriteRenderer regionPlate;
    [SerializeField] private Sprite[] regionPlates;
    [SerializeField] private bool tutorialRegionPresentation;
    private RunManager regionRun;
    private bool regionPresentationActive;
    // Retained as legacy identity metadata for existing authored references, never drawn in parallax mode.
    public Sprite CurrentRegionPlate => regionPlate != null ? regionPlate.sprite : null;

    [Header("Repeatable Region Parallax")]
    [SerializeField] private SpriteRenderer farSpace;
    [SerializeField] private SpriteRenderer midStars;
    [SerializeField] private SpriteRenderer nearDebris;
    [Tooltip("Screen-relative travel per unit of camera travel. Larger values move more.")]
    [SerializeField, Range(0f, 1f)] private float farSpaceParallax = .08f;
    [SerializeField, Range(0f, 1f)] private float midStarsParallax = .28f;
    [SerializeField, Range(0f, 1f)] private float nearDebrisParallax = .60f;
    [Tooltip("Tutorial, A, B, C, Final. Multiplicative tint only; never brightens authored pixels.")]
    [SerializeField] private Color[] regionParallaxTints =
    {
        new Color(.70f, .90f, 1f), new Color(.70f, 1f, .50f),
        new Color(1f, .45f, .16f), new Color(.55f, .75f, 1f), new Color(.90f, .42f, 1f)
    };
    public bool UsesRegionParallax => farSpace != null && farSpace.sprite != null &&
        midStars != null && midStars.sprite != null && nearDebris != null && nearDebris.sprite != null;
    public int CurrentRegionBackgroundIndex { get; private set; }

    public static int RegionPlateIndex(bool tutorial, ExpeditionDepth depth)
        => tutorial ? 0 : depth == ExpeditionDepth.FinalNetwork ? 4 :
            depth == ExpeditionDepth.DeepZone2 ? 3 : depth == ExpeditionDepth.DeepZone1 ? 2 : 1;

    private bool BeginRegionPresentation()
    {
        if (!UsesRegionParallax && (regionPlate == null || regionPlates == null || regionPlates.Length != 5)) return false;
        ResolveTargetCamera();
        Transform presentationRoot = UsesRegionParallax ? farSpace.transform.parent : regionPlate.transform.parent;
        if (authoredNormalBackgroundRoot != null && authoredNormalBackgroundRoot != presentationRoot)
            authoredNormalBackgroundRoot.gameObject.SetActive(false);
        if (generatedRoot != null && generatedRoot != presentationRoot)
            generatedRoot.gameObject.SetActive(false);
        if (minimalBackgroundRoot != null) minimalBackgroundRoot.gameObject.SetActive(false);
        regionPresentationActive = true;
        generatedRoot = presentationRoot;
        generatedRoot.gameObject.SetActive(true);
        if (UsesRegionParallax && regionPlate != null) regionPlate.gameObject.SetActive(false);
        UnbindRegionPresentation();
        regionRun = RunManager.Instance;
        if (regionRun != null)
        {
            regionRun.RegionChanged += OnRegionPresentationChanged;
            regionRun.RunStarted += OnRegionRunStarted;
            regionRun.RunEnded += OnRegionRunEnded;
        }
        SelectRegionPlate(regionRun != null && regionRun.HasActiveRun
            ? regionRun.CurrentRun.ExpeditionDepth : ExpeditionDepth.Normal);
        CacheBackgroundRendererLists();
        FitRegionPlate();
        return true;
    }
    private void SelectRegionPlate(ExpeditionDepth depth)
    {
        CurrentRegionBackgroundIndex = RegionPlateIndex(tutorialRegionPresentation, depth);
        if (regionPlate != null && regionPlates != null && regionPlates.Length == 5)
            regionPlate.sprite = regionPlates[CurrentRegionBackgroundIndex];
        if (UsesRegionParallax)
        {
            KillTemporaryBossBackgroundTween();
            Color tint = regionParallaxTints != null && regionParallaxTints.Length == 5
                ? regionParallaxTints[CurrentRegionBackgroundIndex] : Color.white;
            farSpace.color = midStars.color = nearDebris.color = tint;
            // Reuse the existing encounter fade/restore owner and timings for these three layers.
            dynamicLiteFarRenderer = farSpace; dynamicLiteNebulaRenderer = midStars; dynamicLiteDetailRenderer = nearDebris;
            dynamicLiteFarBaseColor = dynamicLiteNebulaBaseColor = dynamicLiteDetailBaseColor = tint;
            dynamicLiteBaseColorsCaptured = true;
        }
        else if (regionPlate != null) regionPlate.color = Color.white;
        SetRegionPresentationVisible(true);
    }
    private void OnRegionPresentationChanged(ExpeditionDepth previous, ExpeditionDepth next) => SelectRegionPlate(next);
    private void OnRegionRunStarted(RunContext run) => SelectRegionPlate(run.ExpeditionDepth);
    private void OnRegionRunEnded(RunResultData result) => SetRegionPresentationVisible(false);
    private void SetRegionPresentationVisible(bool visible)
    {
        if (UsesRegionParallax)
        {
            farSpace.enabled = midStars.enabled = nearDebris.enabled = visible;
            if (regionPlate != null) regionPlate.enabled = false;
        }
        else if (regionPlate != null) regionPlate.enabled = visible;
    }
    private void UnbindRegionPresentation()
    {
        if (regionRun != null)
        {
            regionRun.RegionChanged -= OnRegionPresentationChanged;
            regionRun.RunStarted -= OnRegionRunStarted;
            regionRun.RunEnded -= OnRegionRunEnded;
        }
        regionRun = null;
    }
    private void FitRegionPlate()
    {
        if (UsesRegionParallax)
        {
            if (targetCamera == null || !generatedRoot.gameObject.activeInHierarchy) return;
            // Read the rendered view at the existing pre-render boundary, after camera follow.
            // A camera can also override its view matrix without moving its Transform.
            Vector2 cameraPosition = targetCamera.cameraToWorldMatrix.MultiplyPoint3x4(Vector3.zero);
            Vector2 halfView = new Vector2(targetCamera.orthographicSize * targetCamera.aspect, targetCamera.orthographicSize);
            PositionParallaxLayer(farSpace, farSpaceParallax, cameraPosition, halfView);
            PositionParallaxLayer(midStars, midStarsParallax, cameraPosition, halfView);
            PositionParallaxLayer(nearDebris, nearDebrisParallax, cameraPosition, halfView);
            return;
        }
        if (targetCamera == null || regionPlate == null || regionPlate.sprite == null) return;
        // One authored 480x270 composition follows the rendered camera, with aspect-preserving cover.
        Vector3 position = targetCamera.transform.position;
        regionPlate.transform.position = new Vector3(position.x, position.y, backgroundZ);
        Vector2 size = regionPlate.sprite.bounds.size;
        float height = targetCamera.orthographicSize * 2f;
        float scale = Mathf.Max(height / size.y, height * targetCamera.aspect / size.x);
        regionPlate.transform.localScale = Vector3.one * scale;
    }

    // Absolute, pixel-quantized phase avoids accumulated drift, even across teleports or negative coordinates.
    // Centered wrapping changes position by exactly one complete tile, leaving the visible pattern identical.
    public static Vector2 WrappedParallaxOffset(Vector2 cameraPosition, float factor, Vector2 tileSize, float ppu)
    {
        Vector2 phase = cameraPosition * Mathf.Clamp01(factor);
        phase.x = Mathf.Round(phase.x * ppu) / ppu;
        phase.y = Mathf.Round(phase.y * ppu) / ppu;
        return new Vector2(Mathf.Repeat(phase.x + tileSize.x * .5f, tileSize.x) - tileSize.x * .5f,
            Mathf.Repeat(phase.y + tileSize.y * .5f, tileSize.y) - tileSize.y * .5f);
    }
    public static Vector2 ParallaxCoverage(Vector2 halfView, Vector2 tileSize)
        // Even tile counts keep the center UV phase fixed when the camera changes zoom/aspect.
        => new Vector2(2f * tileSize.x * Mathf.Ceil((halfView.x + .0625f) / tileSize.x + .5f),
            2f * tileSize.y * Mathf.Ceil((halfView.y + .0625f) / tileSize.y + .5f));

    private void PositionParallaxLayer(SpriteRenderer layer, float factor, Vector2 cameraPosition, Vector2 halfView)
    {
        Vector2 tileSize = layer.sprite.bounds.size;
        float ppu = layer.sprite.pixelsPerUnit;
        Vector2 phase = WrappedParallaxOffset(cameraPosition, factor, tileSize, ppu);
        // Only the screen-relative phase belongs on the sprite pixel grid. Rounding the
        // camera anchor separately leaves round(camera) - camera in the rendered offset:
        // a half-pixel sawtooth every time the smoothly moving camera crosses a pixel.
        // Follow the view exactly so an unchanged phase stays fixed on screen. These
        // presentation Transforms may be fractional in world space; their view offsets aren't.
        Vector2 position = cameraPosition - phase;
        layer.transform.position = new Vector3(position.x, position.y, backgroundZ);
        Vector2 coverage = ParallaxCoverage(halfView, tileSize);
        if (layer.size != coverage) layer.size = coverage;
    }
}
