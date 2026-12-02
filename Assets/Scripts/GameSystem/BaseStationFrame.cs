using UnityEngine;
using UnityEngine.UI;

// The portrait, engraved rim and two fluid reservoirs share one surface and one draw.
public sealed class BaseStationFrame : MaskableGraphic
{
    [UnityEngine.Serialization.FormerlySerializedAs("rightSide")]
    [SerializeField] private bool garnetSetting;
    [SerializeField] private string playerId = "P1";
    [SerializeField] private Sprite portrait;
    [SerializeField] private RectTransform face, heroName, identity, deck, healthValue, healthLabel, manaValue, manaLabel;

    private static readonly int ResourcesId = Shader.PropertyToID("_Reservoirs");
    private static readonly int ReactionId = Shader.PropertyToID("_Reaction");
    private static readonly int ReadoutsId = Shader.PropertyToID("_Readouts");
    private static readonly int PortraitRectId = Shader.PropertyToID("_PortraitRect");
    private static readonly int CaptionScaleId = Shader.PropertyToID("_CaptionScale");
    private BaseDomeGauge healthGauge, manaGauge;
    private Material original, instance, rendered;
    private Vector2 previous, shown;
    private Vector4 reservoirs = new Vector4(1, 1, 1, 0);
    private Vector4 reaction;
    private bool initialized;
    private float captionScale = 1f;

    public override Texture mainTexture => portrait ? portrait.texture : Texture2D.whiteTexture;
    public bool RightSide => Top;
    public bool Top { get; private set; }

    protected override void OnEnable()
    {
        base.OnEnable();
        var dock = GetComponentInParent<BasePlateLayout>();
        Top = dock ? ((RectTransform)dock.transform).anchorMin.y > .5f : garnetSetting;
        Place(face, .205f, .51f);
        float plaqueCenter = garnetSetting ? .298f : .252f;
        Place(heroName, plaqueCenter, Top ? .083f : .142f);
        Place(identity, plaqueCenter, Top ? .177f : .049f, -10f);
        Place(deck, plaqueCenter, Top ? .177f : .049f, 25f);
        var readouts = material.GetVector(ReadoutsId);
        Place(healthValue, readouts.x, readouts.y, 0, -4f);
        Place(healthLabel, readouts.x, readouts.y, 0, 13f);
        Place(manaValue, readouts.z, readouts.w, 0, -4f);
        Place(manaLabel, readouts.z, readouts.w, 0, 13f);

        if (!Application.isPlaying) return;
        foreach (var gauge in GetComponentsInChildren<BaseDomeGauge>(true))
        {
            if (gauge.IsMana) manaGauge = gauge;
            else healthGauge = gauge;
        }
        original = material;
        instance = new Material(original) { hideFlags = HideFlags.HideAndDontSave };
        instance.SetFloat("_Garnet", garnetSetting ? 1 : 0);
        if (portrait)
            instance.SetVector(PortraitRectId, UnityEngine.Sprites.DataUtility.GetOuterUV(portrait));
        material = instance;
        initialized = false;
        reaction = Vector4.zero;
    }

    public void FitCaptions(float screenWidth)
    {
        captionScale = Mathf.Clamp(294f / Mathf.Max(1f, screenWidth), 1f, 1.30f);
        var scale = new Vector3(captionScale, captionScale, 1);
        healthLabel.localScale = manaLabel.localScale = identity.localScale = deck.localScale = scale;
        float lift = Top ? 0 : 2f + 4f * (captionScale - 1);
        identity.anchoredPosition = new Vector2(-10f * captionScale, lift);
        deck.anchoredPosition = new Vector2(25f * captionScale, lift);
        if (rendered) rendered.SetFloat(CaptionScaleId, captionScale);
    }

    protected override void OnDisable()
    {
        rendered = null;
        if (instance)
        {
            material = original;
            Destroy(instance);
            instance = null;
        }
        base.OnDisable();
    }

    private void LateUpdate()
    {
        if (!instance || !healthGauge || !manaGauge) return;
        Vector2 target = new Vector2(healthGauge.fillAmount, manaGauge.fillAmount);
        float dt = Time.unscaledDeltaTime;
        // Only the glass eases. The Images and numeric readouts keep the actual values.
        if (!initialized)
        {
            shown = previous = target;
            initialized = true;
        }
        shown = Vector2.Lerp(shown, target, 1f - Mathf.Exp(-12f * dt));
        if ((shown - target).sqrMagnitude < .000001f) shown = target;

        Vector4 nextReaction = new Vector4(
            target.x < previous.x ? 1f : Mathf.Max(0, reaction.x - dt * 2.8f),
            target.x > previous.x ? 1f : Mathf.Max(0, reaction.y - dt * 2.2f),
            target.y > previous.y ? 1f : Mathf.Max(0, reaction.z - dt * 2.4f), 0);
        previous = target;
        bool active = TurnManager.current && TurnManager.current.activePlayer == playerId;
        var next = new Vector4(shown.x, shown.y, healthGauge.color.a,
            Mathf.MoveTowards(reservoirs.w, active ? 1 : 0, dt * 3f));
        if (next == reservoirs && nextReaction == reaction) return;
        reservoirs = next;
        reaction = nextReaction;
        ApplyState();
    }

    protected override void UpdateMaterial()
    {
        base.UpdateMaterial();
        // UGUI may provide a stencil variant of our instance under a Mask.
        rendered = instance ? canvasRenderer.GetMaterial() : null;
        if (rendered) rendered.SetFloat(CaptionScaleId, captionScale);
        ApplyState();
    }

    private void ApplyState()
    {
        if (!rendered) return;
        rendered.SetVector(ResourcesId, reservoirs);
        rendered.SetVector(ReactionId, reaction);
    }

    private void Place(RectTransform item, float x, float y, float dx = 0, float dy = 0)
    {
        if (!item) return;
        item.anchorMin = item.anchorMax = Top ? new Vector2(1-x, 1-y) : new Vector2(x,y);
        item.anchoredPosition = new Vector2(dx, dy);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        // Preserve orientation on canvases that only send UV0.
        void Vertex(float x, float y)
        {
            var point = new Vector2(rect.xMin + x * rect.width, rect.yMin + y * rect.height);
            var uv = Top ? new Vector2(3f-x, 3f-y) : new Vector2(x,y);
            mesh.AddVert(point, color, uv);
        }
        Vertex(0, 0); Vertex(0, 1); Vertex(1, 1); Vertex(1, 0);
        mesh.AddTriangle(0, 1, 2);
        mesh.AddTriangle(0, 2, 3);
    }
}
