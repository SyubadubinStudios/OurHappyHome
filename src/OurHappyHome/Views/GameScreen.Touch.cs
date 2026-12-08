using System.Numerics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using OurHappyHome.UI;
using Point = Avalonia.Point;

namespace OurHappyHome.Views;

/// <summary>
/// Touch screens (Android): a virtual joystick to walk, a few round buttons for the actions that are
/// on keys, one-finger drag on the world to turn the camera, two-finger pinch to zoom, tap to walk / place.
/// </summary>
public sealed partial class GameScreen
{
    private readonly Dictionary<long, Point> _touches = [];
    private double _pinchDistance;
    private Grid? _touchLayer;
    private VirtualJoystick? _joystick;
    private Control? _buildRotateButton;

    /// <summary>Joystick direction: X right, Y forward, length 0..1.</summary>
    private Vector2 TouchMove => _joystick?.Value ?? Vector2.Zero;

    private bool TouchRun => _joystick is { } j && j.Value.Length() > 0.9f;

    private void BuildTouchControls()
    {
        if (!AppPlatform.IsMobile)
        {
            return;
        }

        if (_touchLayer is not null)
        {
            _root.Children.Remove(_touchLayer);
        }

        _touchLayer = new Grid { IsHitTestVisible = true };
        _joystick = new VirtualJoystick
        {
            Width = 190,
            Height = 190,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(26, 0, 0, 26),
        };
        _touchLayer.Children.Add(_joystick);

        StackPanel actions = new()
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(230, 0, 0, 30),
        };
        actions.Children.Add(RoundButton("🔦", () => Session.FlashlightOn = !Session.FlashlightOn));
        actions.Children.Add(RoundButton("📸", () => Session.TakeFamilyPhoto()));
        actions.Children.Add(RoundButton("👨‍👩‍👧‍👦", () => Session.SwitchControl()));
        _buildRotateButton = RoundButton("↻", BuildRotate);
        _buildRotateButton.IsVisible = false;
        actions.Children.Add(_buildRotateButton);
        _touchLayer.Children.Add(actions);

        // Above the HUD (so the stick always gets the finger) but below panels and mini-games.
        int index = _root.Children.IndexOf(_panels);
        _root.Children.Insert(index < 0 ? _root.Children.Count : index, _touchLayer);
    }

    private static Control RoundButton(string icon, Action action)
    {
        Button b = new()
        {
            Width = 64,
            Height = 64,
            CornerRadius = new CornerRadius(32),
            Background = Ui.B("#E6FFF8EC"),
            BorderBrush = Ui.B("#D9C3A8"),
            BorderThickness = new Thickness(2),
            Content = new TextBlock { Text = icon, FontSize = 28, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Padding = new Thickness(0),
        };
        b.Click += (_, _) => action();
        return b;
    }

    /// <summary>Called every frame: hides the touch controls while a panel is open, shows build tools in build mode.</summary>
    private void UpdateTouchControls()
    {
        if (_touchLayer is null)
        {
            return;
        }

        _touchLayer.IsVisible = !PanelOpen || _buildMode;
        if (_buildRotateButton is not null)
        {
            _buildRotateButton.IsVisible = _buildMode;
        }
    }

    /// <summary>Touch press on the 3D view. Returns true when handled here.</summary>
    private bool TouchPressed(PointerPressedEventArgs e)
    {
        if (e.Pointer.Type != PointerType.Touch)
        {
            return false;
        }

        Point p = e.GetPosition(_view);
        _touches[e.Pointer.Id] = p;
        if (_touches.Count == 1)
        {
            _leftDown = p;
            _dragged = false;
            if (_buildMode)
            {
                BuildPointerMoved(p);
            }
        }
        else if (_touches.Count == 2)
        {
            // A second finger turns the gesture into a pinch: no tap at the end.
            _dragged = true;
            _pinchDistance = PinchDistance();
        }

        return true;
    }

    private bool TouchMoved(PointerEventArgs e)
    {
        if (e.Pointer.Type != PointerType.Touch || !_touches.TryGetValue(e.Pointer.Id, out Point last))
        {
            return false;
        }

        Point p = e.GetPosition(_view);
        _touches[e.Pointer.Id] = p;
        if (_renderer is null)
        {
            return true;
        }

        if (_touches.Count >= 2)
        {
            double distance = PinchDistance();
            if (_pinchDistance > 10 && distance > 10)
            {
                _renderer.Rig.Zoom = Math.Clamp(_renderer.Rig.Zoom * (float)(_pinchDistance / distance), 0.35f, 2.6f);
            }

            _pinchDistance = distance;
            return true;
        }

        if (_leftDown is { } down && (Math.Abs(p.X - down.X) + Math.Abs(p.Y - down.Y)) > 14)
        {
            _dragged = true;
        }

        if (_buildMode)
        {
            BuildPointerMoved(p);
        }
        else if (_dragged)
        {
            Avalonia.Vector delta = p - last;
            _renderer.Rig.Yaw -= (float)delta.X * 0.008f;
            _renderer.Rig.PitchOffset = Math.Clamp(_renderer.Rig.PitchOffset + ((float)delta.Y * 0.005f), -0.4f, 0.5f);
        }

        return true;
    }

    /// <summary>Touch release: forgets the finger; a tap falls through to the normal click handling.</summary>
    private bool TouchReleased(PointerReleasedEventArgs e)
    {
        if (e.Pointer.Type != PointerType.Touch)
        {
            return false;
        }

        _touches.Remove(e.Pointer.Id);
        if (_touches.Count > 0)
        {
            _leftDown = null;
            return true;
        }

        return false;
    }

    private double PinchDistance()
    {
        Point[] points = [.. _touches.Values.Take(2)];
        return points.Length < 2 ? 0 : Math.Sqrt(Math.Pow(points[0].X - points[1].X, 2) + Math.Pow(points[0].Y - points[1].Y, 2));
    }
}

