using UnityEngine;

public partial class ShotgunWeapon
{
    private LineRenderer aimSpreadLeft, aimSpreadRight;
    private Material aimSpreadMaterial;

    // Initial trajectory envelope at the aim plane, not predicted hits or damage.
    // The query never samples Random or changes the firing/recovery state.
    public bool TryGetSpreadAtDistance(float distance, out float minimum, out float maximum)
    {
        minimum = maximum = 0f;
        if (distance <= 0f) return false;
        float spread = ResolveShotSpread(ResolveAimChokeStrength());
        float range = GetProjectileRange(fallbackRange) * (weaponModifiers != null ? weaponModifiers.RangeMultiplier : 1f);
        int count = GetProjectileCount(fallbackProjectileCount);
        int slugLevel = weaponModifiers != null ? weaponModifiers.ShotgunSlugCouplerLevel : 0;
        bool convertSlug = slugLevel > 0 && count >= 2;
        int center = (count - 1) / 2;
        bool reachable = false;
        for (int i = 0; i < count; i++)
        {
            if (convertSlug && i == center + 1) continue;
            bool slug = convertSlug && i == center;
            float maximumTravel = range * (1f + projectileRangeVariation) * (slug && slugLevel >= 3 ? 1.1f : 1f);
            if (distance > maximumTravel) continue;
            float baseAngle = slug ? 0f : ResolvePelletBaseAngle(i, count, spread);
            float jitter = slug ? 0f : angleJitter;
            float rangeAngle = Mathf.Acos(Mathf.Clamp01(distance / maximumTravel)) * Mathf.Rad2Deg;
            float low = Mathf.Max(baseAngle - jitter, -rangeAngle);
            float high = Mathf.Min(baseAngle + jitter, rangeAngle);
            if (low > high) continue;
            float left = Mathf.Tan(low * Mathf.Deg2Rad) * distance;
            float right = Mathf.Tan(high * Mathf.Deg2Rad) * distance;
            minimum = reachable ? Mathf.Min(minimum, left) : left;
            maximum = reachable ? Mathf.Max(maximum, right) : right;
            reachable = true;
        }
        return reachable;
    }

    private void UpdateAimPreview()
    {
        if (playerController == null || !playerController.TryGetAimWorldPosition(out Vector2 aim) || Camera.main == null)
        {
            HideAimPreview();
            return;
        }
        Vector2 origin = firePoint != null ? (Vector2)firePoint.position : (Vector2)transform.position;
        Vector2 forward = GetAimDirection();
        float distance = Vector2.Dot(aim - origin, forward);
        bool reachable = TryGetSpreadAtDistance(distance, out float minimum, out float maximum);
        float pixel = Camera.main.orthographicSize * 2f / 270f;
        Vector2 side = new Vector2(-forward.y, forward.x);
        Vector2 center = reachable ? origin + forward * distance : aim;
        Color color = reachable ? new Color(1f, .67f, .3f, .72f) : new Color(.55f, .6f, .65f, .65f);
        // The small minimum gap keeps a point-like pattern readable under the existing cursor.
        minimum = reachable ? Mathf.Min(minimum, -3f * pixel) : -3f * pixel;
        maximum = reachable ? Mathf.Max(maximum, 3f * pixel) : 3f * pixel;
        EnsureAimPreview();
        DrawAimBracket(aimSpreadLeft, center + side * minimum, -side, forward, pixel, color);
        DrawAimBracket(aimSpreadRight, center + side * maximum, side, forward, pixel, color);
    }

    private void EnsureAimPreview()
    {
        if (aimSpreadLeft != null) return;
        aimSpreadMaterial = new Material(Shader.Find("Sprites/Default"));
        aimSpreadLeft = CreateAimBracket("Runtime_ShotgunSpread_Left");
        aimSpreadRight = CreateAimBracket("Runtime_ShotgunSpread_Right");
    }

    private LineRenderer CreateAimBracket(string name)
    {
        var root = new GameObject(name);
        root.layer = gameObject.layer;
        root.transform.SetParent(transform, false);
        var line = root.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 4;
        line.sharedMaterial = aimSpreadMaterial;
        var body = GetComponent<PlayerShipVisualController>()?.TargetSpriteRenderer;
        if (body != null) { line.sortingLayerID = body.sortingLayerID; line.sortingOrder = body.sortingOrder + 3; }
        return line;
    }

    private static void DrawAimBracket(LineRenderer line, Vector2 edge, Vector2 outward, Vector2 forward, float pixel, Color color)
    {
        Vector2 cap = outward * (2f * pixel), stem = forward * (3f * pixel);
        line.SetPosition(0, edge - cap - stem);
        line.SetPosition(1, edge - stem);
        line.SetPosition(2, edge + stem);
        line.SetPosition(3, edge - cap + stem);
        line.startWidth = line.endWidth = pixel;
        line.startColor = line.endColor = color;
        line.enabled = true;
    }

    private void HideAimPreview()
    {
        if (aimSpreadLeft != null) aimSpreadLeft.enabled = false;
        if (aimSpreadRight != null) aimSpreadRight.enabled = false;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (aimSpreadMaterial != null)
        {
            if (Application.isPlaying) Destroy(aimSpreadMaterial);
            else DestroyImmediate(aimSpreadMaterial);
        }
    }
}
