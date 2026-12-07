#import "KeychainProfile.h"
#import <Security/Security.h>

static NSString *KeychainNamespace(NSString *profileIdentifier, NSString *value) {
    NSString *prefix = [NSString stringWithFormat:@"h2phone.%@.", profileIdentifier.lowercaseString];
    return [value hasPrefix:prefix] ? value : [prefix stringByAppendingString:value ?: @""];
}

static NSString *RemoveKeychainNamespace(NSString *profileIdentifier, NSString *value) {
    NSString *prefix = [NSString stringWithFormat:@"h2phone.%@.", profileIdentifier.lowercaseString];
    return [value hasPrefix:prefix] ? [value substringFromIndex:prefix.length] : value;
}

static NSData *KeychainNamespacedData(NSString *profileIdentifier, id value) {
    NSData *data = [value isKindOfClass:NSData.class] ? value :
        ([value isKindOfClass:NSString.class] ? [value dataUsingEncoding:NSUTF8StringEncoding] : nil);
    if (!data) return nil;
    NSData *prefix = [[NSString stringWithFormat:@"h2phone.%@.", profileIdentifier.lowercaseString]
        dataUsingEncoding:NSUTF8StringEncoding];
    if (data.length >= prefix.length && [[data subdataWithRange:NSMakeRange(0, prefix.length)] isEqual:prefix]) return data;
    NSMutableData *scoped = [prefix mutableCopy];
    [scoped appendData:data];
    return scoped;
}

static NSData *RemoveKeychainDataNamespace(NSString *profileIdentifier, NSData *data) {
    NSData *prefix = [[NSString stringWithFormat:@"h2phone.%@.", profileIdentifier.lowercaseString]
        dataUsingEncoding:NSUTF8StringEncoding];
    if (data.length < prefix.length || ![[data subdataWithRange:NSMakeRange(0, prefix.length)] isEqual:prefix]) return data;
    return [data subdataWithRange:NSMakeRange(prefix.length, data.length - prefix.length)];
}

static void ScopeApplicationTag(NSMutableDictionary *attributes, NSString *profileIdentifier) {
    id tagKey = (__bridge id)kSecAttrApplicationTag;
    NSData *tag = KeychainNamespacedData(profileIdentifier, attributes[tagKey]);
    if (tag) attributes[tagKey] = tag;
}

NSDictionary *KeychainQueryForProfile(CFDictionaryRef queryRef, NSString *profileIdentifier) {
    NSDictionary *query = (__bridge NSDictionary *)queryRef;
    if (![query isKindOfClass:NSDictionary.class] || profileIdentifier.length == 0) return query ?: @{};
    NSMutableDictionary *scoped = [query mutableCopy];
    id itemClass = scoped[(__bridge id)kSecClass];
    if ([itemClass isEqual:(__bridge id)kSecClassGenericPassword]) {
        id serviceKey = (__bridge id)kSecAttrService;
        id accountKey = (__bridge id)kSecAttrAccount;
        NSString *service = [scoped[serviceKey] isKindOfClass:NSString.class] ? scoped[serviceKey] : nil;
        NSString *account = [scoped[accountKey] isKindOfClass:NSString.class] ? scoped[accountKey] : nil;
        if (service.length) scoped[serviceKey] = KeychainNamespace(profileIdentifier, service);
        if (account.length) scoped[accountKey] = KeychainNamespace(profileIdentifier, account);
        if (!service.length && !account.length) scoped[serviceKey] = KeychainNamespace(profileIdentifier, @"default");
    } else if ([itemClass isEqual:(__bridge id)kSecClassInternetPassword]) {
        id serverKey = (__bridge id)kSecAttrServer;
        id accountKey = (__bridge id)kSecAttrAccount;
        NSString *server = [scoped[serverKey] isKindOfClass:NSString.class] ? scoped[serverKey] : nil;
        NSString *account = [scoped[accountKey] isKindOfClass:NSString.class] ? scoped[accountKey] : nil;
        if (server.length) scoped[serverKey] = KeychainNamespace(profileIdentifier, server);
        if (account.length) scoped[accountKey] = KeychainNamespace(profileIdentifier, account);
        if (!server.length && !account.length) scoped[serverKey] = KeychainNamespace(profileIdentifier, @"default");
    } else if ([itemClass isEqual:(__bridge id)kSecClassKey]) {
        ScopeApplicationTag(scoped, profileIdentifier);
    }
    return scoped;
}

