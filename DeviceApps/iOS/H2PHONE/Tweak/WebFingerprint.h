#import <WebKit/WebKit.h>

#ifdef __cplusplus
extern "C" {
#endif
NSString *WebFingerprintScript(NSString *userAgent, NSDictionary<NSString *, id> *profile, NSUInteger seed);
void ConfigureWebContent(WKWebViewConfiguration *configuration, NSString *userAgent, NSDictionary<NSString *, id> *profile, NSUInteger seed, BOOL enabled);
void UpdateWebFingerprint(WKWebView *webView, NSString *userAgent, NSDictionary<NSString *, id> *profile, NSUInteger seed, BOOL enabled);
#ifdef __cplusplus
}
#endif
