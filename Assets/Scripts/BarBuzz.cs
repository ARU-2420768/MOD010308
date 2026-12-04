using UnityEngine;

public class BarBuzz : MonoBehaviour
{

    [Header("Buzz Information")]
    [SerializeField] private float pulseSpeed = 14f;
    [SerializeField] private float scalePulseAmount = 0.08f;
    [SerializeField] private float flickerAmount = 0.15f;


    private Renderer barRenderer;
    private MaterialPropertyBlock materialPropertyBlock;
    private Vector3 baseScale;
    private Color baseColour;
    private float phaseOffset;
    private static readonly int BaseColourID = Shader.PropertyToID("_BaseColour");

    private void Awake()
    {
        barRenderer = GetComponent<Renderer>();
        materialPropertyBlock = new MaterialPropertyBlock();
        baseScale = transform.localScale;
        phaseOffset = Random.Range(0f, Mathf.PI * 2f);

        if(barRenderer.sharedMaterial != null && barRenderer.sharedMaterial.HasProperty(BaseColourID))
        {
            baseColour = barRenderer.sharedMaterial.GetColor(BaseColourID);
        }
    }

    private void Update()
    {
        if (barRenderer == null || materialPropertyBlock == null)
            return;

        float wave = Mathf.Sin(Time.time * pulseSpeed + phaseOffset);
        float microJitter = (Mathf.PerlinNoise(Time.time * 28f, phaseOffset) - 0.5f) * 2f;
        float combined = (wave * 0.7f) + (microJitter * 0.3f);

        // Pulse X and Z thickness while keeping Y height steady
        float radiusFactor = 1f + combined * scalePulseAmount;
        transform.localScale = new Vector3(
            baseScale.x * radiusFactor,
            baseScale.y,
            baseScale.z * radiusFactor
        );

        // Modulate alpha/brightness slightly for an electrical hum
        if (baseColour != default)
        {
            barRenderer.GetPropertyBlock(materialPropertyBlock);
            Color c = baseColour;
            float factor = Mathf.Clamp01(1f + combined * flickerAmount);
            c.a = Mathf.Clamp01(baseColour.a * factor);
            materialPropertyBlock.SetColor(BaseColourID, c);
            barRenderer.SetPropertyBlock(materialPropertyBlock);
        }
    }


    

}
