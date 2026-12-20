using UnityEngine;

public enum FieldBasePortalAvailability { Available, MissingStation, HostileStation, DestroyedStation }

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class FieldBaseTransferPortal : MonoBehaviour, IInteractable
{
    [SerializeField] private string interactionText = "포탈 진입";
    [SerializeField] private Transform destinationPoint;
    [SerializeField] private ShopStructure destinationShop;
    [SerializeField] private Vector2 destinationOffset;
    [SerializeField] private bool keepPlayerRotation = true;
    [SerializeField] private string missingDestinationWarning = "포탈 목적지가 연결되지 않았습니다.";
    [SerializeField] private string arrivalWarning = "중립 구역 포탈로 이동했습니다.";
    [SerializeField] private SpriteRenderer routeBadge;
    [SerializeField] private Sprite availableBadge;
    [SerializeField] private Sprite unavailableBadge;

    public string InteractionText => Availability == FieldBasePortalAvailability.Available
        ? interactionText : StatusText(Availability);
    public Transform DestinationPoint => destinationPoint;
    public FieldBasePortalAvailability Availability => Evaluate(destinationShop, destinationPoint);

    public static ShopStructure ResolveStation(Transform point)
    {
        var station = point != null ? point.GetComponentInParent<ShopStructure>() : null;
        return station != null && station.PortalArrivalPoint == point ? station : null;
    }

    public static FieldBasePortalAvailability Evaluate(ShopStructure station, Transform point)
    {
        if (!ReferenceEquals(station, null) && (station == null || station.IsDead))
            return FieldBasePortalAvailability.DestroyedStation;
        if (station == null || !station.isActiveAndEnabled || point == null || station.PortalArrivalPoint != point)
            return FieldBasePortalAvailability.MissingStation;
        return station.CanTrade ? FieldBasePortalAvailability.Available : FieldBasePortalAvailability.HostileStation;
    }

    public static string StatusText(FieldBasePortalAvailability status)
    {
        string suffix = status == FieldBasePortalAvailability.Available ? "available" :
            status == FieldBasePortalAvailability.HostileStation ? "hostile" :
            status == FieldBasePortalAvailability.DestroyedStation ? "destroyed" : "missing";
        if (VoidScrapperLocalizationService.HasInstance)
            return VoidScrapperLocalizationService.Instance.GetText("base.portal." + suffix);
        return status == FieldBasePortalAvailability.Available ? "상점 이동 가능" :
            status == FieldBasePortalAvailability.HostileStation ? "이동 불가 · 상점 적대" :
            status == FieldBasePortalAvailability.DestroyedStation ? "이동 불가 · 상점 파괴" : "이동 불가 · 연결된 상점 없음";
    }

    private void LateUpdate()
    {
        if (routeBadge != null) routeBadge.sprite = Availability == FieldBasePortalAvailability.Available
            ? availableBadge : unavailableBadge;
    }

    private void Reset()
    {
        Collider2D collider = GetComponent<Collider2D>();
        if (collider != null)
        {
            collider.isTrigger = true;
        }
    }

    public void ConfigureDestination(Transform point, Vector2 offset)
    {
        destinationPoint = point;
        destinationShop = ResolveStation(point);
        destinationOffset = offset;
    }

    public bool CanInteract(GameObject interactor)
    {
        // Keep the unavailable reason inspectable through the existing prompt.
        // Interact rechecks travel eligibility immediately before moving anyone.
        return isActiveAndEnabled && interactor != null;
    }

    public void Interact(GameObject interactor)
    {
        if (!isActiveAndEnabled || interactor == null)
        {
            return;
        }

        if (Availability != FieldBasePortalAvailability.Available)
        {
            ExpeditionHUD hud = FindFirstObjectByType<ExpeditionHUD>();
            if (hud != null)
            {
                hud.ShowWarning(StatusText(Availability));
            }

            AudioManager.Play(SoundEventIds.ActionDenied);
            return;
        }

        Transform root = interactor.transform;
        Rigidbody2D rb = interactor.GetComponentInParent<Rigidbody2D>();
        PlayerController2D controller = interactor.GetComponentInParent<PlayerController2D>();

        if (controller != null)
        {
            root = controller.transform;
        }
        else if (rb != null)
        {
            root = rb.transform;
        }

        Vector3 targetPosition = destinationPoint.position + (Vector3)destinationOffset;

        if (rb != null)
        {
            rb.position = targetPosition;
            rb.linearVelocity = Vector2.zero;
        }
        else
        {
            root.position = targetPosition;
        }

        if (!keepPlayerRotation)
        {
            root.rotation = destinationPoint.rotation;
        }

        ExpeditionHUD expeditionHUD = FindFirstObjectByType<ExpeditionHUD>();
        if (expeditionHUD != null)
        {
            expeditionHUD.ShowWarning(arrivalWarning);
        }

        AudioManager.PlayAt(SoundEventIds.EventComplete, targetPosition, 0.9f);
    }
}
