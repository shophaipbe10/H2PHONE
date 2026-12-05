#import <CoreFoundation/CoreFoundation.h>
#import <dispatch/dispatch.h>
#import <dlfcn.h>

typedef const struct __SCPreferences *SCPreferencesRef;
extern const CFStringRef kSCPrefCurrentSet;
extern const CFStringRef kSCPrefNetworkServices;
extern const CFStringRef kSCCompService;
extern const CFStringRef kSCEntNetInterface;
extern const CFStringRef kSCEntNetProxies;

static inline void *SCResolve(const char *embeddedName, const char *standardName) {
    static void *framework;
    static dispatch_once_t onceToken;
    dispatch_once(&onceToken, ^{ framework = dlopen("/System/Library/Frameworks/SystemConfiguration.framework/SystemConfiguration", RTLD_LAZY | RTLD_LOCAL); });
    void *symbol = framework ? dlsym(framework, embeddedName) : NULL;
    if (!symbol) symbol = dlsym(RTLD_DEFAULT, embeddedName);
    if (!symbol && standardName) symbol = framework ? dlsym(framework, standardName) : NULL;
    if (!symbol && standardName) symbol = dlsym(RTLD_DEFAULT, standardName);
    return symbol;
}

#define SC_SHIM_WRAPPER(name, embedded, standard, returnType, args, callArgs, fallback) \
static inline returnType Shim##name args { typedef returnType (*Function) args; Function function = (Function)SCResolve(embedded, standard); return function ? function callArgs : fallback; }
SC_SHIM_WRAPPER(SCPreferencesCreate, "_io_SCPreferencesCreate", "SCPreferencesCreate", SCPreferencesRef, (CFAllocatorRef a, CFStringRef n, CFStringRef p), (a,n,p), NULL)
SC_SHIM_WRAPPER(SCPreferencesLock, "_io_SCPreferencesLock", "SCPreferencesLock", Boolean, (SCPreferencesRef p, Boolean w), (p,w), false)
SC_SHIM_WRAPPER(SCPreferencesUnlock, "_io_SCPreferencesUnlock", "SCPreferencesUnlock", Boolean, (SCPreferencesRef p), (p), false)
SC_SHIM_WRAPPER(SCPreferencesGetValue, "_io_SCPreferencesGetValue", "SCPreferencesGetValue", CFPropertyListRef, (SCPreferencesRef p, CFStringRef k), (p,k), NULL)
SC_SHIM_WRAPPER(SCPreferencesSetValue, "_io_SCPreferencesSetValue", "SCPreferencesSetValue", Boolean, (SCPreferencesRef p, CFStringRef k, CFPropertyListRef v), (p,k,v), false)
SC_SHIM_WRAPPER(SCPreferencesPathGetValue, "_io_SCPreferencesPathGetValue", "SCPreferencesPathGetValue", CFDictionaryRef, (SCPreferencesRef p, CFStringRef v), (p,v), NULL)
SC_SHIM_WRAPPER(SCPreferencesCommitChanges, "_io_SCPreferencesCommitChanges", "SCPreferencesCommitChanges", Boolean, (SCPreferencesRef p), (p), false)
SC_SHIM_WRAPPER(SCPreferencesApplyChanges, "_io_SCPreferencesApplyChanges", "SCPreferencesApplyChanges", Boolean, (SCPreferencesRef p), (p), false)
#undef SC_SHIM_WRAPPER

#define SCPreferencesCreate ShimSCPreferencesCreate
#define SCPreferencesLock ShimSCPreferencesLock
#define SCPreferencesUnlock ShimSCPreferencesUnlock
#define SCPreferencesGetValue ShimSCPreferencesGetValue
#define SCPreferencesSetValue ShimSCPreferencesSetValue
#define SCPreferencesPathGetValue ShimSCPreferencesPathGetValue
#define SCPreferencesCommitChanges ShimSCPreferencesCommitChanges
#define SCPreferencesApplyChanges ShimSCPreferencesApplyChanges
