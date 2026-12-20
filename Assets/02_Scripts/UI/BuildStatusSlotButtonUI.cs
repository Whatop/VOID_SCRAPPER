using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public class BuildStatusSlotButtonUI : MonoBehaviour, ISelectHandler
{
    [Header("References")]
    [SerializeField] private Button button;
    [SerializeField] private Image iconImage;
    [SerializeField] private Image rarityFrameImage;
    [SerializeField] private TextMeshProUGUI amountText;
    [SerializeField] private TextMeshProUGUI kindText;
    [SerializeField] private GameObject amountRoot;
    [SerializeField] private GameObject selectedRoot;
    [SerializeField] private GameObject ownedRoot;
    [SerializeField] private GameObject unownedRoot;
    [SerializeField] private Image unownedOverlayImage;

    [Header("Fallback")]
    [SerializeField] private Sprite fallbackIcon;
    [SerializeField] private Color fallbackRarityColor = Color.white;
    [SerializeField] private Color ownedIconColor = Color.white;
    [SerializeField] private Color unownedIconColor = new Color(0.35f, 0.35f, 0.35f, 0.7f);
    [SerializeField] private Color unownedOverlayColor = new Color(0f, 0f, 0f, 0.5f);

    [Header("Authored Equipment Frames")]
    [SerializeField] private Image stateFrameImage;
    [SerializeField] private Image equippedMarkerImage;
    [SerializeField] private Image lockedMarkerImage;
    [SerializeField] private Sprite idleFrame, selectedFrame, equippedFrame, lockedFrame;
    private bool frameSelected, frameEquipped, frameLocked;
    private Action clicked;
    public void SetEquipped(bool equipped) { frameEquipped = equipped; RefreshFrame(); }
    public void SetLocked(bool locked) { frameLocked = locked; RefreshFrame(); }
    private void RefreshFrame()
    {
        if (stateFrameImage == null || idleFrame == null) return;
        stateFrameImage.sprite = lockedMarkerImage != null
            ? (frameSelected ? selectedFrame : idleFrame)
            : frameLocked ? lockedFrame : frameSelected ? selectedFrame : frameEquipped ? equippedFrame : idleFrame;
        stateFrameImage.color = Color.white;
        if (lockedMarkerImage != null) lockedMarkerImage.enabled = frameLocked;
        if (equippedMarkerImage != null) equippedMarkerImage.enabled = frameEquipped && !frameLocked && (lockedMarkerImage != null || frameSelected);
    }

    public Button Button => button;

    public void SetKindLabel(string label)
    {
        if (kindText != null) kindText.text = label;
    }

    public void OnSelect(BaseEventData eventData)
    {
        clicked?.Invoke();
        ScrollRect scroll = GetComponentInParent<ScrollRect>();
        if (scroll == null || scroll.viewport == null || scroll.content == null) return;
        Canvas.ForceUpdateCanvases();
        Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, transform);
        Rect view = scroll.viewport.rect;
        float offset = bounds.max.y > view.yMax ? view.yMax - bounds.max.y :
            bounds.min.y < view.yMin ? view.yMin - bounds.min.y : 0;
        scroll.StopMovement();
        scroll.content.anchoredPosition += new Vector2(0, offset);
    }

    private void Reset()
    {
        button = GetComponent<Button>();

        if (iconImage == null)
        {
            iconImage = GetComponentInChildren<Image>(true);
        }
    }

    private void Awake()
    {
        CacheReferences();

        if (button != null)
        {
            button.onClick.AddListener(HandleClicked);
        }
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(HandleClicked);
        }
    }

    /// <summary>
    /// 기존 프리팹/호출부 호환용 단순 바인딩입니다.
    /// </summary>
    public void Bind(Sprite icon, Action onClicked)
    {
        Bind(icon, string.Empty, fallbackRarityColor, true, onClicked);
    }

    /// <summary>
    /// TAB 패시브 보관함 슬롯 바인딩입니다.
    /// </summary>
    public void Bind(
        Sprite icon,
        string amountLabel,
        Color rarityColor,
        bool owned,
        Action onClicked)
    {
        CacheReferences();

        clicked = onClicked;
        SetIcon(icon != null ? icon : fallbackIcon, owned);
        SetAmountLabel(amountLabel);
        SetRarityColor(rarityColor);
        SetOwned(owned);
        SetSelected(false);

        if (button != null)
        {
            button.interactable = true;
        }
    }

    public void SetSelected(bool selected)
    {
        frameSelected = selected; RefreshFrame();
        if (selectedRoot != null)
        {
            selectedRoot.SetActive(selected && stateFrameImage == null);
        }
    }

    public void SetOwned(bool owned)
    {
        frameEquipped = false; frameLocked = !owned; RefreshFrame();
        if (ownedRoot != null)
        {
            ownedRoot.SetActive(owned);
        }

        if (unownedRoot != null)
        {
            unownedRoot.SetActive(!owned);
        }

        if (iconImage != null)
        {
            iconImage.color = owned ? ownedIconColor : unownedIconColor;
        }

        if (unownedOverlayImage != null)
        {
            unownedOverlayImage.gameObject.SetActive(!owned);
            unownedOverlayImage.color = unownedOverlayColor;
        }
    }

    public void SetAmountLabel(string label)
    {
        bool visible = !string.IsNullOrWhiteSpace(label);

        if (amountRoot != null)
        {
            amountRoot.SetActive(visible);
        }

        if (amountText != null)
        {
            amountText.gameObject.SetActive(visible);
            amountText.text = visible ? label : string.Empty;
        }
    }

    public void SetRarityColor(Color color)
    {
        if (rarityFrameImage != null)
        {
            rarityFrameImage.color = color;
        }
    }

    private void CacheReferences()
    {
        if (button == null)
        {
            button = GetComponent<Button>();
        }
    }

    private void SetIcon(Sprite icon, bool owned)
    {
        if (iconImage == null)
        {
            return;
        }

        iconImage.sprite = icon;
        iconImage.enabled = icon != null;
        iconImage.preserveAspect = true;
        iconImage.color = owned ? ownedIconColor : unownedIconColor;
    }

    private void HandleClicked()
    {
        clicked?.Invoke();
    }
}
