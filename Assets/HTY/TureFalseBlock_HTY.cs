using HES.Script.Object;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class TureFalseBlock_HTY : MonoBehaviour
{
    public LayerMask obstacleLayer;

    private SpriteRenderer spriteRenderer;
    private Light2D[] sceneLights;

    [Header("색상 설정")]
    [SerializeField] private Color _darkColor = Color.black;
    [SerializeField] private Color _shadowColor = Color.gray;
    [SerializeField] private Color _originColor = Color.white;

    [SerializeField] private float _innerlimit = 1.0f;

    private void Start()
    {
        StartCoroutine(Init());
    }

    private IEnumerator Init()
    {
        yield return new WaitForSeconds(0.1f);
        spriteRenderer = GetComponent<SpriteRenderer>();
        sceneLights = FindObjectsByType<Light2D>(FindObjectsSortMode.None);
        StartCoroutine(Col());

        _originColor = GetComponent<Block>().GetIsReal() ? Color.blue : Color.softRed;
    }

    private IEnumerator Col()
    {
        while (gameObject.activeSelf)
        {
            spriteRenderer.color = RetrueColor();
            yield return null;
        }
    }

    private Color RetrueColor()
    {
        float lowLightTotal = 0f;
        float strongLightTotal = 0f;

        foreach (Light2D light in sceneLights)
        {
            if (!light.enabled) continue;

            if (light.lightType == Light2D.LightType.Point)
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

                        float lightPower = finallyLight * light.intensity;

                        if (light.pointLightInnerRadius <= _innerlimit)
                        {
                            lowLightTotal += lightPower;
                        }
                        else
                        {
                            strongLightTotal += lightPower;
                        }
                    }
                }
            }
        }

        Color currentColor = Color.Lerp(_darkColor, _shadowColor, Mathf.Clamp01(lowLightTotal));

        if (strongLightTotal > 0f)//만약 강한 빛이라면 리미트 해제된 색까지
        {
            currentColor = Color.Lerp(currentColor, _originColor, Mathf.Clamp01(strongLightTotal));
        }

        return currentColor;
    }
}
