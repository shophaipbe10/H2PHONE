#import <CoreFoundation/CoreFoundation.h>
#import <dispatch/dispatch.h>
#import <dlfcn.h>

typedef const struct __SCPreferences *SCPreferencesRef;
extern const CFStringRef kSCPrefCurrentSet;
extern const CFStringRef kSCPrefNetworkServices;
extern const CFStringRef kSCCompService;
extern const CFStringRef kSCEntNetInterface;
extern const CFStringRef kSCEntNetDNS;

static inline void *H2SCResolve(const char *embeddedName, const char *standardName) {
    static void *framework;
    static dispatch_once_t onceToken;
    dispatch_once(&onceToken, ^{
        framework = dlopen("/System/Library/Frameworks/SystemConfiguration.framework/SystemConfiguration", RTLD_LAZY | RTLD_LOCAL);
    });
    void *symbol = framework ? dlsym(framework, embeddedName) : NULL;
    if (!symbol) symbol = dlsym(RTLD_DEFAULT, embeddedName);
    if (!symbol && standardName) symbol = framework ? dlsym(framework, standardName) : NULL;
    if (!symbol && standardName) symbol = dlsym(RTLD_DEFAULT, standardName);
    return symbol;
}

#define H2_SC_WRAPPER(name, embedded, standard, returnType, args, callArgs, fallback) \
static inline returnType H2##name args { typedef returnType (*Function) args; Function function = (Function)H2SCResolve(embedded, standard); return function ? function callArgs : fallback; }
H2_SC_WRAPPER(SCPreferencesCreate, "_io_SCPreferencesCreate", "SCPreferencesCreate", SCPreferencesRef, (CFAllocatorRef a, CFStringRef n, CFStringRef p), (a,n,p), NULL)
H2_SC_WRAPPER(SCPreferencesLock, "_io_SCPreferencesLock", "SCPreferencesLock", Boolean, (SCPreferencesRef p, Boolean w), (p,w), false)
H2_SC_WRAPPER(SCPreferencesUnlock, "_io_SCPreferencesUnlock", "SCPreferencesUnlock", Boolean, (SCPreferencesRef p), (p), false)
H2_SC_WRAPPER(SCPreferencesGetValue, "_io_SCPreferencesGetValue", "SCPreferencesGetValue", CFPropertyListRef, (SCPreferencesRef p, CFStringRef k), (p,k), NULL)
H2_SC_WRAPPER(SCPreferencesSetValue, "_io_SCPreferencesSetValue", "SCPreferencesSetValue", Boolean, (SCPreferencesRef p, CFStringRef k, CFPropertyListRef v), (p,k,v), false)
H2_SC_WRAPPER(SCPreferencesPathGetValue, "_io_SCPreferencesPathGetValue", "SCPreferencesPathGetValue", CFDictionaryRef, (SCPreferencesRef p, CFStringRef v), (p,v), NULL)
H2_SC_WRAPPER(SCPreferencesCommitChanges, "_io_SCPreferencesCommitChanges", "SCPreferencesCommitChanges", Boolean, (SCPreferencesRef p), (p), false)
H2_SC_WRAPPER(SCPreferencesApplyChanges, "_io_SCPreferencesApplyChanges", "SCPreferencesApplyChanges", Boolean, (SCPreferencesRef p), (p), false)
#undef H2_SC_WRAPPER

#define SCPreferencesCreate H2SCPreferencesCreate
#define SCPreferencesLock H2SCPreferencesLock
#define SCPreferencesUnlock H2SCPreferencesUnlock
#define SCPreferencesGetValue H2SCPreferencesGetValue
#define SCPreferencesSetValue H2SCPreferencesSetValue
#define SCPreferencesPathGetValue H2SCPreferencesPathGetValue
#define SCPreferencesCommitChanges H2SCPreferencesCommitChanges
#define SCPreferencesApplyChanges H2SCPreferencesApplyChanges
