namespace H2.Server.Android.Services.Files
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

        public string GetDevicePath(string deviceId, params string[] pathSegments) =>
            GetPath(["Devices", deviceId, .. pathSegments]);

        public string GetPath(params string[] pathSegments) =>
            Path.Combine([_baseDirectory, .. pathSegments]);

        public string GetUserProfilePath(params string[] pathSegments) =>
            Path.Combine([Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), .. pathSegments]);
    }
}
