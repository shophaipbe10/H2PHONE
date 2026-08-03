namespace H2PHONE.Core.Services.Files
{
    public class AppStoragePathService
    {
        public static AppStoragePathService Default { get; } = new();

        private readonly string _baseDirectory;

        public AppStoragePathService()
            : this(AppContext.BaseDirectory)
        {
        }

        public AppStoragePathService(string baseDirectory)
        {
            _baseDirectory = string.IsNullOrWhiteSpace(baseDirectory)
                ? AppContext.BaseDirectory
                : baseDirectory;
        }

        public string GetDirectoryPath(string directoryName) =>
            GetPath(directoryName);

        public string GetPath(params string[] pathSegments) =>
            Path.Combine(new[] { _baseDirectory }.Concat(pathSegments).ToArray());

        public string GetUserProfilePath(params string[] pathSegments) =>
            Path.Combine(
                new[] { Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) }
                    .Concat(pathSegments)
                    .ToArray()
            );
    }
}
