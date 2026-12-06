namespace Mi_nU.Themes
{
    public partial class LightTheme : ResourceDictionary
    {
        public LightTheme() => InitializeComponent();
    }

    public partial class DarkTheme : ResourceDictionary
    {
        public DarkTheme() => InitializeComponent();
    }

    /// <summary>Keeps the light or dark color dictionary in step with the system theme.</summary>
    public static class ThemeManager
    {
        static ResourceDictionary? _current;

        public static void Apply(Application app)
        {
            var merged = app.Resources.MergedDictionaries;
            // Only the previous theme goes: Styles.xaml stays merged.
            if (_current is not null)
                merged.Remove(_current);

            var dark = app.RequestedTheme == AppTheme.Dark;
            _current = dark ? new DarkTheme() : new LightTheme();
            merged.Add(_current);
            MatchStatusBar();
        }

        /// <summary>
        /// The colour along the top of a page, which the status bar above it takes: its navigation bar when it shows one,
        /// otherwise its own background.
        /// </summary>
        static Color? TopOf(Page? page)
        {
            if (page is null)
                return null;
            if (Shell.GetNavBarIsVisible(page))
                return Application.Current?.Resources.TryGetValue("Surface", out var surface) == true ? surface as Color : null;
            return page.BackgroundColor;
        }

        /// <summary>
        /// Gives the status bar the colour of the top of the page on screen, so the two read as one, on every page:
        /// painted on Android up to 14, and laid beneath it on 15 and later, where the app draws behind a transparent bar.
        /// Its icons are dark over a light colour and light over a dark one.
        /// </summary>
        public static void MatchStatusBar(Page? page = null)
        {
#if ANDROID
            if (Platform.CurrentActivity?.Window is not { } window)
                return;
            page ??= Shell.Current?.CurrentPage;
            page = page?.Navigation.ModalStack.LastOrDefault() ?? page;
            // A see-through page, such as the overlay of a sheet or dialog, leaves the status bar as the page beneath had it.
            if (TopOf(page) is not { Alpha: > 0.99f } top)
                return;
            var color = Microsoft.Maui.Platform.ColorExtensions.ToPlatform(top);
            if (!OperatingSystem.IsAndroidVersionAtLeast(35))
                window.SetStatusBarColor(color);
            window.DecorView.SetBackgroundColor(color);
            if (AndroidX.Core.View.WindowCompat.GetInsetsController(window, window.DecorView) is { } insets)
                insets.AppearanceLightStatusBars = top.GetLuminosity() > 0.5;
#endif
        }
    }

    /// <summary>Lucide icon glyphs, drawn with the "Icons" font.</summary>
    public static class Icons
    {
        public const string Phone = "";
        public const string PhoneOff = "";
        public const string Video = "";
        public const string VideoOff = "";
        public const string Mic = "";
        public const string MicOff = "";
        public const string Send = "";
        public const string Back = "";
        public const string Plus = "";
        public const string Search = "";
        public const string Users = "";
        public const string Check = "";
        /// <summary>Two ticks: a message someone has read.</summary>
        public const string CheckCheck = "\uE392";
        public const string PhoneIncoming = "\uE13A";
        public const string PhoneOutgoing = "\uE13D";
        public const string PhoneMissed = "\uE13B";
        public const string SwitchCamera = "\uE180";
        public const string Volume = "\uE1AB";
        public const string Paperclip = "\uE131";
        public const string File = "\uE0C4";
        public const string ImageOff = "\uE1C0";
        public const string Camera = "\uE068";
        public const string Image = "\uE0F9";
        public const string Play = "\uE140";
        public const string Pause = "\uE132";
        public const string Trash = "\uE18E";
        public const string Reply = "\uE22A";
        public const string Pencil = "\uE1F9";
        public const string Forward = "\uE229";
        public const string Copy = "\uE0A2";
        public const string AlertCircle = "\uE07B";
        public const string Messages = "\uE412";
        public const string MessageCircle = "\uE11A";
        public const string Hand = "\uE1D7";
        public const string UserSearch = "\uE57E";
        public const string SearchX = "\uE4B2";
        public const string Close = "";
        public const string LogOut = "";
    }
}
