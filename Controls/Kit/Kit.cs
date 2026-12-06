using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Views;
using Microsoft.Maui.Controls.Shapes;
using MinU.Contracts;

namespace Mi_nU.Controls.Kit
{
    /// <summary>A choice in a <see cref="Kit.SheetAsync"/>: what it returns, what it says, its icon, and how it looks.</summary>
    public sealed record SheetItem(string Key, string Text, string? Icon = null, bool Destructive = false, bool Checked = false);

    /// <summary>
    /// The app's own dialogs, drawn in its own style instead of the system's: a sheet of choices, a question to confirm,
    /// a notice, and a chat to pick. On a phone a sheet rises from the bottom; in a wide window it is a card in the middle.
    /// Each returns once the user chose, or tapped beside it, or pressed Escape.
    /// </summary>
    public static class Kit
    {
        /// <summary>The prefix of a <see cref="SheetAsync"/> result that is a reaction rather than an item.</summary>
        public const string ReactionKey = "reaction:";

        /// <summary>
        /// A list of choices, optionally under a row of reactions; the chosen item's <see cref="SheetItem.Key"/>,
        /// <see cref="ReactionKey"/> and an emoji for a reaction, or null when dismissed.
        /// </summary>
        public static async Task<string?> SheetAsync(string? title, IReadOnlyList<SheetItem> items,
            IReadOnlyList<string>? reactions = null, string? myReaction = null)
        {
            var sheet = new SheetPopup(title, items, reactions, myReaction);
            var result = await ShowAsync(sheet, asSheet: true);
            return result;
        }

        /// <summary>Asks to confirm; true only when <paramref name="confirm"/> was pressed.</summary>
        public static async Task<bool> ConfirmAsync(string title, string message, string confirm, bool destructive = true, string cancel = "Отмена") =>
            await ShowAsync(new ConfirmPopup(title, message, confirm, destructive, cancel), asSheet: false);

        /// <summary>Tells something that needs no choice.</summary>
        public static Task AlertAsync(string title, string message) =>
            ShowAsync(new ConfirmPopup(title, message, "Понятно", destructive: false, cancel: null), asSheet: false);

        /// <summary>One of the chats, found by name; null when dismissed.</summary>
        public static Task<ChatDto?> PickChatAsync(string title, IReadOnlyList<ChatDto> chats, Guid viewer) =>
            ShowAsync(new ChatPickerPopup(title, chats, viewer), asSheet: true);

        /// <summary>Whether the window is wide enough for dialogs to stand in the middle rather than rise from the bottom.</summary>
        static bool Wide => (Application.Current?.Windows.FirstOrDefault()?.Width ?? 0) >= 600;

        static async Task<T?> ShowAsync<T>(Popup<T> popup, bool asSheet)
        {
            // Over whatever is on top, a page shown modally (a call, say) included.
            var root = Shell.Current?.CurrentPage ?? Application.Current?.Windows.FirstOrDefault()?.Page;
            var page = root?.Navigation.ModalStack.LastOrDefault() ?? root;
            if (page is null)
                return default;

            var bottom = asSheet && !Wide;
            popup.HorizontalOptions = bottom ? LayoutOptions.Fill : LayoutOptions.Center;
            popup.VerticalOptions = bottom ? LayoutOptions.End : LayoutOptions.Center;
            popup.Margin = bottom ? new Thickness(0) : new Thickness(16);
            if (!bottom)
                popup.WidthRequest = asSheet ? 380 : 360;
            popup.Padding = 0;
            popup.SetDynamicResource(VisualElement.BackgroundColorProperty, "Surface");
            var options = new PopupOptions
            {
                PageOverlayColor = Color.FromArgb("#73000000"),
                Shape = new RoundRectangle { CornerRadius = bottom ? new CornerRadius(20, 20, 0, 0) : new CornerRadius(20), StrokeThickness = 0 },
                Shadow = null,
                CanBeDismissedByTappingOutsideOfPopup = true,
            };
            var result = await page.ShowPopupAsync<T>(popup, options);
            return result.WasDismissedByTappingOutsideOfPopup ? default : result.Result;
        }

        internal static Label Text(string text, double size = 16, string font = "Inter", string color = "Text") =>
            Colored(new Label { Text = text, FontSize = size, FontFamily = font, VerticalTextAlignment = TextAlignment.Center }, color);