NSDictionary *KeychainUpdateAttributesForProfile(CFDictionaryRef attributesRef, CFDictionaryRef queryRef, NSString *profileIdentifier) {
    NSDictionary *attributes = (__bridge NSDictionary *)attributesRef;
    NSDictionary *query = (__bridge NSDictionary *)queryRef;
    if (![attributes isKindOfClass:NSDictionary.class]) return @{};
    NSMutableDictionary *scoped = [attributes mutableCopy];
    id itemClass = query[(__bridge id)kSecClass];
    id serviceKey = (__bridge id)kSecAttrService;
    id serverKey = (__bridge id)kSecAttrServer;
    id accountKey = (__bridge id)kSecAttrAccount;
    id tagKey = (__bridge id)kSecAttrApplicationTag;
    if ([itemClass isEqual:(__bridge id)kSecClassGenericPassword] && [scoped[serviceKey] isKindOfClass:NSString.class]) {
        scoped[serviceKey] = KeychainNamespace(profileIdentifier, scoped[serviceKey]);
    } else if ([itemClass isEqual:(__bridge id)kSecClassInternetPassword] && [scoped[serverKey] isKindOfClass:NSString.class]) {
        scoped[serverKey] = KeychainNamespace(profileIdentifier, scoped[serverKey]);
    } else if ([itemClass isEqual:(__bridge id)kSecClassKey] && scoped[tagKey]) {
        ScopeApplicationTag(scoped, profileIdentifier);
    }
    if (([itemClass isEqual:(__bridge id)kSecClassGenericPassword] || [itemClass isEqual:(__bridge id)kSecClassInternetPassword]) &&
        [scoped[accountKey] isKindOfClass:NSString.class]) {
        scoped[accountKey] = KeychainNamespace(profileIdentifier, scoped[accountKey]);
    }
    return scoped;
}

NSDictionary *KeyCreationParametersForProfile(CFDictionaryRef parametersRef, NSString *profileIdentifier) {
    NSDictionary *parameters = (__bridge NSDictionary *)parametersRef;
    if (![parameters isKindOfClass:NSDictionary.class] || profileIdentifier.length == 0) return parameters ?: @{};
    NSMutableDictionary *scoped = [parameters mutableCopy];
    ScopeApplicationTag(scoped, profileIdentifier);
    for (id key in @[(__bridge id)kSecPrivateKeyAttrs, (__bridge id)kSecPublicKeyAttrs]) {
        NSDictionary *nested = [scoped[key] isKindOfClass:NSDictionary.class] ? scoped[key] : nil;
        if (!nested) continue;
        NSMutableDictionary *nestedScoped = [nested mutableCopy];
        ScopeApplicationTag(nestedScoped, profileIdentifier);
        scoped[key] = nestedScoped;
    }
    return scoped;
}

id KeychainResultForProfile(CFTypeRef resultRef, NSString *profileIdentifier) {
    id result = (__bridge id)resultRef;
    if ([result isKindOfClass:NSArray.class]) {
        NSMutableArray *items = [NSMutableArray arrayWithCapacity:[result count]];
        for (id item in result) [items addObject:KeychainResultForProfile((__bridge CFTypeRef)item, profileIdentifier) ?: NSNull.null];
        return items;
    }
    if (![result isKindOfClass:NSDictionary.class]) return result;
    NSMutableDictionary *attributes = [result mutableCopy];
    for (id key in @[(__bridge id)kSecAttrService, (__bridge id)kSecAttrServer, (__bridge id)kSecAttrAccount]) {
        if ([attributes[key] isKindOfClass:NSString.class]) {
            attributes[key] = RemoveKeychainNamespace(profileIdentifier, attributes[key]);
        }
    }
    id tagKey = (__bridge id)kSecAttrApplicationTag;
    if ([attributes[tagKey] isKindOfClass:NSData.class]) {
        attributes[tagKey] = RemoveKeychainDataNamespace(profileIdentifier, attributes[tagKey]);
    }
    return attributes;
}
