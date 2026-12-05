using LDY.Death;
using LDY.Flow;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using System.Collections;

public class DeathGear_HTY : MonoBehaviour
{
    [SerializeField] private PlayerMatch player = new PlayerMatch();
    [SerializeField] private DeathCause cause = DeathCause.Hazard;

    public LayerMask obstacleLayer;

    private SpriteRenderer spriteRenderer;
    private Light2D[] sceneLights;

    [Header("색상 및 밝기 기준 설정")]
    [SerializeField] private Color _originColor = Color.white;

    [Tooltip("이 수치보다 큰 Inner Radius를 가진 조명(스킬 빛 등)만 함정을 지울 수 있습니다.")]
    [SerializeField] private float _minSafeInnerRadius = 1.0f;

    [Tooltip("스킬 빛이 닿았을 때 함정이 사라지는 밝기 기준 (0.5 ~ 0.8 추천)")]
    [SerializeField] private float _safeBrightnessThreshold = 0.6f;

    private float _currentBrightness = 0f;
    private bool _notDeath = false; // true면 안전(안 보임), false면 위험(보임 & 사망)

    private void Reset() => GetComponent<Collider2D>().isTrigger = true;

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryKillPlayer(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryKillPlayer(other);
    }

    private void TryKillPlayer(Collider2D other)
    {
        if (!_notDeath && player.Matches(other))
        {
            PlayerKill.Request(other, cause);
        }
    }

    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        sceneLights = FindObjectsByType<Light2D>(FindObjectsSortMode.None);

        StartCoroutine(Col());
    }

    private IEnumerator Col()
    {
        while (gameObject.activeSelf)
        {
            UpdateVisibilityAndDanger();
            yield return null;
        }
    }

    private void UpdateVisibilityAndDanger()
    {
        float strongLightTotal = 0f;

        foreach (Light2D light in sceneLights)
        {
            if (!light.enabled) continue;

            // 핵심: 작은 빛(Inner Radius <= 1.0)은 무시하여 함정이 절대 사라지지 않게 함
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
        _notDeath = _currentBrightness > _safeBrightnessThreshold;

        Color targetColor = _originColor;
        targetColor.a = _notDeath ? 0f : 1f;
        spriteRenderer.color = targetColor;
    }
}
