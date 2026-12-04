using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(SpriteRenderer))]
public class RangeLighttingSkill_HTY : MonoBehaviour
{
    public LayerMask obstacleLayer;

    private SpriteRenderer spriteRenderer;
    private Light2D[] sceneLights;
    [SerializeField] private Color _shadowColor = Color.darkGray;
    [SerializeField] private Color _originColor = Color.white;
    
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
            yield return null;
            float brightness = LightingFloat();
            spriteRenderer.color = Color.Lerp(_shadowColor, _originColor, brightness);
            yield return null;
        }
    }


    private float LightingFloat()
    {
        float totalLight = 0;

        foreach (Light2D light in sceneLights)
        {
            if (!light.enabled) continue;//꺼져있으면 실행 ㄴㄴ

            /*if (light.lightType == Light2D.LightType.Global)
                totalLight += light.intensity;*/
            else if (light.lightType == Light2D.LightType.Point)
            {
                Vector2 blockPos = transform.position;
                Vector2 lightPos = light.transform.position;
                float distance = Vector2.Distance(blockPos, lightPos);
                if (distance <= light.pointLightOuterRadius)//조명의 효력 안에 있다면
                {
                    #region 거리사이 벽
                    Vector2 dirToLight = (lightPos - blockPos).normalized;
                    Vector2 startPos = blockPos + dirToLight * 0.55f;

                    RaycastHit2D hit = Physics2D.Linecast(startPos, lightPos, obstacleLayer);
                    #endregion
                    if (hit.collider == null)
                    {
                        float finallyLight = 1f;
                        if (distance > light.pointLightInnerRadius)//빛 안이지만 약한 빛일때(엄청 가깝지 않을떄)
                        {
                            float objLightRange = light.pointLightOuterRadius - light.pointLightInnerRadius;//이사이의 거리 계산
                            finallyLight = 1f - ((distance - light.pointLightInnerRadius) / objLightRange);//최종%계산
                        }

                        totalLight += finallyLight * light.intensity;//진짜 최종 빛거리와 빛의 세기까지 고려한 계산
                    }
                }
            }
        }
        return Mathf.Clamp01(totalLight);
    }
}
