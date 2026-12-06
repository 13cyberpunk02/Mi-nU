using Microsoft.Maui.Controls.Shapes;

namespace Mi_nU.Controls.Kit
{
    public enum SkeletonKind { ChatList, Messages }

    /// <summary>
    /// Grey shapes where content is about to be, gently pulsing until it arrives: rows of chats with an avatar and two
    /// lines, or message bubbles on both sides. It pulses only while visible.
    /// </summary>
    public class SkeletonView : ContentView
    {
        public static readonly BindableProperty KindProperty =
            BindableProperty.Create(nameof(Kind), typeof(SkeletonKind), typeof(SkeletonView), SkeletonKind.ChatList,
                propertyChanged: (view, _, _) => ((SkeletonView)view).Build());

        const string Pulse = "SkeletonPulse";

        public SkeletonView()
        {
            InputTransparent = true;
            AutomationId = "Skeleton";
            SemanticProperties.SetDescription(this, "Загрузка");
            Build();
            PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(IsVisible))
                    Animate();
            };
            Loaded += (_, _) => Animate();
            Unloaded += (_, _) => this.AbortAnimation(Pulse);
        }

        public SkeletonKind Kind
        {
            get => (SkeletonKind)GetValue(KindProperty);
            set => SetValue(KindProperty, value);
        }

        void Build() => Content = Kind == SkeletonKind.ChatList ? ChatRows() : Bubbles();

        static VerticalStackLayout ChatRows()
        {
            var rows = new VerticalStackLayout { Padding = new Thickness(16, 8) };
            // Lines of different lengths, so it reads as a list rather than a pattern.
            double[] names = [140, 110, 170, 120, 150, 100, 160, 130];
            double[] lines = [220, 180, 240, 160, 210, 190, 230, 170];
            for (var i = 0; i < names.Length; i++)
            {
                var row = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = 12, Padding = new Thickness(0, 10) };
                row.Add(Shape(52, 52, new Ellipse()), 0);
                row.Add(new VerticalStackLayout
                {
                    Spacing = 8,
                    VerticalOptions = LayoutOptions.Center,
                    Children = { Shape(names[i], 14, Rounded(7)), Shape(lines[i], 12, Rounded(6)) },
                }, 1);
                rows.Children.Add(row);
            }
            return rows;
        }

        static VerticalStackLayout Bubbles()
        {
            var stack = new VerticalStackLayout { Padding = new Thickness(12, 16), Spacing = 10, VerticalOptions = LayoutOptions.End };
            (bool Mine, double Width, double Height)[] bubbles =
                [(false, 180, 40), (false, 240, 56), (true, 160, 40), (false, 120, 40), (true, 230, 72), (true, 140, 40), (false, 200, 56)];
            foreach (var (mine, width, height) in bubbles)
            {
                var bubble = Shape(width, height, mine ? Rounded(18, 18, 18, 6) : Rounded(18, 18, 6, 18));
                bubble.HorizontalOptions = mine ? LayoutOptions.End : LayoutOptions.Start;
                stack.Children.Add(bubble);
            }
            return stack;
        }

        static RoundRectangle Rounded(double all) => new() { CornerRadius = all };

        static RoundRectangle Rounded(double topLeft, double topRight, double bottomLeft, double bottomRight) =>
            new() { CornerRadius = new CornerRadius(topLeft, topRight, bottomLeft, bottomRight) };

        static Border Shape(double width, double height, IShape shape)
        {
            var border = new Border { WidthRequest = width, HeightRequest = height, StrokeThickness = 0, StrokeShape = shape, HorizontalOptions = LayoutOptions.Start };
            border.SetDynamicResource(BackgroundColorProperty, "Pill");
            return border;
        }

        void Animate()
        {
            this.AbortAnimation(Pulse);
            Opacity = 1;
            if (!IsVisible || !IsLoaded)
                return;
            // Down to half and back, over a little more than a second, as long as it shows.
            new Animation
            {
                { 0, 0.5, new Animation(v => Opacity = v, 1, 0.45, Easing.SinInOut) },
                { 0.5, 1, new Animation(v => Opacity = v, 0.45, 1, Easing.SinInOut) },
            }.Commit(this, Pulse, length: 1200, repeat: () => IsVisible && IsLoaded);
        }
    }
}
