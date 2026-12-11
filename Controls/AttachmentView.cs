using Mi_nU.Services;
using MinU.Contracts;

namespace Mi_nU.Controls
{
    /// <summary>
    /// A file in a message. <see cref="LocalPath"/> is set while the sender's own copy is all there is, before upload,
    /// so the photo shows at once.
    /// </summary>
    public sealed record AttachmentItem(FileDto File, string? LocalPath = null)
    {
        /// <summary>Set in a bubble of photos only: the photo takes this width, edge to edge, without corners of its own.</summary>
        public double? FitWidth { get; init; }

        /// <summary>
        /// Someone else's voice or video message, newer than <see cref="PlayedMedia.Since"/>: it shows a dot until it has
        /// been played here.
        /// </summary>
        public bool TrackPlayed { get; init; }

        public bool Unplayed => TrackPlayed && !PlayedMedia.Has(File.Id);
    }

    /// <summary>A photo in its proportions, loaded from the device or storage, or for other files a line with the name.</summary>
    public class AttachmentView : ContentView
    {
        public const double MaxWidth = 260;
        const double MaxHeight = 320;
        const double MinSide = 80;

        public static readonly BindableProperty ItemProperty =
            BindableProperty.Create(nameof(Item), typeof(AttachmentItem), typeof(AttachmentView),
                propertyChanged: (view, _, value) => ((AttachmentView)view).Show(value as AttachmentItem));

        readonly Image _image = new() { Aspect = Aspect.AspectFill };
        readonly Label _placeholder = new() { FontFamily = "Icons", FontSize = 28, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        readonly Border _photo;
        readonly Microsoft.Maui.Controls.Shapes.RoundRectangle _photoShape = new() { CornerRadius = 12 };
        readonly Border _file;
        readonly Label _fileName = new() { FontFamily = "InterSemiBold", FontSize = 14, LineBreakMode = LineBreakMode.MiddleTruncation, MaxLines = 1 };
        readonly Label _fileSize = new() { FontSize = 12 };
        CancellationTokenSource? _loading;

        public AttachmentView()
        {
            _placeholder.SetDynamicResource(Label.TextColorProperty, "TextMuted");
            _photo = new Border
            {
                StrokeThickness = 0,
                StrokeShape = _photoShape,
                Content = new Grid { Children = { _placeholder, _image } },
            };
            _photo.SetDynamicResource(BackgroundColorProperty, "Pill");

            var icon = new Label { Text = Themes.Icons.File, FontFamily = "Icons", FontSize = 22, VerticalOptions = LayoutOptions.Center };
            icon.SetDynamicResource(Label.TextColorProperty, "AccentText");
            _fileSize.SetDynamicResource(Label.TextColorProperty, "TextMuted");
            _file = new Border
            {
                StrokeThickness = 0,
                Padding = new Thickness(10, 8),
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                Content = new Grid
                {
                    ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)],
                    ColumnSpacing = 10,
                    Children = { icon, new VerticalStackLayout { Children = { _fileName, _fileSize } }.Column(1) },
                },
                MaximumWidthRequest = MaxWidth,
            };
            _file.SetDynamicResource(BackgroundColorProperty, "Pill");

