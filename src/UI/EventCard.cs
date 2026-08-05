using Godot;
using MedievalCardGame.Application;
using MedievalCardGame.Data;
using MedievalCardGame.Systems;

namespace MedievalCardGame.UI;

public partial class EventCard : PanelContainer
{
    [Export(PropertyHint.Range, "20,300,1")]
    public float CommitDistance { get; set; } = 105.0f;

    [Export(PropertyHint.Range, "20,500,1")]
    public float MaximumDragDistance { get; set; } = 190.0f;

    [Export(PropertyHint.Range, "0,1,0.05")]
    public float MinimumDirectionAlignment { get; set; } = 0.5f;

    public event Action<int>? ChoiceCommitted;
    public event Action<int>? ChoicePreviewChanged;

    private Label _ornamentLabel = null!;
    private Label _titleLabel = null!;
    private RichTextLabel _descriptionLabel = null!;
    private Label _previewLabel = null!;
    private Label _dragHintLabel = null!;
    private IReadOnlyList<EventChoice> _choices = Array.Empty<EventChoice>();
    private IReadOnlyList<Vector2> _directions = Array.Empty<Vector2>();
    private string _eventDescription = string.Empty;
    private Vector2 _pointerStart;
    private Vector2 _restPosition;
    private Vector2 _restOffsets;
    private bool _dragging;
    private bool _interactionEnabled;
    private int _previewIndex = -1;
    private Tween? _returnTween;

    public override void _Ready()
    {
        _ornamentLabel = GetNode<Label>("%CardOrnamentLabel");
        _titleLabel = GetNode<Label>("%EventTitleLabel");
        _descriptionLabel = GetNode<RichTextLabel>("%EventDescriptionLabel");
        _previewLabel = GetNode<Label>("%ChoicePreviewLabel");
        _dragHintLabel = GetNode<Label>("%DragHintLabel");
        PivotOffset = Size / 2.0f;
        _restOffsets = new Vector2(OffsetLeft, OffsetTop);
        _restPosition = CalculateRestPosition();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
        {
            PivotOffset = Size / 2.0f;
        }
    }

    public override void _GuiInput(InputEvent inputEvent)
    {
        if (!_interactionEnabled)
        {
            return;
        }

        switch (inputEvent)
        {
            case InputEventMouseButton mouseButton
                when mouseButton.ButtonIndex == MouseButton.Left:
                if (mouseButton.Pressed)
                {
                    BeginDrag(GetViewport().GetMousePosition());
                }
                else
                {
                    FinishDrag();
                }

                AcceptEvent();
                break;

            case InputEventMouseMotion:
                if (_dragging)
                {
                    UpdateDrag(GetViewport().GetMousePosition());
                    AcceptEvent();
                }

                break;

            case InputEventScreenTouch screenTouch:
                if (screenTouch.Pressed)
                {
                    BeginDrag(screenTouch.Position);
                }
                else
                {
                    FinishDrag();
                }

                AcceptEvent();
                break;

            case InputEventScreenDrag screenDrag:
                if (_dragging)
                {
                    UpdateDrag(screenDrag.Position);
                    AcceptEvent();
                }

                break;
        }
    }

    public void PresentEvent(EventAbstract eventResource, IReadOnlyList<EventChoice> choices)
    {
        CancelDrag(immediate: true);
        _choices = choices;
        _directions = ChoiceLayoutResolver.CalculateDirections(choices.Count);
        _eventDescription = eventResource.Description;
        _ornamentLabel.Text = "ROYAL DECREE";
        _titleLabel.Text = eventResource.Title;
        SetDescription(_eventDescription);
        SetNeutralPrompt();
        _interactionEnabled = choices.Count > 0;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        SelfModulate = Colors.White;
    }

    public void ShowResult(string resultText)
    {
        _choices = Array.Empty<EventChoice>();
        _directions = Array.Empty<Vector2>();
        _interactionEnabled = false;
        MouseDefaultCursorShape = CursorShape.Arrow;
        _ornamentLabel.Text = "DECREE SEALED";
        SetPlainDescription(resultText);
        _previewLabel.Text = "THE DECREE IS CARRIED OUT";
        _dragHintLabel.Text = "OUTCOME";
        SelfModulate = new Color(1.05f, 1.0f, 0.86f, 1.0f);
    }

    public void ShowMessage(string title, string description)
    {
        CancelDrag(immediate: true);
        _choices = Array.Empty<EventChoice>();
        _directions = Array.Empty<Vector2>();
        _eventDescription = string.Empty;
        _ornamentLabel.Text = "ROYAL CHRONICLE";
        _titleLabel.Text = title;
        SetPlainDescription(description);
        _previewLabel.Text = string.Empty;
        _dragHintLabel.Text = string.Empty;
        _interactionEnabled = false;
        MouseDefaultCursorShape = CursorShape.Arrow;
        SelfModulate = Colors.White;
    }

