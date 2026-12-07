// Keychain storage for the Supabase Auth session on iOS. Called from SecureSessionStorage.cs.
// Items are stored as generic passwords, accessible after first unlock, on this device only
// (not synced to iCloud and not restored to other devices). Never logs stored values.
#import <Foundation/Foundation.h>
#import <Security/Security.h>

static NSString *const GaKeychainService = @"com.gatewayadventure.gaapp.supabase-auth";

static NSMutableDictionary *GaKeychainBaseQuery(NSString *key)
{
    return [@{
        (__bridge id)kSecClass: (__bridge id)kSecClassGenericPassword,
        (__bridge id)kSecAttrService: GaKeychainService,
        (__bridge id)kSecAttrAccount: key
    } mutableCopy];
}

static char *GaKeychainCopyString(NSString *value)
{
    const char *utf8 = [value UTF8String];
    if (utf8 == NULL) {
        return NULL;
    }
    char *copy = (char *)malloc(strlen(utf8) + 1);
    strcpy(copy, utf8);
    return copy;
}

extern "C" {
    bool GaKeychain_Set(const char *key, const char *value)
    {
        if (key == NULL || value == NULL) {
            return false;
        }

        NSString *keyString = [NSString stringWithUTF8String:key];
        NSData *valueData = [[NSString stringWithUTF8String:value] dataUsingEncoding:NSUTF8StringEncoding];

        NSMutableDictionary *query = GaKeychainBaseQuery(keyString);
        SecItemDelete((__bridge CFDictionaryRef)query);

        query[(__bridge id)kSecValueData] = valueData;
        query[(__bridge id)kSecAttrAccessible] = (__bridge id)kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly;
        OSStatus status = SecItemAdd((__bridge CFDictionaryRef)query, NULL);
        return status == errSecSuccess;
    }

    // Returns a malloc'd UTF-8 string (freed by the IL2CPP marshaller) or NULL when missing.
    const char *GaKeychain_Get(const char *key)
    {
        if (key == NULL) {
            return NULL;
        }

        NSMutableDictionary *query = GaKeychainBaseQuery([NSString stringWithUTF8String:key]);
        query[(__bridge id)kSecReturnData] = @YES;
        query[(__bridge id)kSecMatchLimit] = (__bridge id)kSecMatchLimitOne;

        CFTypeRef result = NULL;
        OSStatus status = SecItemCopyMatching((__bridge CFDictionaryRef)query, &result);
        if (status != errSecSuccess || result == NULL) {
            return NULL;
        }

        NSData *data = (__bridge_transfer NSData *)result;
        NSString *value = [[NSString alloc] initWithData:data encoding:NSUTF8StringEncoding];
        return value != nil ? GaKeychainCopyString(value) : NULL;
    }

    void GaKeychain_Delete(const char *key)
    {
        if (key == NULL) {
            return;
        }
        SecItemDelete((__bridge CFDictionaryRef)GaKeychainBaseQuery([NSString stringWithUTF8String:key]));
    }
}
