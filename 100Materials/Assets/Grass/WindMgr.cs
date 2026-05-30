using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WindMgr : MonoBehaviour
{
    [SerializeField] private List<MeshRenderer> grasses = new List<MeshRenderer>();
    [SerializeField] private float spatialFrequency = 0.35f;
    [SerializeField] private float windSpeed = 1.5f;
    [SerializeField] private float maxWindStrength = 0.5f;

    private static readonly int WindPropertyId = Shader.PropertyToID("_Wind");

    private MaterialPropertyBlock propertyBlock;

    private void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();
    }

    private void LateUpdate()
    {
        if (grasses == null || grasses.Count == 0)
        {
            return;
        }

        float timePhase = Time.time * windSpeed;
        float clampedMaxStrength = Mathf.Clamp(maxWindStrength, 0f, 0.5f);

        for (int index = 0; index < grasses.Count; index++)
        {
            MeshRenderer grass = grasses[index];
            if (grass == null)
            {
                continue;
            }

            Vector3 worldPosition = grass.transform.position;
            float windX = SampleWind(worldPosition.x, timePhase, clampedMaxStrength);
            float windY = SampleWind(worldPosition.z, timePhase, clampedMaxStrength);

            grass.GetPropertyBlock(propertyBlock);
            propertyBlock.SetVector(WindPropertyId, new Vector4(windX, windY, 0f, 0f));
            grass.SetPropertyBlock(propertyBlock);
        }
    }

    private float SampleWind(float axisPosition, float timePhase, float strength)
    {
        float wave = Mathf.Sin(axisPosition * spatialFrequency + timePhase);
        return (wave * 0.5f + 0.5f) * strength;
    }
}
