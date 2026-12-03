using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class BackgroundSprite : MonoBehaviour
{
    [Header("Scale Settings")]
    [SerializeField] private float maxDistance = 250f;
    [SerializeField] private float scaleMultiplier = 1.5f;
    [SerializeField] private AnimationCurve scaleCurve;

    [Header("Random Sprite")]
    [SerializeField] private Image targetImage;
    [SerializeField] private List<Sprite> possibleSprites = new List<Sprite>();

    private RectTransform rectTransform;
    private Vector3 originalScale;
    private Camera uiCamera;

    private void Start()
    {
        rectTransform = GetComponent<RectTransform>();
        originalScale = rectTransform.localScale;

        Canvas canvas = GetComponentInParent<Canvas>();

        if (canvas.renderMode == RenderMode.ScreenSpaceCamera)
            uiCamera = canvas.worldCamera;

        PickRandomSprite();
    }

    private void PickRandomSprite()
    {
        if (possibleSprites.Count == 0) return;

        // Fall back to the Image on this same object if none was assigned.
        if (targetImage == null)
            targetImage = GetComponent<Image>();

        if (targetImage == null) return;

        targetImage.sprite = possibleSprites[Random.Range(0, possibleSprites.Count)];
    }

    private void Update()
    {
        Vector2 mousePos = Mouse.current.position.ReadValue();

        Vector2 screenPos =
            RectTransformUtility.WorldToScreenPoint(
                uiCamera,
                rectTransform.position);

        float distance = Vector2.Distance(mousePos, screenPos);

        float normalized =
            Mathf.Clamp01(1f - (distance / maxDistance));

        float curveValue = scaleCurve.Evaluate(normalized);

        float scale =
            Mathf.Lerp(scaleMultiplier, 1f, curveValue);

        rectTransform.localScale =
            originalScale * scale;
    }
}