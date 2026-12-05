#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN
FOUNDATION_EXPORT NSDictionary *KeychainQueryForProfile(CFDictionaryRef query, NSString *profileIdentifier);
FOUNDATION_EXPORT NSDictionary *KeychainUpdateAttributesForProfile(CFDictionaryRef attributes, CFDictionaryRef query, NSString *profileIdentifier);
FOUNDATION_EXPORT NSDictionary *KeyCreationParametersForProfile(CFDictionaryRef parameters, NSString *profileIdentifier);
FOUNDATION_EXPORT id KeychainResultForProfile(CFTypeRef result, NSString *profileIdentifier);
NS_ASSUME_NONNULL_END
