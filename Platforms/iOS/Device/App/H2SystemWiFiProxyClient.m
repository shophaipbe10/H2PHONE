#import "H2SystemWiFiProxyClient.h"
#import "H2ProxyHelperProtocol.h"
#import "H2Logger.h"
#import <spawn.h>
#import <sys/wait.h>
#import <unistd.h>

static NSString * const ProxyHelperServiceName = @"com.h2phone.proxy-helper";

// Tìm helper theo từng loại jailbreak (rootless, RootHide với thư mục .jbroot-* ngẫu nhiên).
static NSArray<NSString *> *HelperCandidatePaths(void) {
    NSMutableArray *paths = [NSMutableArray arrayWithObjects:@"/var/jb/usr/libexec/H2ProxyHelper", @"/usr/libexec/H2ProxyHelper", @"/basebin/H2ProxyHelper", nil];
    NSString *bundleRoot = @"/var/containers/Bundle/Application";
    for (NSString *name in [NSFileManager.defaultManager contentsOfDirectoryAtPath:bundleRoot error:nil]) {
        if (![name hasPrefix:@".jbroot-"]) continue;
        [paths addObject:[NSString stringWithFormat:@"%@/%@/usr/libexec/H2ProxyHelper", bundleRoot, name]];
        [paths addObject:[NSString stringWithFormat:@"%@/%@/basebin/H2ProxyHelper", bundleRoot, name]];
    }
    return paths;
}

static NSString *CLIDiagnostic = nil;
static NSMutableArray<NSString *> *LogLines = nil;
static BOOL PreferXPC = NO;

static void LogAppend(NSString *format, ...) NS_FORMAT_FUNCTION(1, 2);
static void LogAppend(NSString *format, ...) {
    va_list args; va_start(args, format);
    NSString *line = [[NSString alloc] initWithFormat:format arguments:args];
    va_end(args);
    @synchronized (NSNull.null) {
        if (!LogLines) LogLines = [NSMutableArray array];
        [LogLines addObject:line];
    }
    LogLevel level = ([line localizedCaseInsensitiveContainsString:@"lỗi"] ||
                        [line localizedCaseInsensitiveContainsString:@"thất bại"] ||
                        [line localizedCaseInsensitiveContainsString:@"invalidated"] ||
                        [line localizedCaseInsensitiveContainsString:@"interrupted"])
        ? LogLevelError : LogLevelInfo;
    [H2Logger log:line type:LogTypeProxy level:level];
}
static void LogReset(void) { @synchronized (NSNull.null) { LogLines = [NSMutableArray array]; } }
static void SetDiag(NSString *text) { CLIDiagnostic = text; LogAppend(@"CLI: %@", text); }

// Tách vết chẩn đoán của helper khỏi message, ghi từng dòng vào log và trả về message sạch.
static NSString *ExtractHelperLog(NSString *text) {
    NSRange marker = [text rangeOfString:HelperLogMarker];
    if (marker.location == NSNotFound) return text;
    NSString *trace = [text substringFromIndex:NSMaxRange(marker)];
    for (NSString *line in [trace componentsSeparatedByString:@"\n"]) if (line.length) LogAppend(@"%@", line);
    return [text substringToIndex:marker.location];
}