        internal static Label Icon(string glyph, string color = "TextMuted") =>
            Colored(new Label
            {
                Text = glyph, FontFamily = "Icons", FontSize = 20, WidthRequest = 24,
                HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center,
            }, color);

        static Label Colored(Label label, string color)
        {
            label.SetDynamicResource(Label.TextColorProperty, color);
            return label;
        }

        /// <summary>A whole row that answers a tap, with the hover and press shades of the app's lists.</summary>
        internal static Grid TapRow(View content, Action tapped, string automationId, string description)
        {
            var row = new Grid { Padding = new Thickness(20, 0), MinimumHeightRequest = 52, Children = { content } };
            row.AutomationId = automationId;
            SemanticProperties.SetDescription(row, description);
            row.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(tapped) });
            var pointer = new PointerGestureRecognizer();
            pointer.PointerEntered += (_, _) => row.SetDynamicResource(VisualElement.BackgroundColorProperty, "SurfaceMuted");
            pointer.PointerExited += (_, _) => row.BackgroundColor = Colors.Transparent;
            row.GestureRecognizers.Add(pointer);
            return row;
        }
    }

    /// <summary>
    /// A popup of the kit, closed once: a double click, or a tap while it is already closing, changes nothing.
    /// </summary>
    abstract class KitPopup<T> : Popup<T>
    {
        bool _finished;

        protected async Task FinishAsync(T result)
        {
            if (_finished)
                return;
            _finished = true;
            await CloseAsync(result);
        }
    }

    /// <summary>The choices of <see cref="Kit.SheetAsync"/>.</summary>
    sealed class SheetPopup : KitPopup<string?>
    {
        public SheetPopup(string? title, IReadOnlyList<SheetItem> items, IReadOnlyList<string>? reactions, string? myReaction)
        {
            var stack = new VerticalStackLayout { Padding = new Thickness(0, 8, 0, 8) };
            // A handle at the top, as sheets on phones have.
            var handle = new BoxView { WidthRequest = 36, HeightRequest = 4, CornerRadius = 2, HorizontalOptions = LayoutOptions.Center, Margin = new Thickness(0, 0, 0, 8) };
            handle.SetDynamicResource(BoxView.ColorProperty, "Line");
            stack.Children.Add(handle);

            if (title is not null)
            {
                var heading = Kit.Text(title, 13, "InterSemiBold", "TextMuted");
                heading.Margin = new Thickness(20, 4, 20, 8);
                stack.Children.Add(heading);
            }

            if (reactions is { Count: > 0 })
            {
                var row = new HorizontalStackLayout { Spacing = 6, HorizontalOptions = LayoutOptions.Center, Margin = new Thickness(12, 4, 12, 8) };
                for (var i = 0; i < reactions.Count; i++)
                {
                    var emoji = reactions[i];
                    var mine = emoji == myReaction;
                    var button = new Button
                    {
                        Text = emoji, FontSize = 24, WidthRequest = 48, HeightRequest = 48, CornerRadius = 24, Padding = 0,
                        BorderWidth = mine ? 2 : 0, AutomationId = $"SheetReaction{i}",
                    };
                    button.SetDynamicResource(Button.BackgroundColorProperty, mine ? "AccentSoft" : "Pill");
                    button.SetDynamicResource(Button.BorderColorProperty, "Accent");
                    SemanticProperties.SetDescription(button, mine ? $"Убрать реакцию {emoji}" : $"Реакция {emoji}");
                    button.Clicked += async (_, _) => await FinishAsync(Kit.ReactionKey + emoji);
                    row.Children.Add(button);
                }
                stack.Children.Add(row);
                stack.Children.Add(Divider());
            }

            foreach (var item in items)
            {
                var color = item.Destructive ? "DangerText" : "Text";
                var line = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = 16 };
                if (item.Icon is { } icon)
                    line.Add(Kit.Icon(icon, item.Destructive ? "DangerText" : "TextMuted"), 0);
                line.Add(Kit.Text(item.Text, 16, "InterMedium", color), 1);
                if (item.Checked)
                    line.Add(Kit.Icon(Themes.Icons.Check, "AccentText"), 2);
                stack.Children.Add(Kit.TapRow(line, async () => await FinishAsync(item.Key), $"Sheet_{item.Key}",
                    item.Checked ? $"{item.Text}, выбрано" : item.Text));
            }

            stack.Children.Add(Divider());
            var cancel = Kit.Text("Отмена", 16, "InterMedium", "TextMuted");
            cancel.HorizontalOptions = LayoutOptions.Center;
            stack.Children.Add(Kit.TapRow(cancel, async () => await FinishAsync(null), "SheetCancel", "Отмена"));
            Content = new ScrollView { Content = stack, MaximumHeightRequest = 560 };
        }

        static BoxView Divider()
        {
            var line = new BoxView { HeightRequest = 1, Margin = new Thickness(0, 4) };
            line.SetDynamicResource(BoxView.ColorProperty, "Line");
            return line;
        }
    }

    /// <summary>A question with an answer to confirm, or with <c>cancel</c> null a notice to acknowledge.</summary>
    sealed class ConfirmPopup : KitPopup<bool>
    {
        public ConfirmPopup(string title, string message, string confirm, bool destructive, string? cancel)
        {
            var heading = Kit.Text(title, 18, "InterSemiBold");
            heading.LineBreakMode = LineBreakMode.WordWrap;
            var body = Kit.Text(message, 15, "Inter", "TextMuted");
            body.LineBreakMode = LineBreakMode.WordWrap;
            body.LineHeight = 1.3;

            var accept = new Button { Text = confirm, AutomationId = "DialogConfirm", Padding = new Thickness(18, 0), MinimumWidthRequest = 96 };
            if (destructive)
                accept.SetDynamicResource(Button.BackgroundColorProperty, "Danger");
            accept.Clicked += async (_, _) => await FinishAsync(true);
            var buttons = new HorizontalStackLayout { Spacing = 8, HorizontalOptions = LayoutOptions.End, Margin = new Thickness(0, 12, 0, 0) };
            if (cancel is not null)
            {
                var back = new Button { Text = cancel, AutomationId = "DialogCancel", Padding = new Thickness(18, 0) };
                back.Style = Application.Current?.Resources.TryGetValue("GhostButton", out var ghost) == true ? (Style)ghost : null;
                back.Clicked += async (_, _) => await FinishAsync(false);
                buttons.Children.Add(back);
            }
            buttons.Children.Add(accept);
            Content = new VerticalStackLayout { Padding = new Thickness(24, 22, 20, 18), Spacing = 8, Children = { heading, body, buttons } };
        }
    }

    /// <summary>The user's chats, with a search over their names, for <see cref="Kit.PickChatAsync"/>.</summary>
    sealed class ChatPickerPopup : KitPopup<ChatDto?>
    {
        public ChatPickerPopup(string title, IReadOnlyList<ChatDto> chats, Guid viewer)
        {
            var rows = chats.Select(chat => new ChatRow(chat, viewer)).ToList();
            var list = new VerticalStackLayout();
            void Fill(string query)
            {
                list.Children.Clear();
                foreach (var row in rows.Where(row => query.Length == 0 || row.Title.Contains(query, StringComparison.CurrentCultureIgnoreCase)))
                {
                    var line = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = 12, Padding = new Thickness(0, 8) };
                    line.Add(new Avatar { Name = row.Title, Seed = row.Seed, PictureId = row.PictureId, Size = 40 }, 0);
                    line.Add(Kit.Text(row.Title, 16, "InterMedium"), 1);
                    list.Children.Add(Kit.TapRow(line, async () => await FinishAsync(row.Chat), "ChatPickItem", row.Title));
                }
                if (list.Children.Count == 0)
                    list.Children.Add(new EmptyState
                    {
                        Icon = Themes.Icons.SearchX,
                        Title = "Ничего не найдено",
                        Hint = query.Length > 0 ? "Такого чата нет. Проверьте название" : "Чатов пока нет",
                    });
            }

            var heading = Kit.Text(title, 17, "InterSemiBold");
            heading.Margin = new Thickness(20, 16, 20, 8);
            var search = new Entry { Placeholder = "Поиск", AutomationId = "ChatPickSearch", IsSpellCheckEnabled = false };
            search.TextChanged += (_, e) => Fill(e.NewTextValue?.Trim() ?? "");
            var field = new Border { Content = search, Margin = new Thickness(16, 0, 16, 8) };
            if (Application.Current?.Resources.TryGetValue("FilledField", out var style) == true)
                field.Style = (Style)style;
            Fill("");
            Content = new VerticalStackLayout
            {
                Children = { heading, field, new ScrollView { Content = list, MaximumHeightRequest = 420 } },
                Padding = new Thickness(0, 0, 0, 12),
            };
        }
    }
}