            // A voice message, as people know it: a round play button beside the recording's waveform, which fills
            // with colour as it plays, and the time under it.
            var button = new Border
            {
                WidthRequest = 42,
                HeightRequest = 42,
                StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.Ellipse(),
                Content = _voiceIcon,
                VerticalOptions = LayoutOptions.Center,
            };
            button.SetDynamicResource(BackgroundColorProperty, "Accent");
            _voiceIcon.SetDynamicResource(Label.TextColorProperty, "OnAccent");
            _voiceWave.SetDynamicResource(WaveformView.PlayedColorProperty, "Accent");
            _voiceWave.SetDynamicResource(WaveformView.RestColorProperty, "TextMuted");
            _voiceTime.SetDynamicResource(Label.TextColorProperty, "TextMuted");
            _voice = new Grid
            {
                WidthRequest = 236,
                AutomationId = "VoiceMessage",
                ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)],
                ColumnSpacing = 10,
                Children =
                {
                    button,
                    new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { _voiceWave, new HorizontalStackLayout { Spacing = 6, Children = { _voiceTime, _voiceDot } } } }.Column(1),
                },
            };
            Loaded += (_, _) =>
            {
                Player.Changed += ShowPlayback;
                MediaFocus.Taken += OnMediaTaken;
                _window = Window;
                if (_window is not null)
                {
                    _window.Stopped += OnWindowStopped;
                    _window.Resumed += OnWindowResumed;
                }
                PreviewNote();
            };
            Unloaded += (_, _) =>
            {
                Player.Changed -= ShowPlayback;
                MediaFocus.Taken -= OnMediaTaken;
                if (_window is not null)
                {
                    _window.Stopped -= OnWindowStopped;
                    _window.Resumed -= OnWindowResumed;
                    _window = null;
                }
                // Off screen, it stops rather than plays on unseen.
                HaltNote();
                ShowNote();
            };

            // A round video message: the video in its circle, a ring that fills as it plays, a play mark while it
            // doesn't, and its length under it.
            _noteRing.SetDynamicResource(RingProgress.ColorProperty, "Accent");
            _notePlay.SetDynamicResource(Label.TextColorProperty, "OnAccent");
            var playMark = new Border
            {
                WidthRequest = 48,
                HeightRequest = 48,
                StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.Ellipse(),
                BackgroundColor = Color.FromArgb("#80000000"),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                Content = _notePlay,
            };
            _notePlayMark = playMark;
            var circle = new Border
            {
                WidthRequest = NoteSize,
                HeightRequest = NoteSize,
                StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.Ellipse(),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                Content = _noteSurface,
            };
            circle.SetDynamicResource(BackgroundColorProperty, "Pill");
            _noteTime.SetDynamicResource(Label.TextColorProperty, "TextMuted");
            _note = new VerticalStackLayout
            {
                Spacing = 4,
                AutomationId = "VideoNote",
                Children =
                {
                    new Grid { WidthRequest = NoteSize + 10, HeightRequest = NoteSize + 10, Children = { circle, _noteRing, playMark } },
                    new HorizontalStackLayout { Spacing = 0, Children = { _noteTime, _noteDot } },
                },
            };
            _noteSurface.Ended += (_, _) => StopNote();

            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, e) => await OpenAsync(e);
            GestureRecognizers.Add(tap);
        }

        const double NoteSize = 220;
        readonly VerticalStackLayout _note;
        readonly VideoSurface _noteSurface = new();
        readonly RingProgress _noteRing = new() { Thickness = 3 };
        readonly Border _notePlayMark;
        readonly Label _notePlay = new()
        {
            Text = Themes.Icons.Play, FontFamily = "Icons", FontSize = 22,
            HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center,
        };
        readonly Label _noteTime = new() { FontSize = 12, Margin = new Thickness(6, 0), AutomationId = "VideoNoteTime" };
        IDispatcherTimer? _noteTicker;

        void OnMediaTaken(object owner)
        {
            if (owner != this && _noteSurface.IsPlaying)
                StopNote();
        }

        /// <summary>The play mark, the ring and the time follow the video; a screen reader hears the state.</summary>
        void ShowNote()
        {
            if (Item is not { File.IsVideoNote: true } item)
                return;
            var length = item.File.DurationSeconds ?? 0;
            var playing = _noteSurface.IsPlaying;
            var position = _noteSurface.Position;
            _notePlayMark.IsVisible = !playing;
            _noteDot.IsVisible = item.Unplayed;
            _noteRing.Progress = playing && length > 0 ? position.TotalSeconds / length : 0;
            _noteTime.Text = playing ? Formatting.Duration((int)position.TotalSeconds) : Formatting.Duration(length);
            var description = $"Видеосообщение, {Formatting.Duration(length)}" + (playing ? ", играет" : ", нажмите, чтобы посмотреть");
            if (SemanticProperties.GetDescription(this) != description)
                SemanticProperties.SetDescription(this, description);
        }

        /// <summary>Played with sound to the end, or stopped: it goes back to going round silently.</summary>
        void StopNote()
        {
            HaltNote();
            PreviewNote();
            ShowNote();
        }

        /// <summary>Still on its first frame, silent: off screen, in a reused row, or with the app in the background.</summary>
        void HaltNote()
        {
            if (_noteSurface.IsPlaying || _noteSurface.IsPreviewing)
                _noteSurface.Stop();
            _noteTicker?.Stop();
        }

        /// <summary>
        /// A video message on screen goes round without sound, as in Telegram, so the chat shows people rather than
        /// still pictures; a tap plays it with sound from the start.
        /// </summary>
        void PreviewNote()
        {
            if (Item is { File.IsVideoNote: true } && IsLoaded && _foreground && _noteSurface.Path is not null
                && !_noteSurface.IsPlaying && !_noteSurface.IsPreviewing)
                _noteSurface.Preview();
        }

        bool _foreground = true;
        Window? _window;

        void OnWindowStopped(object? sender, EventArgs e)
        {
            _foreground = false;
            if (_noteSurface.IsPreviewing)
                HaltNote();
        }

        void OnWindowResumed(object? sender, EventArgs e)
        {
            _foreground = true;
            PreviewNote();
        }

        /// <summary>Plays with sound from the start, or stops; the first time, the video is fetched and kept like any file.</summary>
        async Task ToggleNoteAsync(AttachmentItem item)
        {
            if (_noteSurface.IsPlaying)
            {
                StopNote();
                return;
            }
            if (_noteSurface.Path is null)
            {
                if (_fetching)
                    return;
                _fetching = true;
                try
                {
                    _noteTime.Text = "…";
                    _noteSurface.Path = item.LocalPath ?? await Cache.GetAsync(item.File);
                }
                catch (ApiException)
                {
                    _noteTime.Text = "Не загрузилось";
                    return;
                }
                finally
                {
                    _fetching = false;
                }
                if (Item != item)
                    return;
            }
            MediaFocus.Take(this);
            PlayedMedia.Mark(item.File.Id);
            _noteSurface.Play();
            if (_noteTicker is null)
            {
                _noteTicker = Dispatcher.CreateTimer();
                _noteTicker.Interval = TimeSpan.FromMilliseconds(100);
                _noteTicker.Tick += (_, _) => ShowNote();
            }
            _noteTicker.Start();
            ShowNote();
        }

        /// <summary>The first frame shows as soon as the video is here; it is fetched with the chat like a photo.</summary>
        async Task LoadNoteAsync(AttachmentItem item, CancellationToken cancel)
        {
            try
            {
                var path = await Cache.GetAsync(item.File);
                if (!cancel.IsCancellationRequested && _noteSurface.Path is null)
                {
                    _noteSurface.Path = path;
                    PreviewNote();
                }
            }
            catch (ApiException)
            {
                // A tap tries again.
            }
        }

        readonly Grid _voice;
        readonly Label _voiceIcon = new()
        {
            Text = Themes.Icons.Play, FontFamily = "Icons", FontSize = 20,
            HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center,
        };
        readonly WaveformView _voiceWave = new();
        readonly Label _voiceTime = new() { FontSize = 12, AutomationId = "VoiceTime" };
        readonly Border _voiceDot = UnplayedDot();
        readonly Border _noteDot = UnplayedDot();

        /// <summary>The accent dot by the length of someone else's voice or video message not yet played here, as in Telegram.</summary>
        static Border UnplayedDot()
        {
            var dot = new Border
            {
                WidthRequest = 7,
                HeightRequest = 7,
                StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.Ellipse(),
                VerticalOptions = LayoutOptions.Center,
                IsVisible = false,
                AutomationId = "Unplayed",
            };
            dot.SetDynamicResource(BackgroundColorProperty, "Accent");
            return dot;
        }

        static VoicePlayer Player => IPlatformApplication.Current!.Services.GetRequiredService<VoicePlayer>();

        /// <summary>What the player knows this voice message by: its id, or before it is sent, the recording itself.</summary>
        static string? VoiceKey(AttachmentItem? item) => item is null ? null : item.File.Id != Guid.Empty ? item.File.Id.ToString() : item.LocalPath;

        /// <summary>The play button and progress follow the player, which plays one message at a time.</summary>
        void ShowPlayback()
        {
            if (Item is not { File.IsVoice: true } item)
                return;
            var length = item.File.DurationSeconds ?? 0;
            var current = VoiceKey(item) is { } key && Player.Current == key;
            // A screen reader hears the state, not the ticking position.
            var description = $"Голосовое сообщение, {Formatting.Duration(length)}"
                + (!current ? ", нажмите, чтобы прослушать" : Player.IsPlaying ? ", играет" : ", на паузе");
            if (SemanticProperties.GetDescription(this) != description)
                SemanticProperties.SetDescription(this, description);
            if (!current)
            {
                _voiceIcon.Text = Themes.Icons.Play;
                _voiceWave.Progress = 0;
                _voiceTime.Text = Formatting.Duration(length);
                _voiceDot.IsVisible = item.Unplayed;
                return;
            }
            var position = Player.Position;
            _voiceIcon.Text = Player.IsPlaying ? Themes.Icons.Pause : Themes.Icons.Play;
            _voiceWave.Progress = length > 0 ? position.TotalSeconds / length : 0;
            _voiceTime.Text = Formatting.Duration((int)position.TotalSeconds);
            _voiceDot.IsVisible = item.Unplayed;
        }

        public AttachmentItem? Item
        {
            get => (AttachmentItem?)GetValue(ItemProperty);
            set => SetValue(ItemProperty, value);
        }

        static FileCache Cache => IPlatformApplication.Current!.Services.GetRequiredService<FileCache>();

        void Show(AttachmentItem? item)
        {
            // Rows are reused while scrolling: whatever was loading for the previous item no longer matters.
            _loading?.Cancel();
            _loading = null;
            _image.Source = null;
            HaltNote();
            _noteSurface.Path = null;
            if (item is null)
                return;

            if (item.File.IsVideoNote)
            {
                Content = _note;
                ShowNote();
                if (item.LocalPath is { } localVideo)
                {
                    _noteSurface.Path = localVideo;
                    PreviewNote();
                }
                else
                {
                    var loadingNote = _loading = new CancellationTokenSource();
                    _ = LoadNoteAsync(item, loadingNote.Token);
                }
                return;
            }

            if (item.File.IsVoice)
            {
                _voiceWave.Levels = WaveformView.Decode(item.File.Waveform);
                Content = _voice;
                ShowPlayback();
                return;
            }

            if (!item.File.IsImage)
            {
                _fileName.Text = item.File.Name;
                _fileSize.Text = SizeText(item.File.Size);
                Content = _file;
                SemanticProperties.SetDescription(this, $"Файл {item.File.Name}, {SizeText(item.File.Size)}");
                return;
            }

            var (width, height) = DisplaySize(item.File.Width, item.File.Height);
            if (item.FitWidth is { } fit)
            {
                // As wide as the bubble; the height follows the photo's proportions, cropped if it is very tall.
                height = item.File.Width is > 0 && item.File.Height is > 0
                    ? Math.Clamp(fit * item.File.Height.Value / item.File.Width.Value, MinSide, MaxHeight)
                    : fit;
                width = fit;
            }
            _photoShape.CornerRadius = item.FitWidth is null ? 12 : 0;
            _photo.WidthRequest = width;
            _photo.HeightRequest = height;
            _placeholder.Text = Themes.Icons.Image;
            Content = _photo;
            SemanticProperties.SetDescription(this, "Фото, нажмите, чтобы открыть");

            if (item.LocalPath is { } local)
            {
                _image.Source = ImageSource.FromFile(local);
                return;
            }
            var loading = _loading = new CancellationTokenSource();
            _ = LoadAsync(item, loading.Token);
        }

        async Task LoadAsync(AttachmentItem item, CancellationToken cancel)
        {
            try
            {
                var path = await Cache.GetAsync(item.File);
                if (!cancel.IsCancellationRequested)
                    _image.Source = ImageSource.FromFile(path);
            }
            catch (ApiException)
            {
                // Shown as a broken picture; a tap tries again.
                if (!cancel.IsCancellationRequested)
                    _placeholder.Text = Themes.Icons.ImageOff;
            }
        }

        /// <summary>A photo is opening or open: further taps, such as the rest of a double click, change nothing.</summary>
        static bool _opening;

        async Task OpenAsync(TappedEventArgs tap)
        {
            TapGuard.Mark();
            if (Item is { File.IsVoice: true } voice)
            {
                await PlayAsync(voice, WaveFraction(tap));
                return;
            }
            if (Item is { File.IsVideoNote: true } note)
            {
                await ToggleNoteAsync(note);
                return;
            }
            if (Item is not { } item || _opening || Shell.Current is not { } shell || shell.CurrentPage is Pages.PhotoPage)
                return;
            _opening = true;
            try
            {
                if (item.File.IsImage)
                {
                    var path = item.LocalPath ?? await Cache.GetAsync(item.File);
                    _image.Source ??= ImageSource.FromFile(path);
                    await shell.GoToAsync("photo", new ShellNavigationQueryParameters { ["path"] = path, ["name"] = item.File.Name });
                }
                else
                {
                    // A large file takes a while to arrive; the line says so rather than seeming to ignore the tap.
                    _fileSize.Text = "Загрузка…";
                    var path = item.LocalPath ?? await Cache.GetAsync(item.File);
                    _fileSize.Text = SizeText(item.File.Size);
                    // Opened by whatever the system has for the type.
                    await Launcher.Default.OpenAsync(new OpenFileRequest(item.File.Name, new ReadOnlyFile(path)));
                }
            }
            catch (ApiException)
            {
                if (item.File.IsImage)
                    _placeholder.Text = Themes.Icons.ImageOff;
                else
                    _fileSize.Text = "Не загрузилось · нажмите ещё раз";
            }
            finally
            {
                _opening = false;
            }
        }

        bool _fetching;

        /// <summary>
        /// Where along the waveform a tap landed, 0 to 1, as in Telegram: playing goes from there. Null for a tap
        /// anywhere else on the message, which plays or pauses. The band is a little taller than the bars, for a finger.
        /// </summary>
        double? WaveFraction(TappedEventArgs tap)
        {
            var width = _voiceWave.Width;
            if (width <= 0 || tap.GetPosition(_voiceWave) is not { } point)
                return null;
            const double Slack = 10;
            if (point.X < 0 || point.X > width || point.Y < -Slack || point.Y > _voiceWave.Height + Slack)
                return null;
            return point.X / width;
        }

        /// <summary>
        /// Plays, pauses or resumes; with <paramref name="at"/>, plays from that point instead. The first time, the
        /// recording is fetched and kept like any file.
        /// </summary>
        async Task PlayAsync(AttachmentItem item, double? at)
        {
            if (_fetching || VoiceKey(item) is not { } key)
                return;
            _fetching = true;
            try
            {
                string path;
                if (item.LocalPath is { } local)
                    path = local;
                else
                {
                    _voiceTime.Text = "…";
                    path = await Cache.GetAsync(item.File);
                }
                PlayedMedia.Mark(item.File.Id);
                if (at is { } fraction)
                    await Player.PlayAtAsync(key, path, fraction);
                else
                    await Player.ToggleAsync(key, path);
            }
            catch (ApiException)
            {
                _voiceTime.Text = "Не загрузилось";
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                // A damaged file, or no way to play sound right now.
                System.Diagnostics.Debug.WriteLine($"Voice message didn't play: {e}");
                _voiceTime.Text = "Не воспроизводится";
            }
            finally
            {
                _fetching = false;
            }
        }

        /// <summary>The picture's own proportions, fitted into the bubble; a square when they aren't known.</summary>
        public static (double Width, double Height) DisplaySize(int? pixelWidth, int? pixelHeight)
        {
            if (pixelWidth is not > 0 || pixelHeight is not > 0)
                return (220, 220);
            double ratio = (double)pixelHeight.Value / pixelWidth.Value;
            var width = Math.Min(MaxWidth, pixelWidth.Value);
            var height = width * ratio;
            if (height > MaxHeight)
            {
                height = MaxHeight;
                width = height / ratio;
            }
            return (Math.Max(width, MinSide), Math.Max(height, MinSide));
        }

        public static string SizeText(long bytes) => bytes switch
        {
            < 1024 => $"{bytes} Б",
            < 1024 * 1024 => $"{bytes / 1024.0:0} КБ",
            _ => $"{bytes / 1024.0 / 1024.0:0.#} МБ",
        };
    }

    static class ViewExtensions
    {
        public static T Column<T>(this T view, int column) where T : BindableObject
        {
            Grid.SetColumn(view, column);
            return view;
        }
    }
}
