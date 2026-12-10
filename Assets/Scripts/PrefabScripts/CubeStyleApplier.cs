using UnityEngine;

public class CubeStyleApplier : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int PatternTexId = Shader.PropertyToID("_PatternTex");
    private static readonly int PatternTintId = Shader.PropertyToID("_PatternTint");
    private static readonly int HighlightId = Shader.PropertyToID("_Highlight");

    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private Color[] colours = new Color[5]
    {
        Color.red,
        Color.blue,
        Color.green,
        Color.yellow,
        Color.black
    };
    [SerializeField] private Texture2D[] patterns = new Texture2D[5];
    [SerializeField] private Color lightPatternColour = Color.white;
    [SerializeField] private Color darkPatternColour = new Color(0.1f, 0.1f, 0.1f);

    private MaterialPropertyBlock _block;
    private int _colourIndex;
    private int _patternIndex;
    private bool _isHighlighted;

    private void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponentInChildren<Renderer>();

        _block = new MaterialPropertyBlock();
    }

    public void SetStyle(int colourIndex, int patternIndex)
    {
        if (colours.Length > 0)
            _colourIndex = Mathf.Clamp(colourIndex, 0, colours.Length - 1);

        if (patterns.Length > 0)
            _patternIndex = Mathf.Clamp(patternIndex, 0, patterns.Length - 1);

        Apply();
    }

    public void SetHighlighted(bool highlighted)
    {
        _isHighlighted = highlighted;
        Apply();
    }

    private void Apply()
    {
        if (targetRenderer == null)
            return;

        targetRenderer.GetPropertyBlock(_block);

        Color baseCol = colours.Length > 0 ? colours[_colourIndex] : Color.white;
        _block.SetColor(BaseColorId, baseCol);

        if (patterns.Length > 0 && patterns[_patternIndex] != null)
            _block.SetTexture(PatternTexId, patterns[_patternIndex]);

        // Use a light pattern on dark cubes and a dark pattern on bright cubes
        float brightness = 0.299f * baseCol.r + 0.587f * baseCol.g + 0.114f * baseCol.b;
        Color patternCol = brightness < 0.35f ? lightPatternColour : darkPatternColour;
        _block.SetColor(PatternTintId, patternCol);

        _block.SetFloat(HighlightId, _isHighlighted ? 0.3f : 0f);

        targetRenderer.SetPropertyBlock(_block);
    }
}