    public void SetInteractionEnabled(bool enabled)
    {
        _interactionEnabled = enabled && _choices.Count > 0;
        MouseDefaultCursorShape = _interactionEnabled
            ? CursorShape.PointingHand
            : CursorShape.Arrow;
    }

    private void SetDescription(string bbcode)
    {
        _descriptionLabel.Text = $"[center]{bbcode}[/center]";
    }

    private void SetPlainDescription(string text)
    {
        SetDescription(text.Replace("[", "[lb]", StringComparison.Ordinal));
    }

    private void BeginDrag(Vector2 pointerPosition)
    {
        if (_dragging || _choices.Count == 0)
        {
            return;
        }

        _returnTween?.Kill();
        _returnTween = null;
        _restPosition = CalculateRestPosition();
        _pointerStart = pointerPosition;
        _dragging = true;
        MoveToFront();
    }

    private void UpdateDrag(Vector2 pointerPosition)
    {
        Vector2 offset = (pointerPosition - _pointerStart).LimitLength(MaximumDragDistance);
        Position = _restPosition + offset;
        Rotation = offset.X * 0.0008f;
        float lift = Mathf.Clamp(offset.Length() / MaximumDragDistance, 0.0f, 1.0f);
        Scale = Vector2.One * Mathf.Lerp(1.0f, 1.025f, lift);

        SetPreview(FindArmedChoice(offset));
    }

    private void FinishDrag()
    {
        if (!_dragging)
        {
            return;
        }

        Vector2 offset = Position - _restPosition;
        int selectedIndex = FindArmedChoice(offset);

        _dragging = false;
        SetPreview(-1);
        ReturnToRest();

        if (selectedIndex >= 0)
        {
            _interactionEnabled = false;
            ChoiceCommitted?.Invoke(selectedIndex);
        }
    }

    private void SetPreview(int index)
    {
        if (_previewIndex == index)
        {
            return;
        }

        _previewIndex = index;
        if (index >= 0 && index < _choices.Count)
        {
            SetPlainDescription(_choices[index].PreviewText);
            _previewLabel.Text = "Release to confirm this decree";
            _dragHintLabel.Text = "RETURN TO CENTER TO CANCEL";
        }
        else
        {
            SetDescription(_eventDescription);
            SetNeutralPrompt();
        }

        ChoicePreviewChanged?.Invoke(index);
    }

    private int FindArmedChoice(Vector2 offset)
    {
        if (offset.Length() < CommitDistance)
        {
            return -1;
        }

        int closestIndex = ChoiceLayoutResolver.FindClosestChoice(offset, _directions);
        if (closestIndex < 0
            || offset.Normalized().Dot(_directions[closestIndex]) < MinimumDirectionAlignment)
        {
            return -1;
        }

        return closestIndex;
    }

    private void SetNeutralPrompt()
    {
        bool acknowledgement = _choices.Count == 1;
        _previewLabel.Text = acknowledgement
            ? "Swipe up to acknowledge what happened"
            : "Drag beyond a decree to preview it";
        _dragHintLabel.Text = acknowledgement ? "SWIPE UP" : "DRAG TO CHOOSE";
    }

    private void CancelDrag(bool immediate)
    {
        _dragging = false;
        SetPreview(-1);

        if (immediate)
        {
            _returnTween?.Kill();
            _returnTween = null;
            _restPosition = CalculateRestPosition();
            Position = _restPosition;
            Rotation = 0.0f;
            Scale = Vector2.One;
            return;
        }

        ReturnToRest();
    }

    private void ReturnToRest()
    {
        _restPosition = CalculateRestPosition();
        _returnTween?.Kill();
        if (GameSettings.ReduceMotion)
        {
            _returnTween = null;
            Position = _restPosition;
            Rotation = 0.0f;
            Scale = Vector2.One;
            return;
        }

        _returnTween = CreateTween().SetParallel();
        _returnTween.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
        _returnTween.TweenProperty(this, "position", _restPosition, 0.2);
        _returnTween.TweenProperty(this, "rotation", 0.0f, 0.2);
        _returnTween.TweenProperty(this, "scale", Vector2.One, 0.2);
    }

    private Vector2 CalculateRestPosition()
    {
        if (GetParent() is not Control parentControl)
        {
            return _restPosition;
        }

        return new Vector2(
            parentControl.Size.X * AnchorLeft + _restOffsets.X,
            parentControl.Size.Y * AnchorTop + _restOffsets.Y);
    }
}
