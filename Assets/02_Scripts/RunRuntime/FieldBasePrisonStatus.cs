using UnityEngine;

// Inspection only. Damage and rescue remain owned by the authored prison/base.
[DisallowMultipleComponent]
public sealed class FieldBasePrisonStatus : MonoBehaviour, IInteractable
{
    private FieldBaseController owner;
    private HarvestObjectHealth health;
    private void Awake() { owner = GetComponentInParent<FieldBaseController>(); health = GetComponent<HarvestObjectHealth>(); }
    public string InteractionText => owner != null ? owner.PrisonStatusText : string.Empty;
    public bool CanInteract(GameObject interactor) => interactor != null && owner != null && health != null && !health.IsDead;
    public void Interact(GameObject interactor)
    {
        if (CanInteract(interactor)) FindFirstObjectByType<ExpeditionHUD>()?.ShowWarning(InteractionText);
    }
}
