#import "WebFingerprint.h"
#import <CoreFoundation/CoreFoundation.h>
#import <objc/runtime.h>
#import <math.h>

static NSString * const ScriptMarker = @"/* H2 fingerprint */";
static char FingerprintAppliedKey;

static NSString *JSONValue(id value, NSString *fallback) {
    if (!value) return fallback ?: @"{}";
    if (([value isKindOfClass:NSDictionary.class] || [value isKindOfClass:NSArray.class]) &&
        ![NSJSONSerialization isValidJSONObject:value]) return fallback ?: @"{}";
    NSData *data = [NSJSONSerialization dataWithJSONObject:value options:NSJSONWritingFragmentsAllowed error:nil];
    NSString *literal = data ? [[NSString alloc] initWithData:data encoding:NSUTF8StringEncoding] : nil;
    if (!literal) return fallback ?: @"{}";
    literal = [literal stringByReplacingOccurrencesOfString:@"\u2028" withString:@"\\u2028"];
    return [literal stringByReplacingOccurrencesOfString:@"\u2029" withString:@"\\u2029"];
}

static NSNumber *SafeBrowserNumber(id value, NSNumber *fallback, double minimum, double maximum, BOOL integer) {
    if (![value isKindOfClass:NSNumber.class] ||
        CFGetTypeID((__bridge CFTypeRef)value) == CFBooleanGetTypeID()) return fallback;
    double number = [value doubleValue];
    if (!isfinite(number) || number < minimum || number > maximum || (integer && floor(number) != number)) return fallback;
    return value;
}

static NSString *SafeBrowserString(id value, NSString *fallback) {
    if (![value isKindOfClass:NSString.class] || [value length] == 0 || [value length] > 128) return fallback;
    return value;
}

static NSDictionary<NSString *, id> *BrowserProfile(NSDictionary<NSString *, id> *profile) {
    if (![profile isKindOfClass:NSDictionary.class]) profile = @{};
    return @{
        @"screenWidth": SafeBrowserNumber(profile[@"screenWidth"], @390, 1, 8192, YES),
        @"screenHeight": SafeBrowserNumber(profile[@"screenHeight"], @844, 1, 8192, YES),
        @"screenScale": SafeBrowserNumber(profile[@"screenScale"], @3, 1, 4, NO),
        @"cores": SafeBrowserNumber(profile[@"cores"], @6, 1, 32, YES),
        @"maxTouchPoints": SafeBrowserNumber(profile[@"maxTouchPoints"], @5, 1, 20, YES),
        @"webglVendor": SafeBrowserString(profile[@"webglVendor"], @"Apple Inc."),
        @"webglRenderer": SafeBrowserString(profile[@"webglRenderer"], @"Apple GPU")
    };
}