// Chạy helper setuid-root trực tiếp. Trả về YES nếu đã chạy được với quyền root,
// khi đó success/message là kết quả thật; NO nghĩa là cần chuyển sang XPC.
static BOOL RunHelperCommandLine(NSArray<NSString *> *arguments, NSString *stdinText, BOOL *success, NSString **message) {
    SetDiag(@"không tìm thấy file H2ProxyHelper");
    for (NSString *path in HelperCandidatePaths()) {
        if (access(path.fileSystemRepresentation, X_OK) != 0) continue;
        SetDiag([NSString stringWithFormat:@"không chạy được %@", path]);
        int pipeFDs[2], inputFDs[2];
        if (pipe(pipeFDs) != 0) continue;
        if (pipe(inputFDs) != 0) { close(pipeFDs[0]); close(pipeFDs[1]); continue; }
        posix_spawn_file_actions_t actions;
        posix_spawn_file_actions_init(&actions);
        posix_spawn_file_actions_adddup2(&actions, inputFDs[0], STDIN_FILENO);
        posix_spawn_file_actions_adddup2(&actions, pipeFDs[1], STDOUT_FILENO);
        posix_spawn_file_actions_adddup2(&actions, pipeFDs[1], STDERR_FILENO);
        posix_spawn_file_actions_addclose(&actions, pipeFDs[0]);
        posix_spawn_file_actions_addclose(&actions, inputFDs[1]);
        NSMutableArray<NSString *> *argv = [NSMutableArray arrayWithObject:path];
        [argv addObjectsFromArray:arguments];
        char **cArgv = calloc(argv.count + 1, sizeof(char *));
        for (NSUInteger i = 0; i < argv.count; i++) cArgv[i] = (char *)argv[i].fileSystemRepresentation;
        pid_t pid = 0;
        // Môi trường sạch: tránh DYLD_*/biến của app làm helper setuid bị abort khi nạp thư viện.
        char *cleanEnv[] = { "PATH=/usr/bin:/bin:/usr/sbin:/sbin", "HOME=/var/root", NULL };
        int spawnResult = posix_spawn(&pid, path.fileSystemRepresentation, &actions, NULL, cArgv, cleanEnv);
        free(cArgv);
        posix_spawn_file_actions_destroy(&actions);
        close(pipeFDs[1]);
        close(inputFDs[0]);
        if (spawnResult != 0) {
            close(pipeFDs[0]); close(inputFDs[1]);
            SetDiag([NSString stringWithFormat:@"spawn %@ lỗi %d", path, spawnResult]);
            continue;
        }
        if (stdinText.length) {
            NSData *input = [stdinText dataUsingEncoding:NSUTF8StringEncoding];
            signal(SIGPIPE, SIG_IGN);
            write(inputFDs[1], input.bytes, input.length);
        }
        close(inputFDs[1]);
        NSMutableData *output = [NSMutableData data];
        char buffer[512]; ssize_t count;
        while ((count = read(pipeFDs[0], buffer, sizeof(buffer))) > 0) [output appendBytes:buffer length:(NSUInteger)count];
        close(pipeFDs[0]);
        int status = 0;
        waitpid(pid, &status, 0);
        NSString *text = [[[NSString alloc] initWithData:output encoding:NSUTF8StringEncoding] stringByTrimmingCharactersInSet:NSCharacterSet.whitespaceAndNewlineCharacterSet];
        if (!WIFEXITED(status)) {
            NSString *detail = text.length > 240 ? [text substringToIndex:240] : text;
            SetDiag([NSString stringWithFormat:@"%@ bị dừng (tín hiệu %d)%@%@", path, WTERMSIG(status), detail.length ? @": " : @"", detail ?: @""]);
            continue;
        }
        int code = WEXITSTATUS(status);
        NSString *rawText = text;
        text = ExtractHelperLog(rawText);
        text = [text stringByTrimmingCharactersInSet:NSCharacterSet.whitespaceAndNewlineCharacterSet];
        LogAppend(@"CLI: %@ thoát mã %d%@%@", path, code, text.length ? @": " : @"", text ?: @"");
        if (code == 0 || code == 1) {
            // stderr có thể lẫn trong output; kết quả thật là dòng cuối.
            *success = (code == 0); *message = text.length ? [text componentsSeparatedByString:@"\n"].lastObject : nil;
            return YES;
        }
        SetDiag([NSString stringWithFormat:@"%@ trả mã %d%@%@", path, code, text.length ? @": " : @"", text ?: @""]);
    }
    return NO;
}

