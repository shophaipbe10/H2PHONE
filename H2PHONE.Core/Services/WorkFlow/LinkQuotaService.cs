using H2PHONE.Core.Models.WorkFlow;
using System.Text.Json;

namespace H2PHONE.Core.Services.WorkFlow
{
    public sealed class LinkQuotaService
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };
        private readonly SemaphoreSlim _lock = new(1, 1);
        private readonly Dictionary<string, Reservation> _reservations = new();
        private readonly string _directoryPath = Path.Combine(AppContext.BaseDirectory, "LinkQuota");

        public async Task<Reservation?> ReserveAsync(IReadOnlyCollection<QuotaLinkItem> configuredLinks, string mode)
        {
            await _lock.WaitAsync();
            try
            {
                string date = DateTime.Now.ToString("yyyy-MM-dd");
                LinkProgressFile progress = await ReadAsync(date);
                List<(string Url, int Remaining, int NextSequence)> available = new();

                foreach (QuotaLinkItem configured in configuredLinks)
                {
                    string url = configured.Url?.Trim() ?? string.Empty;
                    if (string.IsNullOrWhiteSpace(url) || configured.Target <= 0) continue;
                    if (!progress.TryGetValue(url, out LinkProgress? link))
                    {
                        link = new LinkProgress();
                        progress[url] = link;
                    }
                    link.Target = configured.Target;
                    int reserved = _reservations.Values.Count(item => item.Date == date && item.Url.Equals(url, StringComparison.OrdinalIgnoreCase));
                    int remaining = link.Target - link.SavedData.Count - reserved;
                    if (remaining > 0) available.Add((url, remaining, link.SavedData.Count + reserved + 1));
                }

                await WriteAsync(date, progress);
                int totalRemaining = available.Sum(item => item.Remaining);
                if (totalRemaining <= 0) return null;

                (string Url, int Remaining, int NextSequence) selected = available[0];
                if (!mode.Equals("sequential", StringComparison.OrdinalIgnoreCase))
                {
                    int pick = Random.Shared.Next(totalRemaining);
                    foreach ((string url, int remaining, int nextSequence) in available)
                    {
                        if (pick < remaining) { selected = (url, remaining, nextSequence); break; }
                        pick -= remaining;
                    }
                }

                Reservation reservation = new(Guid.NewGuid().ToString("N"), date, selected.Url, selected.NextSequence);
                _reservations[reservation.Token] = reservation;
                return reservation;
            }
            finally { _lock.Release(); }
        }

        public async Task CommitAsync(string token, string data, string deviceId)
        {
            await _lock.WaitAsync();
            try
            {
                if (!_reservations.Remove(token, out Reservation? reservation))
                    throw new Exception("Không tìm thấy lượt giữ quota cho thiết bị");
                LinkProgressFile progress = await ReadAsync(reservation.Date);
                if (progress.Values.SelectMany(link => link.SavedData).Any(item => item.Data.Equals(data, StringComparison.OrdinalIgnoreCase)))
                    throw new Exception($"Dữ liệu đã tồn tại trong file tiến độ: {data}");
                if (!progress.TryGetValue(reservation.Url, out LinkProgress? link))
                    throw new Exception($"Không tìm thấy link trong file tiến độ: {reservation.Url}");

                link.SavedData.Add(new SavedDataRecord { Data = data, DeviceId = deviceId, CreatedAt = DateTimeOffset.Now });
                await WriteAsync(reservation.Date, progress);
            }
            finally { _lock.Release(); }
        }

        public async Task ReleaseAsync(string? token)
        {
            if (string.IsNullOrWhiteSpace(token)) return;
            await _lock.WaitAsync();
            try { _reservations.Remove(token); }
            finally { _lock.Release(); }
        }

        private async Task<LinkProgressFile> ReadAsync(string date)
        {
            string filePath = GetFilePath(date);
            if (!File.Exists(filePath)) return new LinkProgressFile();
            await using FileStream stream = File.OpenRead(filePath);
            return await JsonSerializer.DeserializeAsync<LinkProgressFile>(stream, JsonOptions) ?? new LinkProgressFile();
        }

        private async Task WriteAsync(string date, LinkProgressFile progress)
        {
            Directory.CreateDirectory(_directoryPath);
            string filePath = GetFilePath(date);
            string temporaryPath = filePath + ".tmp";
            await using (FileStream stream = File.Create(temporaryPath))
                await JsonSerializer.SerializeAsync(stream, progress, JsonOptions);
            File.Move(temporaryPath, filePath, true);
        }

        private string GetFilePath(string date) => Path.Combine(_directoryPath, $"{date}.json");
        public sealed record Reservation(string Token, string Date, string Url, int Sequence);
        private sealed class LinkProgressFile : Dictionary<string, LinkProgress> { }
        private sealed class LinkProgress { public int Target { get; set; } public List<SavedDataRecord> SavedData { get; set; } = new(); }
        private sealed class SavedDataRecord { public string Data { get; set; } = string.Empty; public string DeviceId { get; set; } = string.Empty; public DateTimeOffset CreatedAt { get; set; } }
    }
}
