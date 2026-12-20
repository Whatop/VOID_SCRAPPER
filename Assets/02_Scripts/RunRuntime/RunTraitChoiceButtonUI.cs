using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class RunTraitChoiceButtonUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Button button;
    [SerializeField] private GameObject rootObject;
    [SerializeField] private Image iconImage;
    [SerializeField] private Image rarityFrameImage;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI categoryText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private TextMeshProUGUI effectText;
    [SerializeField] private ScrollRect detailScrollRect;

    private TraitDefinition trait;
    private RunRewardOption rewardOption;
    private Action<TraitDefinition> selectedCallback;
    private Action<RunRewardOption> rewardSelectedCallback;
    private int lastHandledClickFrame = -1;

    private void Reset()
    {
        button = GetComponent<Button>();
        rootObject = gameObject;
    }

    private void Awake()
    {
        CacheReferences();
        ConfigureTypography();
    }

    public void Setup(
        TraitDefinition targetTrait,
        int currentLevel,
        int nextLevel,
        string nextEffectText,
        Action<TraitDefinition> onSelected)
    {
        CacheReferences();

        trait = targetTrait;
        rewardOption = targetTrait != null ? RunRewardOption.FromTrait(targetTrait) : null;
        selectedCallback = onSelected;
        rewardSelectedCallback = null;

        if (targetTrait == null)
        {
            Clear();
            return;
        }

        SetVisible(true);
        ApplyCommonVisual(
            targetTrait.Icon,
            targetTrait.DisplayName,
            $"{targetTrait.GetRarityText()} · {targetTrait.GetCategoryText()}",
            targetTrait.Description,
            targetTrait.GetRarityColor()
        );

        if (levelText != null)
        {
            levelText.text = $"Lv {currentLevel} → {nextLevel}";
        }

        if (effectText != null)
        {
            effectText.richText = true;
            string richEffects = TraitEffectTextUtility.BuildRichEffectText(targetTrait, nextLevel);
            effectText.text = string.IsNullOrWhiteSpace(richEffects) ? nextEffectText : richEffects;
        }

        if (button != null)
        {
            button.interactable = true;
        }
        ResetDetailScroll();
    }

    public void SetupReward(
        RunRewardOption option,
        Action<RunRewardOption> onSelected)
    {
        CacheReferences();

        trait = null;
        selectedCallback = null;
        if (effectText != null) effectText.richText = true;
        rewardOption = option;
        rewardSelectedCallback = onSelected;

        if (option == null)
        {
            Clear();
            return;
        }

        SetVisible(true);
        ApplyCommonVisual(
            option.Icon,
            option.DisplayName,
            $"{option.RarityText} · {option.CategoryText}",
            option.Description,
            option.RarityColor
        );

        if (option.OptionType == RunRewardOptionType.Trait && option.Trait != null)
        {
            int currentLevel = RunRuntimeTraitStore.Instance.GetLevel(option.Trait.TraitId);
            int nextLevel = Mathf.Clamp(currentLevel + 1, 1, option.Trait.MaxLevel);

            if (levelText != null)
            {
                levelText.text = currentLevel > 0
                    ? $"Lv {currentLevel} → {nextLevel}"
                    : $"신규 · Lv {nextLevel}";
            }

            if (effectText != null)
            {
                string text = TraitEffectTextUtility.BuildRichEffectText(option.Trait, nextLevel);
                effectText.text = string.IsNullOrWhiteSpace(text) ? "효과 정보 없음" : text;
            }
        }
        else if (option.OptionType == RunRewardOptionType.Reinforcement && option.Reinforcement != null)
        {
            if (levelText != null)
            {
                levelText.text = $"{option.Reinforcement.GetAvailabilityText()}";
            }

            if (effectText != null)
            {
                effectText.text = option.Reinforcement.BuildRichEffectSummary();
            }
        }

        if (button != null)
        {
            button.interactable = true;
        }
        ResetDetailScroll();
    }

    public void Clear()
    {
        trait = null;
        rewardOption = null;
        selectedCallback = null;
        rewardSelectedCallback = null;
        SetVisible(false);
    }

    public void SetInteractable(bool interactable)
    {
        if (button != null)
        {
            button.interactable = interactable && rewardOption != null;
        }
    }

    public void HandleButtonClicked()
    {
        // InputSystemUIInputModule can send a nested scrollbar's click to its
        // ancestor Button even after dragging. Scrolling is never a selection.
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (detailScrollRect != null && selected != null && selected.transform.IsChildOf(detailScrollRect.transform)) return;
        if (lastHandledClickFrame == Time.frameCount)
        {
            return;
        }

        lastHandledClickFrame = Time.frameCount;
        InvokeSelection();
    }

    private void InvokeSelection()
    {
        if (rewardOption != null && rewardSelectedCallback != null)
        {
            rewardSelectedCallback.Invoke(rewardOption);
            return;
        }

        if (trait != null)
        {
            selectedCallback?.Invoke(trait);
        }
    }

    private void ApplyCommonVisual(
        Sprite icon,
        string title,
        string category,
        string description,
        Color rarityColor)
    {
        if (iconImage != null)
        {
            iconImage.sprite = icon;
            iconImage.enabled = icon != null;
        }

        if (rarityFrameImage != null)
        {
            rarityFrameImage.color = rarityColor;
        }

        if (titleText != null)
        {
            titleText.text = title;
            titleText.color = rarityColor;
        }

        if (categoryText != null)
        {
            categoryText.text = category;
        }

        if (descriptionText != null)
        {
            descriptionText.text = description;
        }
    }

    private void SetVisible(bool visible)
    {
        if (rootObject != null)
        {
            rootObject.SetActive(visible);
        }
        else
        {
            gameObject.SetActive(visible);
        }
    }

    private void CacheReferences()
    {
        if (rootObject == null)
        {
            rootObject = gameObject;
        }

        if (button == null)
        {
            button = GetComponent<Button>();
        }
    }

    private void ConfigureTypography()
    {
        ConfigureText(titleText, 9f, 9f, false, TextOverflowModes.Overflow);
        ConfigureText(categoryText, 8f, 8f, false, TextOverflowModes.Overflow);
        ConfigureText(descriptionText, 8f, 8f, true, TextOverflowModes.Overflow);
        ConfigureText(levelText, 8f, 8f, false, TextOverflowModes.Overflow);
        ConfigureText(effectText, 8f, 8f, true, TextOverflowModes.Overflow);
    }

    private void ResetDetailScroll()
    {
        if (detailScrollRect == null) return;
        LayoutRebuilder.ForceRebuildLayoutImmediate(detailScrollRect.content);
        detailScrollRect.StopMovement();
        detailScrollRect.verticalNormalizedPosition = 1f;
    }

    private static void ConfigureText(
        TextMeshProUGUI text,
        float maximumSize,
        float minimumSize,
        bool wrap,
        TextOverflowModes overflow)
    {
        if (text == null)
        {
            return;
        }

        text.fontSize = maximumSize;
        text.enableAutoSizing = false;
        text.fontSizeMin = minimumSize;
        text.fontSizeMax = maximumSize;
        text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        text.overflowMode = overflow;
        text.raycastTarget = false;
    }
}
