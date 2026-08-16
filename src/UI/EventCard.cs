using Godot;
using MedievalCardGame.Application;
using MedievalCardGame.Data;
using MedievalCardGame.Systems;

namespace MedievalCardGame.UI;

public partial class EventCard : PanelContainer
{
    private const float KeyboardDragDuration = 0.11f;
    private const float ControllerDragDeadzone = 0.22f;

    [Export(PropertyHint.Range, "20,300,1")]
    public float CommitDistance { get; set; } = 105.0f;

    [Export(PropertyHint.Range, "20,500,1")]
    public float MaximumDragDistance { get; set; } = 190.0f;

    [Export(PropertyHint.Range, "0,1,0.05")]
    public float MinimumDirectionAlignment { get; set; } = 0.5f;

    public event Action<int>? ChoiceCommitted;
    public event Action<int>? ChoicePreviewChanged;
    public event Action? ResultAdvanceRequested;

    public float ResultProgress { get; private set; } = -1.0f;
    public bool IsResultTapEnabled { get; private set; }

    private Label _ornamentLabel = null!;
    private TextureRect _sourceDeckIcon = null!;
    private Label _titleLabel = null!;
    private RichTextLabel _descriptionLabel = null!;
    private RichTextLabel _previewLabel = null!;
    private RichTextLabel _dragHintLabel = null!;
    private IReadOnlyList<EventChoice> _choices = Array.Empty<EventChoice>();
    private IReadOnlyList<Vector2> _directions = Array.Empty<Vector2>();
    private bool _isFollowUp;
    private string _eventDescription = string.Empty;
    private Vector2 _pointerStart;
    private Vector2 _restPosition;
    private Vector2 _restOffsets;
    private bool _dragging;
    private bool _keyboardAnimating;
    private bool _interactionEnabled;
    private int _keyboardHeldIndex = -1;
    private Vector2 _keyboardHeldDirection;
    private Vector2 _controllerInput;
    private bool _controllerDragging;
    private int _previewIndex = -1;
    private Tween? _returnTween;

    public override void _Ready()
    {
        _ornamentLabel = GetNode<Label>("%CardOrnamentLabel");
        _sourceDeckIcon = GetNode<TextureRect>("%CardSourceDeckIcon");
        _titleLabel = GetNode<Label>("%EventTitleLabel");
        _descriptionLabel = GetNode<RichTextLabel>("%EventDescriptionLabel");
        _previewLabel = GetNode<RichTextLabel>("%ChoicePreviewLabel");
        _dragHintLabel = GetNode<RichTextLabel>("%DragHintLabel");
        InputMethodTracker.Initialize();
        InputMethodTracker.Changed += OnInputMethodChanged;
        PivotOffset = Size / 2.0f;
        _restOffsets = new Vector2(OffsetLeft, OffsetTop);
        _restPosition = CalculateRestPosition();
    }

    public override void _ExitTree()
    {
        InputMethodTracker.Changed -= OnInputMethodChanged;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
        {
            PivotOffset = Size / 2.0f;
        }
    }

    public override void _Draw()
    {
        if (IsResultTapEnabled || ResultProgress < 0.0f)
        {
            return;
        }

        Vector2 center = new(Size.X - 42.0f, Size.Y - 42.0f);
        const float radius = 17.0f;
        const float startAngle = -Mathf.Pi / 2.0f;
        DrawArc(
            center,
            radius,
            startAngle,
            startAngle + Mathf.Tau,
            32,
            new Color(0.28f, 0.24f, 0.21f, 0.82f),
            4.0f,
            true);

        if (ResultProgress > 0.0f)
        {
            DrawArc(
                center,
                radius,
                startAngle,
                startAngle + Mathf.Tau * ResultProgress,
                32,
                new Color(0.91f, 0.72f, 0.38f, 1.0f),
                5.0f,
                true);
        }
    }

