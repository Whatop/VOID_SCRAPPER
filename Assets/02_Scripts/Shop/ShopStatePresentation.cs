using UnityEngine;

[DisallowMultipleComponent]
public sealed class ShopStatePresentation : MonoBehaviour
{
    [SerializeField] private ShopStructure owner;
    [SerializeField] private SpriteRenderer hull;
    [SerializeField] private Sprite neutral;
    [SerializeField] private Sprite warning;
    [SerializeField] private Sprite hostileIntact;
    [SerializeField] private Sprite shieldBroken;
    [SerializeField] private SpriteRenderer serviceMarking;

    private void OnEnable()
    {
        if (owner == null) owner = GetComponent<ShopStructure>();
        if (owner == null) return;
        owner.StateChanged += Refresh;
        owner.ShieldChanged += ShieldChanged;
        Refresh(owner);
    }
    private void OnDisable()
    {
        if (owner == null) return;
        owner.StateChanged -= Refresh;
        owner.ShieldChanged -= ShieldChanged;
    }
    private void ShieldChanged(ShopStructure shop, float current, float maximum) => Refresh(shop);
    private void Refresh(ShopStructure shop)
    {
        if (hull != null)
        {
            hull.enabled = !shop.IsDead;
            hull.sprite = shop.CurrentShield <= 0 ? shieldBroken : shop.IsHostile ? hostileIntact :
                shop.CurrentState == ShopStructureState.Warning ? warning : neutral;
        }
        if (serviceMarking != null) serviceMarking.enabled = shop.isActiveAndEnabled && shop.CanTrade;
    }
}
