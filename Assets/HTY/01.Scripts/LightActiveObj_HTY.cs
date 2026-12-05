using UnityEngine;
using UnityEngine.Rendering.Universal;
using System.Collections;

public class LightActiveObj_HTY : MonoBehaviour
{
    public LayerMask obstacleLayer;

    private SpriteRenderer spriteRenderer;
    private Collider2D blockCollider;
    private Light2D[] sceneLights;

    [Header("Color & Brightness Settings")]
    [SerializeField] private Color _originColor = Color.white;

    [Tooltip("Only lights with an Inner Radius greater than this value can hide the block.")]
    [SerializeField] private float _minSafeInnerRadius = 1.0f;

    [Tooltip("Brightness threshold at which the block disappears (0.5 ~ 0.8 recommended).")]
    [SerializeField] private float _safeBrightnessThreshold = 0.6f;

    private float _currentBrightness = 0f;
    private bool _isHidden = false;

    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        blockCollider = GetComponent<Collider2D>();
        sceneLights = FindObjectsByType<Light2D>(FindObjectsSortMode.None);

        StartCoroutine(CheckLightRoutine());
    }

    private IEnumerator CheckLightRoutine()
    {
        while (gameObject.activeSelf)
        {
            UpdateVisibilityAndCollision();
            yield return null;
        }
    }

    private void UpdateVisibilityAndCollision()
    {
        float strongLightTotal = 0f;

        foreach (Light2D light in sceneLights)
        {
            if (light == null || !light.enabled) continue;

            if (light.lightType == Light2D.LightType.Point && light.pointLightInnerRadius > _minSafeInnerRadius)
            {
                Vector2 blockPos = transform.position;
                Vector2 lightPos = light.transform.position;
                float distance = Vector2.Distance(blockPos, lightPos);

                if (distance <= light.pointLightOuterRadius)
                {
                    Vector2 dirToLight = (lightPos - blockPos).normalized;
                    Vector2 startPos = blockPos + dirToLight * 0.55f;

                    RaycastHit2D hit = Physics2D.Linecast(startPos, lightPos, obstacleLayer);

                    if (hit.collider == null)
                    {
                        float finallyLight = 1f;
                        if (distance > light.pointLightInnerRadius)
                        {
                            float objLightRange = light.pointLightOuterRadius - light.pointLightInnerRadius;
                            if (objLightRange > 0)
                            {
                                finallyLight = 1f - ((distance - light.pointLightInnerRadius) / objLightRange);
                            }
                        }

                        strongLightTotal += finallyLight * light.intensity;
                    }
                }
            }
        }

        _currentBrightness = strongLightTotal;
        _isHidden = _currentBrightness > _safeBrightnessThreshold;

        if (spriteRenderer != null)
        {
            Color targetColor = _originColor;
            targetColor.a = _isHidden ? 0f : 1f;
            spriteRenderer.color = targetColor;
        }

        if (blockCollider != null)
        {
            blockCollider.enabled = !_isHidden;
        }
    }
}
