using Godot;
using MedievalCardGame.Application;

namespace MedievalCardGame.UI;

public enum DeckPreviewState
{
    Default,
    Added,
    Removed,
    Unfocused,
}

public partial class DeckIconBadge : Control
{
    public const float BadgeWidth = 54.0f;
    public const float BadgeHeight = 54.0f;
    private const float TransitionDuration = 0.16f;

    private DeckPreviewState _previewState;
    private bool _freeAtTransitionEnd;
    private Label _previewMarker = null!;
    private PanelContainer _visual = null!;
    private Tween? _transition;

    public static DeckIconBadge Create(Texture2D? texture, string tooltip)
    {
        DeckIconBadge badge = new()
        {
            CustomMinimumSize = new Vector2(BadgeWidth, BadgeHeight),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Stop,
            TooltipText = tooltip,
        };
        badge._visual = new PanelContainer
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        badge._visual.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        badge._visual.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.11f, 0.085f, 0.065f, 1.0f),
            BorderColor = new Color("80633d"),
            BorderWidthLeft = 1,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = 16,
            CornerRadiusTopRight = 16,
            CornerRadiusBottomRight = 16,
            CornerRadiusBottomLeft = 16,
            ContentMarginLeft = 9.0f,
            ContentMarginTop = 9.0f,
            ContentMarginRight = 9.0f,
            ContentMarginBottom = 9.0f,
        });
        badge.AddChild(badge._visual);

        badge._visual.AddChild(new TextureRect
        {
            Texture = texture,
            CustomMinimumSize = new Vector2(36.0f, 36.0f),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        badge._previewMarker = new Label
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
        };
        badge._previewMarker.AddThemeFontSizeOverride("font_size", 24);
        badge._previewMarker.AddThemeConstantOverride("outline_size", 4);
        badge._previewMarker.AddThemeColorOverride("font_outline_color", new Color("1d1713"));
        badge._visual.AddChild(badge._previewMarker);
        return badge;
    }

    public override void _EnterTree()
    {
        _visual.Resized += UpdatePivot;
        UpdatePivot();
    }

    public override void _ExitTree()
    {
        _visual.Resized -= UpdatePivot;
        _transition?.Kill();
    }

    public void SetPreviewState(DeckPreviewState state)
    {
        _freeAtTransitionEnd = false;
        _previewState = state;
        _previewMarker.Text = state switch
        {
            DeckPreviewState.Added => "+",
            DeckPreviewState.Removed => "-",
            _ => string.Empty,
        };
        _previewMarker.AddThemeColorOverride(
            "font_color",
            state == DeckPreviewState.Removed ? new Color("d06a4f") : new Color("68ad78"));
        AnimateToTarget();
    }

    public void ShowAsAddedPreview()
    {
        _visual.Scale = Vector2.One * 0.8f;
        _visual.Modulate = new Color(1.0f, 1.0f, 1.0f, 0.0f);
        SetPreviewState(DeckPreviewState.Added);
    }

    public void FadeOutAndQueueFree()
    {
        _freeAtTransitionEnd = true;
        _previewState = DeckPreviewState.Unfocused;
        AnimateToTarget();
    }

    private void UpdatePivot()
    {
        _visual.PivotOffset = _visual.Size / 2.0f;
    }

    private float GetTargetScale()
    {
        return _previewState switch
        {
            DeckPreviewState.Added => 1.2f,
            DeckPreviewState.Removed => 1.2f,
            DeckPreviewState.Unfocused => 0.8f,
            _ => 1.0f,
        };
    }

    private float GetTargetOpacity()
    {
        if (_freeAtTransitionEnd)
        {
            return 0.0f;
        }

        return _previewState switch
        {
            DeckPreviewState.Added => 0.62f,
            DeckPreviewState.Removed => 1.0f,
            DeckPreviewState.Unfocused => 0.62f,
            _ => 1.0f,
        };
    }

    private void AnimateToTarget()
    {
        _transition?.Kill();
        float targetScale = GetTargetScale();
        Color targetModulate = new(1.0f, 1.0f, 1.0f, GetTargetOpacity());
        if (GameSettings.ReduceMotion)
        {
            _visual.Scale = Vector2.One * targetScale;
            _visual.Modulate = targetModulate;
            if (_freeAtTransitionEnd)
            {
                QueueFree();
            }

            return;
        }

        _transition = CreateTween().SetParallel().SetEase(Tween.EaseType.Out);
        _transition.TweenProperty(_visual, "scale", Vector2.One * targetScale, TransitionDuration);
        _transition.TweenProperty(_visual, "modulate", targetModulate, TransitionDuration);
        if (_freeAtTransitionEnd)
        {
            _transition.Chain().TweenCallback(Callable.From(QueueFree));
        }
    }
}
