using System.Collections;
using UnityEngine;

public class PuzzleCube : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int PatternTexId = Shader.PropertyToID("_PatternTex");
    private static readonly int PatternTintId = Shader.PropertyToID("_PatternTint");
    private static readonly int HighlightId = Shader.PropertyToID("_Highlight");

    [SerializeField] private float highlightScaleMultiplier = 1.35f;
    [SerializeField] private Color highlightTintOverlay = new Color(0.45f, 0.45f, 0.45f, 1f);

    private Vector3 baseScale;
    private bool hasBaseScale;

    public CubeData Data;
    public CubeMaterialData MaterialData { get; private set; }

    public int CubeIndex;

    [Header("Colour & Pattern Visuals")]
    [SerializeField]
    private Color[] fiveColours = new Color[5]
    {
        Color.red,
        Color.green,
        Color.blue,
        Color.yellow,
        Color.black
    };
    [SerializeField] private Texture2D[] fivePatterns = new Texture2D[5];
    [SerializeField] private Color lightPatternTint = Color.white;
    [SerializeField] private Color darkPatternTint = new Color(0.12f, 0.12f, 0.12f, 1f);
    [SerializeField] private float highlightBoostAmount = 0.6f;

    [Header("Audio")]
    [SerializeField] private AudioClip beepClip;

    private Renderer cubeRenderer;
    private AudioSource audioSource;
    private MaterialPropertyBlock propBlock;
    private bool hasCustomStyle;
    private bool isHighlighted;

    private void Awake()
    {
        EnsureComponents();
    }

    private void EnsureComponents()
    {
        if (!hasBaseScale)
        {
            baseScale = transform.localScale;
            hasBaseScale = true;
        }
        if (cubeRenderer == null)
            cubeRenderer = GetComponent<Renderer>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (propBlock == null)
            propBlock = new MaterialPropertyBlock();
    }

    public void Normal()
    {
        isHighlighted = false;
        ShowColour();
    }

    public void Highlight()
    {
        isHighlighted = true;
        ApplyVisualBlock();
        PlaySound();
    }

    public void Initialise(CubeData data)
    {
        EnsureComponents();
        Data = data;
        isHighlighted = false;
        hasCustomStyle = false;

        int fallbackIndex = StateToIndex(data.state);
        MaterialData = new CubeMaterialData
        {
            state = data.state,
            style = new CubeStyleData(fallbackIndex, 0)
        };

        ShowColour();
    }

    public void ApplyMaterialData(CubeMaterialData materialData)
    {
        EnsureComponents();
        MaterialData = materialData;
        if (materialData != null)
        {
            Data.state = materialData.state;
            hasCustomStyle = true;
        }
        ApplyVisualBlock();
    }

    public void CycleColour()
    {
        int stateCount = System.Enum.GetValues(typeof(CubeState)).Length;
        Data.state = (CubeState)(((int)Data.state + 1) % stateCount);
        hasCustomStyle = false;
        ShowColour();
    }

    public void ShowColour()
    {
        EnsureComponents();

        int pattern = MaterialData != null ? MaterialData.style.patternIndex : 0;
        MaterialData = new CubeMaterialData
        {
            state = Data.state,
            style = new CubeStyleData(StateToIndex(Data.state), pattern)
        };
        hasCustomStyle = true;

        ApplyVisualBlock();
    }

    private void ApplyVisualBlock()
    {
        EnsureComponents();
        if (cubeRenderer == null || propBlock == null)
            return;

        Color baseCol = GetResolvedBaseColour();
        Color displayCol = isHighlighted
            ? Color.Lerp(baseCol, Color.white, 0.35f) + highlightTintOverlay * 0.35f
            : baseCol;
        displayCol.a = baseCol.a;

        Texture2D patTex = GetResolvedPatternTexture();

        cubeRenderer.GetPropertyBlock(propBlock);
        propBlock.SetColor(BaseColorId, displayCol);
        propBlock.SetColor(ColorId, displayCol);

        if (patTex != null)
            propBlock.SetTexture(PatternTexId, patTex);

        float luminance = 0.2126f * displayCol.r + 0.7152f * displayCol.g + 0.0722f * displayCol.b;
        Color tint = luminance < 0.35f ? lightPatternTint : darkPatternTint;
        propBlock.SetColor(PatternTintId, tint);
        propBlock.SetFloat(HighlightId, isHighlighted ? highlightBoostAmount : 0f);

        transform.localScale = isHighlighted
            ? baseScale * highlightScaleMultiplier
            : baseScale;

        cubeRenderer.SetPropertyBlock(propBlock);
    }

    private Color GetResolvedBaseColour()
    {
        if (hasCustomStyle && MaterialData != null && fiveColours != null && fiveColours.Length > 0)
        {
            int cIdx = Mathf.Clamp(MaterialData.style.colourIndex, 0, fiveColours.Length - 1);
            return fiveColours[cIdx];
        }

        switch (Data.state)
        {
            case CubeState.Red:
                return fiveColours != null && fiveColours.Length > 0 ? fiveColours[0] : Color.red;
            case CubeState.Green:
                return fiveColours != null && fiveColours.Length > 1 ? fiveColours[1] : Color.green;
            case CubeState.Blue:
                return fiveColours != null && fiveColours.Length > 2 ? fiveColours[2] : Color.blue;
            case CubeState.Yellow:
                return fiveColours != null && fiveColours.Length > 3 ? fiveColours[3] : Color.yellow;
            case CubeState.Black:
                return fiveColours != null && fiveColours.Length > 4 ? fiveColours[4] : Color.black;
            default:
                return Color.white;
        }
    }

    private Texture2D GetResolvedPatternTexture()
    {
        if (MaterialData == null || fivePatterns == null || fivePatterns.Length == 0)
            return null;

        int pIdx = Mathf.Clamp(MaterialData.style.patternIndex, 0, fivePatterns.Length - 1);
        return fivePatterns[pIdx];
    }

    private int StateToIndex(CubeState state)
    {
        switch (state)
        {
            case CubeState.Red: return 0;
            case CubeState.Green: return 1;
            case CubeState.Blue: return 2;
            case CubeState.Yellow: return 3;
            case CubeState.Black: return 4;
            default: return 0;
        }
    }

    public void PlaySound()
    {
        if (audioSource == null || beepClip == null)
            return;

        switch (Data.state)
        {
            case CubeState.Red:
                StartCoroutine(PlayPattern(1));
                break;

            case CubeState.Green:
                StartCoroutine(PlayPattern(2));
                break;

            case CubeState.Blue:
                StartCoroutine(PlayPattern(3));
                break;

            case CubeState.Yellow:
                StartCoroutine(PlayPattern(4));
                break;

            case CubeState.Black:
                StartCoroutine(PlayPattern(5));
                break;
        }
    }

    private IEnumerator PlayPattern(int count)
    {
        for (int i = 0; i < count; i++)
        {
            audioSource.PlayOneShot(beepClip);

            yield return new WaitForSeconds(0.3f);
        }
    }

    public void PlayHaptic()
    {
        switch (Data.state)
        {
            case CubeState.Red:
                StartCoroutine(HapticPulse(1));
                break;

            case CubeState.Green:
                StartCoroutine(HapticPulse(2));
                break;

            case CubeState.Blue:
                StartCoroutine(HapticPulse(3));
                break;

            case CubeState.Yellow:
                StartCoroutine(HapticPulse(4));
                break;

            case CubeState.Black:
                StartCoroutine(HapticPulse(5));
                break;
        }
    }

    private IEnumerator HapticPulse(int count)
    {
        for (int i = 0; i < count; i++)
        {
            Handheld.Vibrate();

            yield return new WaitForSeconds(0.2f);
        }
    }

    public void Reveal(PuzzleType puzzleType)
    {
        switch (puzzleType)
        {
            case PuzzleType.ColourMatch:
                ShowColour();
                break;

            case PuzzleType.SoundMatch:
                PlaySound();
                break;

            case PuzzleType.HapticMatch:
                PlayHaptic();
                break;

            case PuzzleType.Mixed:
                ShowColour();
                PlaySound();
                PlayHaptic();
                break;
        }
    }
}