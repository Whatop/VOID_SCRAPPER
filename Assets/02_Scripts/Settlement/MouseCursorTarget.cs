using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class MouseCursorTarget : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    [Header("Cursor")]
    [SerializeField] private GameCursorType hoverCursor = GameCursorType.Hover;
    [SerializeField] private GameCursorType pressedCursor = GameCursorType.Pressed;
    [SerializeField] private GameCursorType disabledCursor = GameCursorType.Disabled;

    [Header("Reference")]
    [SerializeField] private Selectable selectable;

    private bool isHovering;
    private bool isPressed;
    internal bool HasPointer => isActiveAndEnabled && isHovering;
    internal GameCursorType RequestedCursor => !IsUsable() ? disabledCursor : isPressed ? pressedCursor : hoverCursor;

    private void Reset()
    {
        selectable = GetComponent<Selectable>();
    }

    private void Awake()
    {
        if (selectable == null)
        {
            selectable = GetComponent<Selectable>();
        }
    }
    private void OnDisable()
    {
        isHovering = false;
        isPressed = false;

        if (MouseCursorManager.Instance != null)
        {
            MouseCursorManager.Instance.ReleasePointerCursor(this);
        }
    }
    private void Update()
    {
        if (!isHovering)
        {
            return;
        }

        ApplyHoverCursor();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovering = true;
        isPressed = false;
        ApplyHoverCursor();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
        isPressed = false;

        if (MouseCursorManager.Instance != null)
        {
            MouseCursorManager.Instance.ReleasePointerCursor(this);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isPressed = true;

        if (MouseCursorManager.Instance == null)
        {
            return;
        }

        MouseCursorManager.Instance.SetPointerCursor(this);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;

        if (isHovering)
        {
            ApplyHoverCursor();
            return;
        }

        if (MouseCursorManager.Instance != null)
        {
            MouseCursorManager.Instance.ReleasePointerCursor(this);
        }
    }

    private void ApplyHoverCursor()
    {
        if (MouseCursorManager.Instance == null)
        {
            return;
        }

        MouseCursorManager.Instance.SetPointerCursor(this);
    }

    private bool IsUsable()
    {
        if (selectable == null)
        {
            return true;
        }

        return selectable.IsInteractable();
    }
}