static BOOL SendProxyRequestOnce(NSXPCConnectionOptions options, void (^send)(id<H2ProxyHelperProtocol>, void (^)(BOOL, NSString *)), NSString **errorMessage, BOOL *reachedHelper, NSString **failureReason) {
    LogAppend(@"XPC: kết nối Mach service %@ (%@)", ProxyHelperServiceName, options & NSXPCConnectionPrivileged ? @"domain system" : @"domain user");
    CFAbsoluteTime xpcStart = CFAbsoluteTimeGetCurrent();
    NSXPCConnection *connection = [[NSXPCConnection alloc] initWithMachServiceName:ProxyHelperServiceName options:options];
    connection.remoteObjectInterface = [NSXPCInterface interfaceWithProtocol:@protocol(H2ProxyHelperProtocol)];
    dispatch_semaphore_t semaphore = dispatch_semaphore_create(0);
    __block BOOL succeeded = NO;
    __block NSString *message = nil;
    __block BOOL completed = NO;
    __block BOOL gotHelperReply = NO;
    void (^finish)(BOOL, NSString *) = ^(BOOL success, NSString *replyMessage) {
        @synchronized (connection) {
            if (completed) return;
            completed = YES; succeeded = success; message = replyMessage;
            dispatch_semaphore_signal(semaphore);
        }
    };
    connection.invalidationHandler = ^{ LogAppend(@"XPC: connection invalidated"); finish(NO, @"Kết nối helper proxy đã đóng."); };
    connection.interruptionHandler = ^{ LogAppend(@"XPC: connection interrupted (daemon bị ngắt hoặc crash)"); };
    [connection resume];
    id<H2ProxyHelperProtocol> proxy = [connection remoteObjectProxyWithErrorHandler:^(NSError *error) {
        LogAppend(@"XPC: lỗi %@ code %ld: %@", error.domain, (long)error.code, error.localizedDescription);
        finish(NO, error.localizedDescription ?: @"Không kết nối được helper proxy hệ thống.");
    }];
    send(proxy, ^(BOOL success, NSString *replyMessage) { gotHelperReply = YES; finish(success, replyMessage); });
    long waitResult = dispatch_semaphore_wait(semaphore, dispatch_time(DISPATCH_TIME_NOW, (int64_t)(5 * NSEC_PER_SEC)));
    [connection invalidate];
    if (waitResult == 0 && message) message = [ExtractHelperLog(message) stringByTrimmingCharactersInSet:NSCharacterSet.whitespaceAndNewlineCharacterSet];
    LogAppend(@"XPC: %@ sau %.2fs%@%@", waitResult != 0 ? @"hết thời gian chờ" : (succeeded ? @"thành công" : @"thất bại"), CFAbsoluteTimeGetCurrent() - xpcStart, message.length ? @": " : @"", message ?: @"");
    if (waitResult != 0 || !gotHelperReply) {
        *reachedHelper = NO;
        *failureReason = message ?: @"không rõ lý do";
        return NO;
    }
    *reachedHelper = YES;
    if (!succeeded && CLIDiagnostic.length && message.length) message = [NSString stringWithFormat:@"%@ (%@)", message, CLIDiagnostic];
    if (errorMessage) *errorMessage = message;
    return succeeded;
}

static BOOL SendProxyRequest(void (^send)(id<H2ProxyHelperProtocol>, void (^)(BOOL, NSString *)), NSString **errorMessage) {
    // RootHide chạy daemon ở domain user; rootless chạy ở domain system. Thử lần lượt.
    NSXPCConnectionOptions attempts[] = {0, NSXPCConnectionPrivileged};
    NSString *failureReason = nil;
    for (int index = 0; index < 2; index++) {
        BOOL reached = NO;
        BOOL result = SendProxyRequestOnce(attempts[index], send, errorMessage, &reached, &failureReason);
        if (reached) return result;
    }
    // Không domain nào có daemon: hỏi helper setuid trạng thái daemon trong launchd.
    NSString *savedDiagnostic = CLIDiagnostic; BOOL diagSuccess = NO; NSString *diagMessage = nil;
    RunHelperCommandLine(@[@"--cli-diag"], nil, &diagSuccess, &diagMessage);
    CLIDiagnostic = savedDiagnostic;
    if (errorMessage) *errorMessage = [NSString stringWithFormat:@"Helper proxy chưa chạy (%@). Hãy cài lại gói H2PHONE rồi thử lại.", CLIDiagnostic ?: failureReason ?: @"không rõ lý do"];
    return NO;
}

