package com.gatewayadventure.auth;

import android.content.Context;
import android.content.SharedPreferences;
import android.security.keystore.KeyGenParameterSpec;
import android.security.keystore.KeyProperties;
import android.util.Base64;
import android.util.Log;

import java.nio.charset.StandardCharsets;
import java.security.KeyStore;

import javax.crypto.Cipher;
import javax.crypto.KeyGenerator;
import javax.crypto.SecretKey;
import javax.crypto.spec.GCMParameterSpec;

/**
 * Secure storage for the Supabase Auth session on Android.
 *
 * Values are encrypted with AES-256-GCM using a non-exportable key held in the Android Keystore,
 * and the ciphertext is kept in private SharedPreferences. No extra Gradle dependency is required.
 * Called from SecureSessionStorage.cs. Never logs stored values.
 */
public final class GaSecureStorage {
    private static final String LogTag = "GaSecureStorage";
    private static final String KeyStoreProvider = "AndroidKeyStore";
    private static final String KeyAlias = "gaapp_supabase_session_key";
    private static final String PreferencesName = "gaapp_secure_auth";
    private static final String Transformation = "AES/GCM/NoPadding";
    private static final int GcmTagLengthBits = 128;
    private static final int KeySizeBits = 256;
    private static final String IvSeparator = ":";

    private GaSecureStorage() {
    }

    /** Encrypts and stores a value. Returns true on success. */
    public static synchronized boolean set(Context context, String key, String value) {
        try {
            Cipher cipher = Cipher.getInstance(Transformation);
            cipher.init(Cipher.ENCRYPT_MODE, getOrCreateKey());
            byte[] cipherText = cipher.doFinal(value.getBytes(StandardCharsets.UTF_8));
            String stored = encode(cipher.getIV()) + IvSeparator + encode(cipherText);
            return preferences(context).edit().putString(key, stored).commit();
        } catch (Exception exception) {
            Log.e(LogTag, "set failed: " + exception.getClass().getSimpleName());
            return false;
        }
    }

    /** Loads and decrypts a value. Returns null when missing or unreadable (unreadable values are removed). */
    public static synchronized String get(Context context, String key) {
        String stored = preferences(context).getString(key, null);
        if (stored == null) {
            return null;
        }

        try {
            String[] parts = stored.split(IvSeparator, 2);
            if (parts.length != 2) {
                throw new IllegalStateException("malformed value");
            }
            Cipher cipher = Cipher.getInstance(Transformation);
            cipher.init(Cipher.DECRYPT_MODE, getOrCreateKey(), new GCMParameterSpec(GcmTagLengthBits, decode(parts[0])));
            return new String(cipher.doFinal(decode(parts[1])), StandardCharsets.UTF_8);
        } catch (Exception exception) {
            // e.g. restored from a backup on another device: the Keystore key is gone, so sign in again.
            Log.w(LogTag, "get failed, discarding value: " + exception.getClass().getSimpleName());
            remove(context, key);
            return null;
        }
    }

    /** Removes a value. */
    public static synchronized void remove(Context context, String key) {
        preferences(context).edit().remove(key).commit();
    }

    private static SharedPreferences preferences(Context context) {
        return context.getApplicationContext().getSharedPreferences(PreferencesName, Context.MODE_PRIVATE);
    }

    private static SecretKey getOrCreateKey() throws Exception {
        KeyStore keyStore = KeyStore.getInstance(KeyStoreProvider);
        keyStore.load(null);
        if (keyStore.containsAlias(KeyAlias)) {
            return (SecretKey) keyStore.getKey(KeyAlias, null);
        }

        KeyGenerator generator = KeyGenerator.getInstance(KeyProperties.KEY_ALGORITHM_AES, KeyStoreProvider);
        generator.init(new KeyGenParameterSpec.Builder(KeyAlias, KeyProperties.PURPOSE_ENCRYPT | KeyProperties.PURPOSE_DECRYPT)
                .setBlockModes(KeyProperties.BLOCK_MODE_GCM)
                .setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE)
                .setKeySize(KeySizeBits)
                .build());
        return generator.generateKey();
    }

    private static String encode(byte[] bytes) {
        return Base64.encodeToString(bytes, Base64.NO_WRAP);
    }

    private static byte[] decode(String text) {
        return Base64.decode(text, Base64.NO_WRAP);
    }
}
