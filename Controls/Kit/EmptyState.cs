using Microsoft.Maui.Controls.Shapes;

namespace Mi_nU.Controls.Kit
{
    /// <summary>
    /// What a place shows while it has nothing to show: an icon in a soft circle, a title, and a hint at what to do.
    /// Set the three in XAML, or change them from code as the reason changes (nothing yet, nothing found).
    /// </summary>
    public class EmptyState : ContentView
    {
        public static readonly BindableProperty IconProperty =
            BindableProperty.Create(nameof(Icon), typeof(string), typeof(EmptyState), "", propertyChanged: (view, _, value) => ((EmptyState)view)._icon.Text = (string)value);
        public static readonly BindableProperty TitleProperty =
            BindableProperty.Create(nameof(Title), typeof(string), typeof(EmptyState), "", propertyChanged: (view, _, _) => ((EmptyState)view).Describe());
        public static readonly BindableProperty HintProperty =
            BindableProperty.Create(nameof(Hint), typeof(string), typeof(EmptyState), "", propertyChanged: (view, _, _) => ((EmptyState)view).Describe());

        readonly Label _icon = new() { FontFamily = "Icons", FontSize = 30, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        readonly Label _title = new() { FontFamily = "InterSemiBold", FontSize = 17, HorizontalTextAlignment = TextAlignment.Center, AutomationId = "EmptyTitle" };
        readonly Label _hint = new() { FontFamily = "Inter", FontSize = 14, HorizontalTextAlignment = TextAlignment.Center, LineHeight = 1.25, AutomationId = "EmptyHint" };

        public EmptyState()
        {
            _icon.SetDynamicResource(Label.TextColorProperty, "AccentInk");
            _title.SetDynamicResource(Label.TextColorProperty, "Text");
            _hint.SetDynamicResource(Label.TextColorProperty, "TextMuted");
            var circle = new Border
            {
                WidthRequest = 72,
                HeightRequest = 72,
                StrokeThickness = 0,
                StrokeShape = new Ellipse(),
                HorizontalOptions = LayoutOptions.Center,
                Margin = new Thickness(0, 0, 0, 8),
                Content = _icon,
            };
            circle.SetDynamicResource(BackgroundColorProperty, "AccentSoft");
            Content = new VerticalStackLayout
            {
                Spacing = 6,
                Padding = new Thickness(32, 24),
                MaximumWidthRequest = 340,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                Children = { circle, _title, _hint },
            };
        }

        /// <summary>A Lucide glyph, see <see cref="Themes.Icons"/>.</summary>
        public string Icon
        {
            get => (string)GetValue(IconProperty);
            set => SetValue(IconProperty, value);
        }

        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        public string Hint
        {
            get => (string)GetValue(HintProperty);
            set => SetValue(HintProperty, value);
        }

        /// <summary>All three at once, as the reason for being empty changes.</summary>
        public void Show(string icon, string title, string hint)
        {
            Icon = icon;
            Title = title;
            Hint = hint;
        }

        void Describe()
        {
            _title.Text = Title;
            _hint.Text = Hint;
            _hint.IsVisible = Hint.Length > 0;
            SemanticProperties.SetDescription(this, Hint.Length > 0 ? $"{Title}. {Hint}" : Title);
        }
    }
}