/// <summary>An on-screen thumb stick. <see cref="Value"/> is X right / Y up, length 0..1.</summary>
public sealed class VirtualJoystick : Control
{
    private static readonly IBrush BaseFill = new SolidColorBrush(Color.Parse("#55FFF8EC"));
    private static readonly IPen BasePen = new Pen(new SolidColorBrush(Color.Parse("#AAFFFFFF")), 3);
    private static readonly IBrush KnobFill = new SolidColorBrush(Color.Parse("#EEF28C38"));
    private static readonly IPen KnobPen = new Pen(Brushes.White, 3);
    private IPointer? _pointer;
    private Point _knob;

    public VirtualJoystick()
    {
        Background = Brushes.Transparent;
    }

    public IBrush? Background { get; set; }

    public Vector2 Value { get; private set; }

    private double Radius => Math.Min(Bounds.Width, Bounds.Height) / 2 - 8;

    private Point Centre => new(Bounds.Width / 2, Bounds.Height / 2);

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        _pointer = e.Pointer;
        e.Pointer.Capture(this);
        Track(e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_pointer == e.Pointer)
        {
            Track(e.GetPosition(this));
            e.Handled = true;
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_pointer == e.Pointer)
        {
            Reset();
            e.Pointer.Capture(null);
            e.Handled = true;
        }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        Reset();
    }

    private void Reset()
    {
        _pointer = null;
        _knob = default;
        Value = Vector2.Zero;
        InvalidateVisual();
    }

    private void Track(Point p)
    {
        double r = Math.Max(1, Radius * 0.62);
        double dx = p.X - Centre.X;
        double dy = p.Y - Centre.Y;
        double length = Math.Sqrt((dx * dx) + (dy * dy));
        if (length > r)
        {
            dx = dx / length * r;
            dy = dy / length * r;
        }

        _knob = new Point(dx, dy);
        Vector2 v = new((float)(dx / r), (float)(-dy / r));
        Value = v.Length() < 0.12f ? Vector2.Zero : v;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        // Transparent fill over the whole square so the stick catches touches anywhere inside it.
        context.FillRectangle(Background ?? Brushes.Transparent, new Rect(Bounds.Size));
        context.DrawEllipse(BaseFill, BasePen, Centre, Radius, Radius);
        double knob = Radius * 0.38;
        context.DrawEllipse(KnobFill, KnobPen, Centre + _knob, knob, knob);
    }
}
