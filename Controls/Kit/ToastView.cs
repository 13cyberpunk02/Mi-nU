using Microsoft.Maui.Controls.Shapes;

namespace Mi_nU.Controls.Kit
{
    /// <summary>
    /// A short notice at the bottom of a page, for something that went wrong with what the user just did: it fades in,
    /// goes by itself after a few seconds, and a tap sends it away sooner. Nothing on the page waits for it.
    /// Put one over the page's content, at the bottom, and call <see cref="Show"/>.
    /// </summary>
    public class ToastView : ContentView
    {
        static readonly TimeSpan Shown = TimeSpan.FromSeconds(4);

        readonly Label _text = new()
        {
            FontFamily = "InterMedium", FontSize = 14, TextColor = Colors.White, AutomationId = "ToastText",
            LineBreakMode = LineBreakMode.WordWrap, VerticalTextAlignment = TextAlignment.Center,
        };
        CancellationTokenSource? _hiding;

        public ToastView()
        {
            var icon = new Label
            {
                Text = Themes.Icons.AlertCircle, FontFamily = "Icons", FontSize = 18, VerticalTextAlignment = TextAlignment.Center,
                TextColor = Color.FromArgb("#FFB4AB"),
            };
            Content = new Border
            {
                // Dark in both themes, so it reads over any page.
                BackgroundColor = Color.FromArgb("#F0262B30"),
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 14 },
                Padding = new Thickness(14, 10, 16, 10),
                Shadow = new Shadow { Brush = Colors.Black, Opacity = 0.25f, Radius = 12, Offset = new Point(0, 4) },
                Content = new Grid
                {
                    ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)],
                    ColumnSpacing = 10,
                    Children = { icon, _text.Column(1) },
                },
            };
            HorizontalOptions = LayoutOptions.Center;
            VerticalOptions = LayoutOptions.End;
            MaximumWidthRequest = 460;
            AutomationId = "Toast";
            IsVisible = false;
            Opacity = 0;
            GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(Hide) });
        }

        /// <summary>The notice; a newer one replaces one still showing.</summary>
        public async void Show(string message)
        {
            _hiding?.Cancel();
            var hiding = _hiding = new CancellationTokenSource();
            _text.Text = message;
            SemanticProperties.SetDescription(this, message);
            IsVisible = true;
            await this.FadeToAsync(1, 150);
            try
            {
                await Task.Delay(Shown, hiding.Token);
            }
            catch (TaskCanceledException)
            {
                return;
            }
            await FadeOutAsync();
        }

        public async void Hide()
        {
            _hiding?.Cancel();
            _hiding = null;
            if (IsVisible)
                await FadeOutAsync();
        }

        async Task FadeOutAsync()
        {
            await this.FadeToAsync(0, 200);
            if (Opacity == 0)
                IsVisible = false;
        }
    }
}