@implementation H2SystemWiFiProxyClient
+ (void)setPreferXPC:(BOOL)preferXPC { PreferXPC = preferXPC; }
+ (NSString *)lastLog {
    @synchronized (NSNull.null) { return LogLines.count ? [LogLines componentsJoinedByString:@"\n"] : @""; }
}
+ (BOOL)applyType:(NSString *)type host:(NSString *)host port:(NSString *)port username:(NSString *)username password:(NSString *)password errorMessage:(NSString **)errorMessage {
    LogReset();
    LogAppend(@"Áp dụng %@ %@:%@ (xác thực: %@, chế độ: %@)", type, host, port, (username.length && password.length) ? @"có" : @"không", PreferXPC ? @"chỉ XPC" : @"CLI rồi XPC");
    NSCharacterSet *nonDigits = [[NSCharacterSet decimalDigitCharacterSet] invertedSet];
    if (port.length == 0 || [port rangeOfCharacterFromSet:nonDigits].location != NSNotFound) {
        if (errorMessage) *errorMessage = @"Port proxy không hợp lệ."; return NO;
    }
    username = username ?: @""; password = password ?: @"";
    NSCharacterSet *lineBreaks = NSCharacterSet.newlineCharacterSet;
    if ([username rangeOfCharacterFromSet:lineBreaks].location != NSNotFound || [password rangeOfCharacterFromSet:lineBreaks].location != NSNotFound) {
        if (errorMessage) *errorMessage = @"Tên đăng nhập hoặc mật khẩu không được chứa xuống dòng."; return NO;
    }
    BOOL cliSuccess = NO; NSString *cliMessage = nil;
    if ((username.length > 0) != (password.length > 0)) {
        if (errorMessage) *errorMessage = @"Cần nhập đủ cả tên đăng nhập và mật khẩu, hoặc để trống cả hai."; return NO;
    }
    BOOL hasAuth = username.length > 0;
    NSArray *cliArguments = hasAuth ? @[@"--cli-apply", type, host, port, @"--auth-stdin"] : @[@"--cli-apply", type, host, port];
    NSString *authInput = hasAuth ? [NSString stringWithFormat:@"%@\n%@\n", username, password] : nil;
    if (!PreferXPC && RunHelperCommandLine(cliArguments, authInput, &cliSuccess, &cliMessage)) {
        if (errorMessage) *errorMessage = cliMessage;
        return cliSuccess;
    }
    return SendProxyRequest(^(id<H2ProxyHelperProtocol> proxy, void (^reply)(BOOL, NSString *)) {
        [proxy applyProxyType:type host:host port:@(port.integerValue) username:username password:password reply:reply];
    }, errorMessage);
}
+ (BOOL)restoreWithErrorMessage:(NSString **)errorMessage {
    LogReset();
    LogAppend(@"Khôi phục Wi‑Fi (chế độ: %@)", PreferXPC ? @"chỉ XPC" : @"CLI rồi XPC");
    BOOL cliSuccess = NO; NSString *cliMessage = nil;
    if (!PreferXPC && RunHelperCommandLine(@[@"--cli-restore"], nil, &cliSuccess, &cliMessage)) {
        if (errorMessage) *errorMessage = cliMessage;
        return cliSuccess;
    }
    return SendProxyRequest(^(id<H2ProxyHelperProtocol> proxy, void (^reply)(BOOL, NSString *)) {
        [proxy restoreProxyWithReply:reply];
    }, errorMessage);
}
@end
