using System.Text.Json;
using H2PHONE.Core.Models.ProviderConfig;
using H2PHONE.Core.Services.Files;
using H2PHONE.Core.Services.WorkFlow;

string root = Path.Combine(Path.GetTempPath(), "h2phone-login-rotation-" + Guid.NewGuid());
const string sourceDate = "2020-01-16";
const string link = "link-a";
string directory = Path.Combine(root, "LinkQuota", sourceDate);
Directory.CreateDirectory(directory);
try
{
    string[] oldAccounts = Enumerable.Range(1, 10).Select(i => $"old{i}@test.com").ToArray();
    string[] freshAccounts = Enumerable.Range(1, 10).Select(i => $"new{i}@test.com").ToArray();
    var login = new Dictionary<string, object>
    {
        [link] = new
        {
            target = 10, tag = "", accountType = "gmail", preparedRuns = 1,
            accounts = oldAccounts.Select(account => new
            {
                account, password = "pass", createdAt = DateTimeOffset.Now,
                completedAt = (DateTimeOffset?)DateTimeOffset.Now
            }).ToArray()
        }
    };
    await File.WriteAllTextAsync(Path.Combine(directory, "login.json"), JsonSerializer.Serialize(login));
    var source = new Dictionary<string, object>
    {
        [link] = new
        {
            target = 20,
            savedData = oldAccounts.Concat(freshAccounts).Select(account => new
            {
                account, password = "source-pass", createdAt = DateTimeOffset.Now
            }).ToArray()
        }
    };
    await File.WriteAllTextAsync(Path.Combine(directory, "auto.json"), JsonSerializer.Serialize(source));
    var service = new LinkQuotaService(new AppStoragePathService(root));
    var config = new CodeSetConfig { Codes = [new CodeSetItem { Value = link, Quota = 10 }] };
    var first = await service.PrepareLoginStatisticsAsync(sourceDate, config);
    var selected = first.Links.Single().SavedData;
    Check(selected.Count == 10, "Expected ten accounts after rotation");
    Check(selected.Count(item => item.Password == "pass") == 5, "Expected five accounts retained from AUTO LOGIN");
    Check(selected.Count(item => item.Password == "source-pass") == 5, "Expected five accounts drawn from statistics");
    Check(selected.All(item => item.LoginStatus == "pending"), "Expected rotated accounts to be pending");
    await service.FinishLoginAsync(sourceDate, link, selected[0].Account, true);
    var restartedService = new LinkQuotaService(new AppStoragePathService(root));
    var second = await restartedService.PrepareLoginStatisticsAsync(sourceDate, config);
    Check(second.Links.Single().SavedData.Select(item => item.Account).ToHashSet().SetEquals(
        selected.Select(item => item.Account)), "Expected no second rotation on the same day");
    Check(second.Links.Single().SavedData.Count(item => item.LoginStatus == "completed") == 1,
        "Expected completed status to survive a second run");
    const string emptyLoginDate = "2020-01-17";
    string emptyLoginDirectory = Path.Combine(root, "LinkQuota", emptyLoginDate);
    Directory.CreateDirectory(emptyLoginDirectory);
    await File.WriteAllTextAsync(Path.Combine(emptyLoginDirectory, "auto.json"), JsonSerializer.Serialize(source));
    var initial = await service.PrepareLoginStatisticsAsync(emptyLoginDate, config);
    Check(initial.Links.Single().SavedData.Count == 10, "Expected normal initial selection without AUTO LOGIN data");
    Check(initial.Links.Single().SavedData.All(item => item.LoginStatus == "pending"),
        "Expected initial accounts to be pending");
    Console.WriteLine("PASS: next-day rotation keeps half and selects half, then stays stable");
}
finally
{
    Directory.Delete(root, recursive: true);
}

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}
