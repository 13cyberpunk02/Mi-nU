namespace Mi_nU.Services
{
    /// <summary>
    /// Which voice and video messages from others have been played on this device, so new ones carry an "unplayed" dot
    /// until they are. Kept as a list of file ids in the app's folder. Messages sent before this was first used count
    /// as played: an old history doesn't light up with dots.
    /// </summary>
    public static class PlayedMedia
    {
        const string SinceKey = "played_media_since";
        /// <summary>Enough for months of messages; the oldest ids go once the list outgrows it.</summary>
        const int Keep = 5000;

        static HashSet<Guid>? _played;
        static readonly List<Guid> Order = [];

        static string FilePath => Path.Combine(FileSystem.AppDataDirectory, "played-media.txt");

        /// <summary>When the device started keeping the list; older messages are taken as played.</summary>
        public static DateTimeOffset Since
        {
            get
            {
                var stored = Preferences.Default.Get(SinceKey, 0L);
                if (stored == 0)
                {
                    stored = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    Preferences.Default.Set(SinceKey, stored);
                }
                return DateTimeOffset.FromUnixTimeMilliseconds(stored);
            }
        }

        public static bool Has(Guid file) => Load().Contains(file);

        public static void Mark(Guid file)
        {
            if (file == Guid.Empty || !Load().Add(file))
                return;
            Order.Add(file);
            try
            {
                if (Order.Count > Keep * 2)
                {
                    // Rewritten now and then without the oldest half, rather than grown forever.
                    Order.RemoveRange(0, Order.Count - Keep);
                    _played = [.. Order];
                    File.WriteAllLines(FilePath, Order.Select(id => id.ToString("N")));
                }
                else
                    File.AppendAllText(FilePath, file.ToString("N") + Environment.NewLine);
            }
            catch (IOException)
            {
                // Remembered for this run; the dot may come back after a restart.
            }
        }

        static HashSet<Guid> Load()
        {
            if (_played is not null)
                return _played;
            _played = [];
            try
            {
                if (File.Exists(FilePath))
                    foreach (var line in File.ReadLines(FilePath))
                        if (Guid.TryParse(line, out var id) && _played.Add(id))
                            Order.Add(id);
            }
            catch (IOException)
            {
                // Unreadable: everything since then shows as unplayed, which is the lesser harm.
            }
            return _played;
        }
    }
}