    public override void _GuiInput(InputEvent inputEvent)
    {
        InputMethodTracker.Observe(inputEvent);
        if (IsResultTapEnabled
            && inputEvent is InputEventMouseButton
            {
                ButtonIndex: MouseButton.Left,
                Pressed: true,
            })
        {
            AcceptEvent();
            RequestResultAdvance();
            return;
        }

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
                    BeginDrag(mouseButton.GlobalPosition);
                }
                else
                {
                    FinishDrag();
                }

                AcceptEvent();
                break;

            case InputEventMouseMotion mouseMotion:
                if (_dragging)
                {
                    UpdateDrag(mouseMotion.GlobalPosition);
                    AcceptEvent();
                }

                break;
        }
    }

    public override void _Input(InputEvent inputEvent)
    {
        InputMethodTracker.Observe(inputEvent);
        switch (inputEvent)
        {
            case InputEventJoypadMotion joyMotion
                when joyMotion.Axis is JoyAxis.LeftX or JoyAxis.LeftY:
                if (HandleControllerMotion(joyMotion))
                {
                    GetViewport().SetInputAsHandled();
                }

                break;

            case InputEventJoypadButton
            {
                Pressed: true,
                ButtonIndex: JoyButton.A,
            }:
                if (IsResultTapEnabled)
                {
                    GetViewport().SetInputAsHandled();
                    RequestResultAdvance();
                }
                else if (_controllerDragging)
                {
                    GetViewport().SetInputAsHandled();
                    FinishControllerDrag();
                }

                break;

            case InputEventJoypadButton
            {
                Pressed: true,
                ButtonIndex: JoyButton.B,
            } when _controllerDragging:
                GetViewport().SetInputAsHandled();
                CancelDrag(immediate: false);
                break;
        }
    }

    public override void _UnhandledKeyInput(InputEvent inputEvent)
    {
        InputMethodTracker.Observe(inputEvent);
        if (inputEvent is not InputEventKey { Pressed: true, Echo: false } keyEvent)
        {
            return;
        }

        Key keycode = keyEvent.Keycode != Key.None
            ? keyEvent.Keycode
            : keyEvent.PhysicalKeycode;
        if (IsResultTapEnabled && keycode is Key.Enter or Key.KpEnter or Key.Space)
        {
            GetViewport().SetInputAsHandled();
            RequestResultAdvance();
            return;
        }

        if (!_interactionEnabled || _dragging || _controllerDragging || _keyboardAnimating)
        {
            return;
        }

        if (_choices.Count > ChoiceLayoutResolver.ArrowKeyChoiceLimit)
        {
            HandleNumberChoiceInput(keycode);
            return;
        }

        Vector2 direction = keycode switch
        {
            Key.Up => Vector2.Up,
            Key.Down => Vector2.Down,
            Key.Left => Vector2.Left,
            Key.Right => Vector2.Right,
            _ => Vector2.Zero,
        };

        if (!direction.IsZeroApprox())
        {
            GetViewport().SetInputAsHandled();
            int selectedIndex = FindArmedChoice(direction * MaximumDragDistance);
            if (_keyboardHeldIndex < 0)
            {
                if (selectedIndex >= 0)
                {
                    AnimateKeyboardHold(
                        selectedIndex,
                        _directions[selectedIndex],
                        direction);
                }
            }
            else if (direction == _keyboardHeldDirection && selectedIndex == _keyboardHeldIndex)
            {
                CommitKeyboardHeldChoice(selectedIndex);
            }
            else if (direction == -_keyboardHeldDirection)
            {
                ReturnKeyboardHoldToNeutral();
            }
        }
    }

    private void HandleNumberChoiceInput(Key keycode)
    {
        if (keycode == Key.Backspace && _keyboardHeldIndex >= 0)
        {
            GetViewport().SetInputAsHandled();
            ReturnKeyboardHoldToNeutral();
            return;
        }

        int selectedIndex = GetNumberChoiceIndex(keycode);
        if (selectedIndex < 0 || selectedIndex >= _choices.Count)
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        if (selectedIndex == _keyboardHeldIndex)
        {
            CommitKeyboardHeldChoice(selectedIndex);
            return;
        }

        AnimateKeyboardHold(selectedIndex, _directions[selectedIndex], Vector2.Zero);
    }

    public void PresentEvent(
        EventAbstract eventResource,
        IReadOnlyList<EventChoice> choices,
        DeckResource? sourceDeck)
    {
        ResetResultPresentation();
        CancelDrag(immediate: true);
        _choices = choices;
        _directions = ChoiceLayoutResolver.CalculateDirections(choices.Count);
        _eventDescription = eventResource.Description;
        _isFollowUp = sourceDeck is null;
        _ornamentLabel.Text = _isFollowUp ? "ROYAL DECREE · FOLLOW-UP" : "ROYAL DECREE";
        _sourceDeckIcon.Texture = sourceDeck?.Icon;
        _sourceDeckIcon.TooltipText = sourceDeck?.DisplayName ?? string.Empty;
        _sourceDeckIcon.Visible = !_isFollowUp;
        _titleLabel.Text = eventResource.Title;
        SetDescription(_eventDescription);
        SetNeutralPrompt();
        _interactionEnabled = choices.Count > 0;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        SelfModulate = Colors.White;
    }

    public void ShowResult(string resultText, bool tapToAdvance)
    {
        _choices = Array.Empty<EventChoice>();
        _directions = Array.Empty<Vector2>();
        _previewIndex = -1;
        _interactionEnabled = false;
        IsResultTapEnabled = tapToAdvance;
        ResultProgress = tapToAdvance ? -1.0f : 0.0f;
        MouseDefaultCursorShape = tapToAdvance ? CursorShape.PointingHand : CursorShape.Arrow;
        _ornamentLabel.Text = _isFollowUp ? "DECREE SEALED · FOLLOW-UP" : "DECREE SEALED";
        SetPlainDescription(resultText);
        SetResultPrompt(tapToAdvance);
        SelfModulate = new Color(1.05f, 1.0f, 0.86f, 1.0f);
        QueueRedraw();
    }

    public void SetResultProgress(float progress)
    {
        float nextProgress = Mathf.Clamp(progress, 0.0f, 1.0f);
        if (Mathf.IsEqualApprox(ResultProgress, nextProgress))
        {
            return;
        }

        ResultProgress = nextProgress;
        QueueRedraw();
    }

    public void ShowMessage(string title, string description)
    {
        ResetResultPresentation();
        CancelDrag(immediate: true);
        _choices = Array.Empty<EventChoice>();
        _directions = Array.Empty<Vector2>();
        _eventDescription = string.Empty;
        _isFollowUp = false;
        _ornamentLabel.Text = "ROYAL CHRONICLE";
        _sourceDeckIcon.Texture = null;
        _sourceDeckIcon.TooltipText = string.Empty;
        _sourceDeckIcon.Visible = false;
        _titleLabel.Text = title;
        SetPlainDescription(description);
        SetPrompt(string.Empty, string.Empty);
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

    public void SetResponsiveSize(Vector2 size)
    {
        if (Size.IsEqualApprox(size))
        {
            return;
        }

        CancelDrag(immediate: true);
        CustomMinimumSize = size;
        OffsetLeft = -size.X / 2.0f;
        OffsetTop = -size.Y / 2.0f;
        OffsetRight = size.X / 2.0f;
        OffsetBottom = size.Y / 2.0f;
        _restOffsets = new Vector2(OffsetLeft, OffsetTop);
        _restPosition = CalculateRestPosition();
        _descriptionLabel.CustomMinimumSize = new Vector2(
            Mathf.Max(0.0f, size.X - 74.0f),
            0.0f);
        PivotOffset = size / 2.0f;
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

        if (_keyboardHeldIndex >= 0 || _controllerDragging)
        {
            CancelDrag(immediate: true);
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
        ApplyDragOffset(offset);
    }

    private void ApplyDragOffset(Vector2 offset)
    {
        Position = _restPosition + offset;
        Rotation = offset.X * 0.0008f;
        float lift = Mathf.Clamp(offset.Length() / MaximumDragDistance, 0.0f, 1.0f);
        Scale = Vector2.One * Mathf.Lerp(1.0f, 1.025f, lift);

        SetPreview(FindArmedChoice(offset));
    }

    private bool HandleControllerMotion(InputEventJoypadMotion joyMotion)
    {
        if (!_interactionEnabled
            || _dragging
            || _keyboardAnimating
            || _keyboardHeldIndex >= 0)
        {
            return false;
        }

        if (joyMotion.Axis == JoyAxis.LeftX)
        {
            _controllerInput.X = joyMotion.AxisValue;
        }
        else
        {
            _controllerInput.Y = joyMotion.AxisValue;
        }

        float rawStrength = _controllerInput.Length();
        if (rawStrength <= ControllerDragDeadzone)
        {
            if (_controllerDragging)
            {
                CancelDrag(immediate: false);
            }

            return true;
        }

        if (!_controllerDragging)
        {
            _returnTween?.Kill();
            _returnTween = null;
            _restPosition = CalculateRestPosition();
            _controllerDragging = true;
            MoveToFront();
        }

        float dragStrength = Mathf.InverseLerp(
            ControllerDragDeadzone,
            1.0f,
            Mathf.Min(rawStrength, 1.0f));
        Vector2 offset = _controllerInput.Normalized()
            * MaximumDragDistance
            * dragStrength;
        ApplyDragOffset(offset);
        return true;
    }

    private void FinishControllerDrag()
    {
        if (!_controllerDragging)
        {
            return;
        }

        Vector2 offset = Position - _restPosition;
        int selectedIndex = FindArmedChoice(offset);
        _controllerDragging = false;
        _controllerInput = Vector2.Zero;
        ReturnToRest();

        if (selectedIndex >= 0)
        {
            CommitChoice(selectedIndex);
        }
        else
        {
            SetPreview(-1);
        }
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
        ReturnToRest();

        if (selectedIndex >= 0)
        {
            CommitChoice(selectedIndex);
        }
        else
        {
            SetPreview(-1);
        }
    }

    private void AnimateKeyboardHold(int index, Vector2 cardDirection, Vector2 cancelDirection)
    {
        if (!_interactionEnabled || index < 0 || index >= _choices.Count)
        {
            return;
        }

        _keyboardAnimating = true;
        _keyboardHeldIndex = index;
        _keyboardHeldDirection = cancelDirection;
        SetPreview(index);
        _interactionEnabled = false;
        _returnTween?.Kill();
        _restPosition = CalculateRestPosition();
        Vector2 offset = cardDirection
            * Mathf.Min(MaximumDragDistance, CommitDistance * 1.3f);
        float lift = Mathf.Clamp(offset.Length() / MaximumDragDistance, 0.0f, 1.0f);
        MoveToFront();

        if (GameSettings.ReduceMotion)
        {
            Position = _restPosition + offset;
            Rotation = offset.X * 0.0008f;
            Scale = Vector2.One * Mathf.Lerp(1.0f, 1.025f, lift);
            _keyboardAnimating = false;
            _interactionEnabled = true;
            return;
        }

        _returnTween = CreateTween().SetParallel();
        _returnTween.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        _returnTween.TweenProperty(this, "position", _restPosition + offset, KeyboardDragDuration);
        _returnTween.TweenProperty(this, "rotation", offset.X * 0.0008f, KeyboardDragDuration);
        _returnTween.TweenProperty(
            this,
            "scale",
            Vector2.One * Mathf.Lerp(1.0f, 1.025f, lift),
            KeyboardDragDuration);
        _returnTween.Chain().TweenCallback(Callable.From(() =>
        {
            _returnTween = null;
            _keyboardAnimating = false;
            _interactionEnabled = true;
        }));
    }

    private void ReturnKeyboardHoldToNeutral()
    {
        if (_keyboardHeldIndex < 0)
        {
            return;
        }

        _keyboardAnimating = true;
        ClearKeyboardHold();
        SetPreview(-1);
        _interactionEnabled = false;
        _returnTween?.Kill();
        _restPosition = CalculateRestPosition();
        if (GameSettings.ReduceMotion)
        {
            Position = _restPosition;
            Rotation = 0.0f;
            Scale = Vector2.One;
            _keyboardAnimating = false;
            _interactionEnabled = true;
            return;
        }

        _returnTween = CreateTween().SetParallel();
        _returnTween.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        _returnTween.TweenProperty(this, "position", _restPosition, KeyboardDragDuration);
        _returnTween.TweenProperty(this, "rotation", 0.0f, KeyboardDragDuration);
        _returnTween.TweenProperty(this, "scale", Vector2.One, KeyboardDragDuration);
        _returnTween.Chain().TweenCallback(Callable.From(() =>
        {
            _returnTween = null;
            _keyboardAnimating = false;
            _interactionEnabled = true;
        }));
    }

    private void CommitChoice(int index)
    {
        if (!_interactionEnabled || index < 0 || index >= _choices.Count)
        {
            return;
        }

        _interactionEnabled = false;
        CompleteChoiceCommit(index);
    }

    private void CommitKeyboardHeldChoice(int index)
    {
        if (!_interactionEnabled || index != _keyboardHeldIndex)
        {
            return;
        }

        _interactionEnabled = false;
        ClearKeyboardHold();
        ReturnToRest();
        CompleteChoiceCommit(index);
    }

    private void CompleteChoiceCommit(int index)
    {
        ClearKeyboardHold();
        _keyboardAnimating = false;
        ChoiceCommitted?.Invoke(index);
    }

    private void RequestResultAdvance()
    {
        if (!IsResultTapEnabled)
        {
            return;
        }

        IsResultTapEnabled = false;
        MouseDefaultCursorShape = CursorShape.Arrow;
        ResultAdvanceRequested?.Invoke();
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
            if (_controllerDragging)
            {
                SetPrompt(
                    $"{InputGlyphs.FaceSouth()} Release this decree",
                    $"{InputGlyphs.FaceEast(24)} CANCEL");
            }
            else if (_keyboardHeldIndex >= 0
                && _choices.Count > ChoiceLayoutResolver.ArrowKeyChoiceLimit)
            {
                SetPrompt(
                    $"{InputGlyphs.NumberKeys()} Press {_keyboardHeldIndex + 1} again to confirm",
                    "ANOTHER NUMBER TO PREVIEW / BACKSPACE TO CANCEL");
            }
            else
            {
                bool keyboardHeld = _keyboardHeldIndex >= 0;
                string inputIcon = keyboardHeld
                    ? InputGlyphs.ArrowKeys()
                    : InputMethodTracker.Current == InputMethodKind.Touch
                        ? InputGlyphs.TouchDrag()
                        : InputGlyphs.PointerDrag();
                SetPrompt(
                    keyboardHeld
                        ? $"{inputIcon} Press the same arrow to confirm"
                        : $"{inputIcon} Release to confirm this decree",
                    keyboardHeld
                        ? "OPPOSITE ARROW TO CANCEL"
                        : "RETURN TO CENTER TO CANCEL");
            }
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
        bool singleChoice = _choices.Count == 1;
        switch (InputMethodTracker.Current)
        {
            case InputMethodKind.Gamepad:
                SetPrompt(
                    singleChoice
                        ? $"{InputGlyphs.LeftStick()} Tilt up to proceed"
                        : $"{InputGlyphs.LeftStick()} Tilt toward a decree",
                    $"{InputGlyphs.FaceSouth(22)} RELEASE   "
                        + $"{InputGlyphs.FaceEast(22)} CANCEL");
                break;

            case InputMethodKind.Keyboard:
                bool numbered = _choices.Count > ChoiceLayoutResolver.ArrowKeyChoiceLimit;
                SetPrompt(
                    numbered
                        ? $"{InputGlyphs.NumberKeys()} Press 1-{_choices.Count} to preview"
                        : singleChoice
                            ? $"{InputGlyphs.ArrowKeys()} Press Up to proceed"
                            : $"{InputGlyphs.ArrowKeys()} Press an arrow to preview",
                    "PRESS AGAIN TO CONFIRM");
                break;

            case InputMethodKind.Touch:
                SetPrompt(
                    singleChoice
                        ? $"{InputGlyphs.TouchDrag()} Swipe up to proceed"
                        : $"{InputGlyphs.TouchDrag()} Drag toward a decree",
                    singleChoice ? "SWIPE UP" : "DRAG TO PREVIEW");
                break;

            default:
                SetPrompt(
                    singleChoice
                        ? $"{InputGlyphs.PointerDrag()} Drag up to proceed"
                        : $"{InputGlyphs.PointerDrag()} Drag toward a decree",
                    singleChoice ? "DRAG UP" : "DRAG TO PREVIEW");
                break;
        }
    }

    private void SetResultPrompt(bool tapToAdvance)
    {
        if (!tapToAdvance)
        {
            SetPrompt("THE DECREE IS CARRIED OUT", "NEXT DECREE APPROACHES");
            return;
        }

        string hint = InputMethodTracker.Current switch
        {
            InputMethodKind.Gamepad => $"{InputGlyphs.FaceSouth(24)} Continue",
            InputMethodKind.Keyboard => $"{InputGlyphs.Enter(24)} Enter / Space",
            InputMethodKind.Touch => $"{InputGlyphs.TouchDrag(24)} Tap to continue",
            _ => $"{InputGlyphs.PointerDrag(24)} Click to continue",
        };
        SetPrompt("THE DECREE IS CARRIED OUT", hint);
    }

    private void OnInputMethodChanged(InputMethodKind inputMethod)
    {
        if (IsResultTapEnabled)
        {
            SetResultPrompt(tapToAdvance: true);
        }
        else if (_previewIndex < 0 && _choices.Count > 0)
        {
            SetNeutralPrompt();
        }
    }

    private void SetPrompt(string primary, string secondary)
    {
        _previewLabel.Text = InputGlyphs.Center(primary);
        _dragHintLabel.Text = InputGlyphs.Center(secondary);
    }

    private void ResetResultPresentation()
    {
        IsResultTapEnabled = false;
        ResultProgress = -1.0f;
        QueueRedraw();
    }

    private void CancelDrag(bool immediate)
    {
        _dragging = false;
        _controllerDragging = false;
        _controllerInput = Vector2.Zero;
        ClearKeyboardHold();
        _keyboardAnimating = false;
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

    private void ClearKeyboardHold()
    {
        _keyboardHeldIndex = -1;
        _keyboardHeldDirection = Vector2.Zero;
    }

    private static int GetNumberChoiceIndex(Key keycode)
    {
        return keycode switch
        {
            Key.Key1 or Key.Kp1 => 0,
            Key.Key2 or Key.Kp2 => 1,
            Key.Key3 or Key.Kp3 => 2,
            Key.Key4 or Key.Kp4 => 3,
            Key.Key5 or Key.Kp5 => 4,
            Key.Key6 or Key.Kp6 => 5,
            Key.Key7 or Key.Kp7 => 6,
            Key.Key8 or Key.Kp8 => 7,
            Key.Key9 or Key.Kp9 => 8,
            _ => -1,
        };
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
