using Mi_nU.Controls;
using Mi_nU.Controls.Kit;
using Mi_nU.Services;
using MinU.Contracts;

namespace Mi_nU.Pages
{
    /// <summary>The user's own profile: picture, name, and signing out.</summary>
    public class ProfilePage : ContentPage
    {
        readonly AuthService _auth;
        readonly ChatApi _api;
        readonly PushNotifications _push;
        readonly Avatar _avatar = new() { Size = 120, HorizontalOptions = LayoutOptions.Center, AutomationId = "ProfileAvatar" };
        readonly Label _userName = new() { HorizontalTextAlignment = TextAlignment.Center };
        readonly Entry _name = new() { AutomationId = "ProfileName", Placeholder = "Имя" };
        readonly Button _save = new() { Text = "Сохранить", AutomationId = "ProfileSave", IsEnabled = false };
        readonly Button _pick = new() { Text = "Выбрать фото", AutomationId = "ProfilePickPhoto" };
        readonly Button _remove = new() { Text = "Удалить фото", AutomationId = "ProfileRemovePhoto" };
        readonly ToastView _toast = new() { Margin = new Thickness(16, 0, 16, 16) };
        bool _busy;

        public ProfilePage(AuthService auth, ChatApi api, PushNotifications push)
        {
            _auth = auth;
            _api = api;
            _push = push;
            Title = "Профиль";

            _userName.Style = StyleOf("Caption");
            _pick.Style = _remove.Style = StyleOf("SecondaryButton");
            _remove.SetDynamicResource(Button.TextColorProperty, "DangerText");
            _name.MaxLength = Limits.DisplayNameMax;
            _name.TextChanged += (_, _) => _save.IsEnabled = CanSave();
            _name.Completed += async (_, _) => await SaveNameAsync();
            _save.Clicked += async (_, _) => await SaveNameAsync();
            _pick.Clicked += async (_, _) => await PickPhotoAsync();
            _remove.Clicked += async (_, _) => await RemovePhotoAsync();

            // "Выйти" is also what the tests and screen readers look for.
            var logout = new Button { Text = "Выйти", AutomationId = "ProfileLogout", Style = StyleOf("SecondaryButton") };
            logout.SetDynamicResource(Button.TextColorProperty, "DangerText");
            logout.Clicked += async (_, _) => await LogoutAsync();

            var nameField = new Border { Style = StyleOf("Field"), Content = _name };
            var page = new ScrollView
            {
                Content = new VerticalStackLayout
                {
                    Padding = new Thickness(16, 24),
                    Spacing = 16,
                    MaximumWidthRequest = 480,
                    Children =
                    {
                        _avatar,
                        _userName,
                        new HorizontalStackLayout { Spacing = 12, HorizontalOptions = LayoutOptions.Center, Children = { _pick, _remove } },
                        new Label { Text = "Имя", Style = StyleOf("FieldLabel") },
                        new Grid
                        {
                            ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)],
                            ColumnSpacing = 8,
                            Children = { nameField, _save.Column(1) },
                        },
                        new BoxView { HeightRequest = 8, Color = Colors.Transparent },
                        logout,
                    },
                },
            };
            // What went wrong shows over the bottom of the page for a few seconds.
            Content = new Grid { Children = { page, _toast } };
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            _auth.ProfileChanged += Show;
            Show();
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            _auth.ProfileChanged -= Show;
        }

        void Show()
        {
            if (_auth.Session?.User is not { } me)
                return;
            _avatar.Name = me.DisplayName;
            _avatar.Seed = me.DisplayName;
            _avatar.PictureId = me.AvatarId;
            _userName.Text = "@" + me.UserName;
            // A name being typed stays.
            if (!_name.IsFocused)
                _name.Text = me.DisplayName;
            _remove.IsVisible = me.AvatarId is not null;
            _save.IsEnabled = CanSave();
        }

        bool CanSave()
        {
            var name = _name.Text?.Trim() ?? "";
            return !_busy && name.Length is > 0 and <= Limits.DisplayNameMax && name != _auth.Session?.User.DisplayName;
        }

        async Task SaveNameAsync()
        {
            if (!CanSave())
                return;
            await RunAsync(async () => await _auth.UpdateProfileAsync(await _api.UpdateProfileAsync(_name.Text!.Trim())));
            _name.Unfocus();
            Show();
        }

        /// <summary>It is shown to everyone the user meets, so it goes small and without its metadata.</summary>
        async Task PickPhotoAsync()
        {
            var (picture, error) = await PicturePicker.PickAsync("Фото профиля");
            if (error is not null)
                ShowError(error);
            if (picture is null)
                return;
            await RunAsync(async () => await _auth.UpdateProfileAsync(
                await _api.SetAvatarAsync(picture.Bytes, picture.ContentType, picture.Width, picture.Height)));
        }

        async Task RemovePhotoAsync()
        {
            if (!await Kit.ConfirmAsync("Удалить фото?", "Вместо него снова будут инициалы.", "Удалить"))
                return;
            await RunAsync(async () => await _auth.UpdateProfileAsync(await _api.RemoveAvatarAsync()));
        }

        async Task LogoutAsync()
        {
            if (!await Kit.ConfirmAsync("Выйти из аккаунта?", "На этом устройстве перестанут приходить сообщения и звонки, пока вы не войдёте снова.", "Выйти"))
                return;
            // While still signed in: the server must know whose notifications to stop.
            await _push.UnregisterAsync();
            // AppShell returns to the sign-in screen when the session ends.
            await _auth.LogoutAsync();
        }

        async Task RunAsync(Func<Task> action)
        {
            _busy = true;
            _pick.IsEnabled = _remove.IsEnabled = _save.IsEnabled = false;
            try
            {
                await action();
                _toast.Hide();
            }
            catch (ApiException error)
            {
                ShowError(error.Message);
            }
            finally
            {
                _busy = false;
                _pick.IsEnabled = _remove.IsEnabled = true;
                Show();
            }
        }

        void ShowError(string message)
        {
            _toast.Show(message);
        }

        static Style StyleOf(string key) =>
            Application.Current!.Resources.TryGetValue(key, out var style) ? (Style)style : throw new KeyNotFoundException(key);
    }
}