NSString *WebFingerprintScript(NSString *userAgent, NSDictionary<NSString *, id> *profile, NSUInteger seed) {
    NSString *source =
    @"/* H2 fingerprint */"
    @"(function(){try{"
    @"var n=__H2_PAYLOAD__;"
    @"function safeNumber(v,f,min,max,integer){if(typeof v!=='number'||!isFinite(v)||v<min||v>max||(integer&&Math.floor(v)!==v))return f;return v;}"
    @"function safeString(v,f){return typeof v==='string'&&v.length>0&&v.length<=128?v:f;}"
    @"if(!n||typeof n!=='object'||Array.isArray(n))n={};"
    @"var p=n.profile&&typeof n.profile==='object'&&!Array.isArray(n.profile)?n.profile:{};"
    @"n.userAgent=typeof n.userAgent==='string'&&n.userAgent.length<=1024?n.userAgent:'';"
    @"n.safari=n.safari===true;"
    @"n.seed=safeNumber(n.seed,0,0,255,true);"
    @"n.profile={screenWidth:safeNumber(p.screenWidth,390,1,8192,true),"
    @"screenHeight:safeNumber(p.screenHeight,844,1,8192,true),"
    @"screenScale:safeNumber(p.screenScale,3,1,4,false),"
    @"cores:safeNumber(p.cores,6,1,32,true),"
    @"maxTouchPoints:safeNumber(p.maxTouchPoints,5,1,20,true),"
    @"webglVendor:safeString(p.webglVendor,'Apple Inc.'),"
    @"webglRenderer:safeString(p.webglRenderer,'Apple GPU')};"
    @"var s=window.__h2phoneFingerprint;"
    @"if(s){s.enabled=true;s.seed=n.seed;s.userAgent=n.userAgent;s.profile=n.profile;s.safari=n.safari;if(s.installed)return;}"
    @"else{s={enabled:true,installed:false,seed:n.seed,userAgent:n.userAgent,profile:n.profile,safari:n.safari};"
    @"Object.defineProperty(window,'__h2phoneFingerprint',{value:s,configurable:true});}"
    @"s.installed=true;s.restorers=[];"
    @"s.disable=function(){if(!s.installed){s.enabled=false;return;}s.enabled=false;"
    @"for(var i=s.restorers.length-1;i>=0;i--){try{s.restorers[i]();}catch(e){}}"
    @"s.restorers=[];s.installed=false;};"
    @"function remember(o,k){if(!o)return;var own=Object.prototype.hasOwnProperty.call(o,k);"
    @"var d=own?Object.getOwnPropertyDescriptor(o,k):null;s.restorers.push(function(){"
    @"try{if(own)Object.defineProperty(o,k,d);else delete o[k];}catch(e){}});}"
    @"function nativeValue(o,k){var v=Reflect.get(o,k,o);return typeof v==='function'?v.bind(o):v;}"
    @"function prop(o,k,f){var d=Object.getOwnPropertyDescriptor(o,k);if(!d||!d.configurable)return;"
    @"s.restorers.push(function(){try{Object.defineProperty(o,k,d);}catch(e){}});"
    @"Object.defineProperty(o,k,{configurable:true,enumerable:d.enumerable,get:function(){"
    @"return s.enabled?f():d.get?d.get.call(this):d.value;}});}"
    @"prop(Navigator.prototype,'userAgent',function(){return s.userAgent;});"
    @"prop(Navigator.prototype,'appVersion',function(){return s.userAgent.slice(8);});"
    @"prop(Navigator.prototype,'hardwareConcurrency',function(){return s.profile.cores;});"
    @"prop(Navigator.prototype,'maxTouchPoints',function(){return s.profile.maxTouchPoints;});"
    @"if(typeof Screen!=='undefined'){"
    @"prop(Screen.prototype,'width',function(){return s.profile.screenWidth;});"
    @"prop(Screen.prototype,'height',function(){return s.profile.screenHeight;});"
    @"prop(Screen.prototype,'availWidth',function(){return s.profile.screenWidth;});"
    @"prop(Screen.prototype,'availHeight',function(){return s.profile.screenHeight;});"
    @"prop(Screen.prototype,'colorDepth',function(){return 24;});"
    @"prop(Screen.prototype,'pixelDepth',function(){return 24;});}"
    @"prop(window,'devicePixelRatio',function(){return s.profile.screenScale;});"
    @"if(s.safari)return;"
    @"if(typeof Intl!=='undefined'&&Intl.DateTimeFormat){"
    @"var ro=Intl.DateTimeFormat.prototype.resolvedOptions;"
    @"remember(Intl.DateTimeFormat.prototype,'resolvedOptions');"
    @"Intl.DateTimeFormat.prototype.resolvedOptions=function(){var r=ro.apply(this,arguments);"
    @"if(s.enabled)r.timeZone='Asia/Ho_Chi_Minh';return r;};}"
    @"var tz=Date.prototype.getTimezoneOffset;"
    @"remember(Date.prototype,'getTimezoneOffset');"
    @"Date.prototype.getTimezoneOffset=function(){return s.enabled?-420:tz.apply(this,arguments);};"
    @"if(navigator.permissions&&navigator.permissions.query){var pq=navigator.permissions.query.bind(navigator.permissions);"
    @"remember(navigator.permissions,'query');"
    @"navigator.permissions.query=function(q){return pq(q).then(function(r){if(!s.enabled)return r;"
    @"return new Proxy(r,{get:function(o,k){return k==='state'?'prompt':nativeValue(o,k);}});});};}"
    @"if(navigator.mediaDevices&&navigator.mediaDevices.enumerateDevices){var ed=navigator.mediaDevices.enumerateDevices.bind(navigator.mediaDevices);"
    @"remember(navigator.mediaDevices,'enumerateDevices');"
    @"navigator.mediaDevices.enumerateDevices=function(){if(!s.enabled)return ed();return Promise.resolve(["
    @"{deviceId:'default',groupId:'h2-audio',kind:'audioinput',label:''},"
    @"{deviceId:'default',groupId:'h2-video',kind:'videoinput',label:''},"
    @"{deviceId:'default',groupId:'h2-output',kind:'audiooutput',label:''}]);};}"
    @"if(typeof RTCIceCandidate!=='undefined'){var cd=Object.getOwnPropertyDescriptor(RTCIceCandidate.prototype,'candidate');"
    @"if(cd&&cd.configurable){remember(RTCIceCandidate.prototype,'candidate');Object.defineProperty(RTCIceCandidate.prototype,'candidate',{configurable:true,enumerable:cd.enumerable,get:function(){"
    @"var v=cd.get.call(this);return s.enabled&&/ typ host(?: |$)/.test(v)?'':v;}});}"
    @"var ca=Object.getOwnPropertyDescriptor(RTCIceCandidate.prototype,'address');if(ca&&ca.configurable)"
    @"{remember(RTCIceCandidate.prototype,'address');Object.defineProperty(RTCIceCandidate.prototype,'address',{configurable:true,enumerable:ca.enumerable,get:function(){"
    @"var v=ca.get.call(this);return s.enabled&&this.candidate===''?null:v;}});}"
    @"var cj=RTCIceCandidate.prototype.toJSON;if(cj){remember(RTCIceCandidate.prototype,'toJSON');RTCIceCandidate.prototype.toJSON=function(){var r=cj.apply(this,arguments);"
    @"if(s.enabled&&/ typ host(?: |$)/.test(r.candidate||'')){r.candidate='';r.address=null;}return r;};}}"
    @"function webgl(C){if(typeof C==='undefined')return;var gp=C.prototype.getParameter;"
    @"remember(C.prototype,'getParameter');"
    @"C.prototype.getParameter=function(p){if(s.enabled&&p===37445)return s.profile.webglVendor;"
    @"if(s.enabled&&p===37446)return s.profile.webglRenderer;return gp.apply(this,arguments);};}"
    @"webgl(typeof WebGLRenderingContext==='undefined'?undefined:WebGLRenderingContext);"
    @"webgl(typeof WebGL2RenderingContext==='undefined'?undefined:WebGL2RenderingContext);"
    @"}catch(e){}})();";
    NSString *safeUserAgent = [userAgent isKindOfClass:NSString.class] && userAgent.length <= 1024 ? userAgent : @"";
    NSDictionary *payload = @{
        @"userAgent": safeUserAgent,
        @"profile": BrowserProfile(profile ?: @{}),
        @"safari": @([[NSBundle mainBundle].bundleIdentifier isEqualToString:@"com.apple.mobilesafari"]),
        @"seed": @(seed & 0xff)
    };
    return [source stringByReplacingOccurrencesOfString:@"__H2_PAYLOAD__" withString:JSONValue(payload, @"{}")];
}

