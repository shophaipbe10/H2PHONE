using System.Text.Json;
using H2PHONE.Core.Models.WorkFlow;
using H2PHONE.Core.Services.Files;
using H2PHONE.Core.Services.WorkFlow;
using Xunit;

namespace H2PHONE.Core.Tests.Services.WorkFlow;

public sealed class LinkQuotaServiceTargetTests
{
    [Fact]
    public async Task UpdateTarget_changes_only_the_selected_date_run_type_and_link()
    {
        string directory = CreateTemporaryDirectory();
        try
        {
            await WriteProgressAsync(directory, "2026-09-08", "auto.json", "LINK-A", target: 70, completedCycles: 10);
            await WriteProgressAsync(directory, "2026-09-08", "no_reg.json", "LINK-A", target: 35, completedCycles: 5);
            await WriteProgressAsync(directory, "2026-09-07", "auto.json", "LINK-A", target: 50, completedCycles: 4);
            LinkQuotaService service = new(new AppStoragePathService(directory));

            LinkQuotaService.LinkStatistics updated = await service.UpdateTargetAsync(
                "2026-09-08",
                "reg",
                "LINK-A",
                90
            );

            Assert.Equal(90, updated.Target);
            Assert.Equal(80, updated.Remaining);
            Assert.Equal(90, (await service.GetDailyStatisticsAsync("2026-09-08", "all", "reg")).Links.Single().Target);
            Assert.Equal(35, (await service.GetDailyStatisticsAsync("2026-09-08", "all", "no_reg")).Links.Single().Target);
            Assert.Equal(50, (await service.GetDailyStatisticsAsync("2026-09-07", "all", "reg")).Links.Single().Target);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task UpdateTarget_allows_zero_and_clamps_remaining_to_zero()
    {
        string directory = CreateTemporaryDirectory();
        try
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            await WriteProgressAsync(directory, today, "auto.json", "LINK-A", target: 70, completedCycles: 12);
            LinkQuotaService service = new(new AppStoragePathService(directory));

            LinkQuotaService.LinkStatistics updated = await service.UpdateTargetAsync(today, "reg", "LINK-A", 0);

            Assert.Equal(0, updated.Target);
            Assert.Equal(12, updated.Completed);
            Assert.Equal(0, updated.Remaining);
            Assert.Null(await service.ReserveAsync(
                [new QuotaLinkItem { Url = "LINK-A", Target = 70 }],
                "sequential"
            ));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task UpdateTarget_rejects_negative_values_and_unknown_links()
    {
        string directory = CreateTemporaryDirectory();
        try
        {
            await WriteProgressAsync(directory, "2026-09-08", "auto.json", "LINK-A", target: 70, completedCycles: 0);
            LinkQuotaService service = new(new AppStoragePathService(directory));

            await Assert.ThrowsAsync<ArgumentException>(() =>
                service.UpdateTargetAsync("2026-09-08", "reg", "LINK-A", -1));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                service.UpdateTargetAsync("2026-09-08", "reg", "LINK-B", 20));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task Statistics_follow_the_latest_configured_link_order()
    {
        string directory = CreateTemporaryDirectory();
        try
        {
            string date = "2026-09-08";
            string progressDirectory = Path.Combine(directory, "LinkQuota", date);
            Directory.CreateDirectory(progressDirectory);
            await File.WriteAllTextAsync(
                Path.Combine(progressDirectory, "auto.json"),
                """
                {
                  "LINK-A": { "target": 10, "completedCycles": 0, "savedData": [] },
                  "LINK-B": { "target": 20, "completedCycles": 0, "savedData": [] }
                }
                """
            );
            LinkQuotaService service = new(new AppStoragePathService(directory));

            await service.ReserveAsync(
                [
                    new QuotaLinkItem { Url = "LINK-B", Target = 20 },
                    new QuotaLinkItem { Url = "LINK-A", Target = 10 }
                ],
                "sequential"
            );

            LinkQuotaService.DailyStatistics statistics = await service.GetDailyStatisticsAsync(date, "all", "reg");

            Assert.Equal(["LINK-B", "LINK-A"], statistics.Links.Select(link => link.Url));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static async Task WriteProgressAsync(
        string baseDirectory,
        string date,
        string fileName,
        string link,
        int target,
        int completedCycles
    )
    {
        string directory = Path.Combine(baseDirectory, "LinkQuota", date);
        Directory.CreateDirectory(directory);
        string json = JsonSerializer.Serialize(new Dictionary<string, object>
        {
            [link] = new
            {
                target,
                completedCycles,
                savedData = Array.Empty<object>()
            }
        });
        await File.WriteAllTextAsync(Path.Combine(directory, fileName), json);
    }

    private static string CreateTemporaryDirectory()
    {
        string path = Path.Combine(Path.GetTempPath(), $"h2phone-link-quota-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }
}