void ConfigureWebContent(WKWebViewConfiguration *configuration, NSString *userAgent, NSDictionary<NSString *, id> *profile, NSUInteger seed, BOOL enabled) {
    if (!configuration) return;
    WKUserContentController *controller = configuration.userContentController;
    if (!controller) return;
    NSString *desired = enabled ? WebFingerprintScript(userAgent, profile, seed) : nil;
    BOOL hasOld = NO;
    BOOL hasDesired = NO;
    NSMutableArray<WKUserScript *> *otherScripts = [NSMutableArray array];
    for (WKUserScript *script in controller.userScripts) {
        if ([script.source hasPrefix:ScriptMarker]) {
            hasOld = YES;
            if ([script.source isEqualToString:desired]) hasDesired = YES;
        } else [otherScripts addObject:script];
    }
    if ((!enabled && !hasOld) || (enabled && hasDesired)) return;
    [controller removeAllUserScripts];
    for (WKUserScript *script in otherScripts) [controller addUserScript:script];
    if (desired) {
        WKUserScript *script = [[WKUserScript alloc] initWithSource:desired injectionTime:WKUserScriptInjectionTimeAtDocumentStart forMainFrameOnly:NO];
        [controller addUserScript:script];
    }
}

void UpdateWebFingerprint(WKWebView *webView, NSString *userAgent, NSDictionary<NSString *, id> *profile, NSUInteger seed, BOOL enabled) {
    BOOL wasApplied = [objc_getAssociatedObject(webView, &FingerprintAppliedKey) boolValue];
    ConfigureWebContent(webView.configuration, userAgent, profile, seed, enabled);
    if (enabled) {
        objc_setAssociatedObject(webView, &FingerprintAppliedKey, @YES, OBJC_ASSOCIATION_RETAIN_NONATOMIC);
        NSString *currentScript = WebFingerprintScript(userAgent, profile, seed);
        if (webView.URL) [webView evaluateJavaScript:currentScript completionHandler:nil];
    } else if (wasApplied) {
        objc_setAssociatedObject(webView, &FingerprintAppliedKey, nil, OBJC_ASSOCIATION_RETAIN_NONATOMIC);
        NSString *currentScript = @"if(window.__h2phoneFingerprint){var s=window.__h2phoneFingerprint;if(typeof s.disable==='function')s.disable();else s.enabled=false;}";
        if (webView.URL) [webView evaluateJavaScript:currentScript completionHandler:nil];
    }
}
