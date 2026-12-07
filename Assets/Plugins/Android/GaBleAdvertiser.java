package com.gatewayadventure.ble;

import android.bluetooth.BluetoothAdapter;
import android.bluetooth.le.AdvertiseCallback;
import android.bluetooth.le.AdvertiseData;
import android.bluetooth.le.AdvertiseSettings;
import android.bluetooth.le.BluetoothLeAdvertiser;
import android.os.ParcelUuid;
import android.util.Log;

import java.lang.reflect.Field;
import java.lang.reflect.Method;
import java.util.UUID;

/**
 * Correct BLE advertisement for Android hosts.
 *
 * The Shatalmic plugin's Android advertiser never adds the service UUID (and drops manufacturer
 * data), so iOS/Android joiners scanning for the Gateway Adventure service can't see an Android host.
 * This class stops the plugin's advertisement (its GATT server stays open) and advertises the
 * service UUID plus the session code as manufacturer data, without renaming the phone.
 */
public final class GaBleAdvertiser {
    private static final String LogTag = "GaBleAdvertiser";
    private static final String PluginClassName = "com.shatalmic.unityandroidbluetoothlelib.UnityBluetoothLE";
    private static final String PluginInstanceMethod = "getInstance";
    private static final String PluginSendMethod = "UnitySend";
    private static final String PluginAdapterField = "mBluetoothAdapter";
    private static final String PluginAdvertiserField = "mBluetoothAdvertiser";
    private static final String PluginAdvertiseCallbackField = "advertisingCallback";
    private static final String ErrorPrefix = "Error~";
    private static final int NoTimeout = 0;

    private static BluetoothLeAdvertiser activeAdvertiser;
    private static AdvertiseCallback activeCallback;

    private GaBleAdvertiser() { }

    /**
     * Starts advertising serviceUuid with manufacturerData under manufacturerId.
     * Call after the plugin's StartAdvertising (which opens the GATT server). Returns false on immediate failure.
     */
    public static synchronized boolean start(String serviceUuid, int manufacturerId, byte[] manufacturerData) {
        stop();

        Object plugin = getPluginInstance();
        if (plugin == null) {
            reportError("Bluetooth plugin is not initialized.");
            return false;
        }
        stopPluginAdvertisement(plugin);

        BluetoothAdapter adapter = (BluetoothAdapter) readField(plugin, PluginAdapterField);
        if (adapter == null) {
            reportError("Bluetooth adapter is not available.");
            return false;
        }

        try {
            BluetoothLeAdvertiser advertiser = adapter.getBluetoothLeAdvertiser();
            if (advertiser == null) {
                reportError("BLE advertising is not supported on this device.");
                return false;
            }

            AdvertiseSettings settings = new AdvertiseSettings.Builder()
                    .setAdvertiseMode(AdvertiseSettings.ADVERTISE_MODE_LOW_LATENCY)
                    .setTxPowerLevel(AdvertiseSettings.ADVERTISE_TX_POWER_HIGH)
                    .setConnectable(true)
                    .setTimeout(NoTimeout)
                    .build();

            // Flags (3) + 128-bit service UUID (18) + manufacturer data (4 + code) stays within 31 bytes.
            AdvertiseData data = new AdvertiseData.Builder()
                    .setIncludeDeviceName(false)
                    .setIncludeTxPowerLevel(false)
                    .addServiceUuid(new ParcelUuid(UUID.fromString(serviceUuid)))
                    .addManufacturerData(manufacturerId, manufacturerData)
                    .build();

            AdvertiseCallback callback = new AdvertiseCallback() {
                @Override
                public void onStartSuccess(AdvertiseSettings settingsInEffect) {
                    Log.i(LogTag, "Advertising started.");
                }

                @Override
                public void onStartFailure(int errorCode) {
                    reportError("Failed to start advertising (code " + errorCode + ").");
                }
            };

            advertiser.startAdvertising(settings, data, callback);
            activeAdvertiser = advertiser;
            activeCallback = callback;
            return true;
        } catch (SecurityException exception) {
            reportError("Bluetooth advertise permission is missing.");
            return false;
        } catch (RuntimeException exception) {
            reportError("Failed to start advertising: " + exception.getMessage());
            return false;
        }
    }

    /** Stops the advertisement started by start(). Safe to call when not advertising. */
    public static synchronized void stop() {
        if (activeAdvertiser != null && activeCallback != null) {
            try {
                activeAdvertiser.stopAdvertising(activeCallback);
            } catch (RuntimeException exception) {
                Log.w(LogTag, "stopAdvertising failed: " + exception.getMessage());
            }
        }
        activeAdvertiser = null;
        activeCallback = null;
    }

    private static Object getPluginInstance() {
        try {
            Class<?> pluginClass = Class.forName(PluginClassName);
            Method instanceMethod = pluginClass.getMethod(PluginInstanceMethod);
            return instanceMethod.invoke(null);
        } catch (Exception exception) {
            Log.w(LogTag, "Plugin instance unavailable: " + exception.getMessage());
            return null;
        }
    }

    /** Best effort: stops the plugin's incomplete advertisement so it doesn't take an advertising slot. */
    private static void stopPluginAdvertisement(Object plugin) {
        Object advertiser = readField(plugin, PluginAdvertiserField);
        Object callback = readField(plugin, PluginAdvertiseCallbackField);
        if (!(advertiser instanceof BluetoothLeAdvertiser) || !(callback instanceof AdvertiseCallback)) return;
        try {
            ((BluetoothLeAdvertiser) advertiser).stopAdvertising((AdvertiseCallback) callback);
        } catch (RuntimeException exception) {
            Log.w(LogTag, "Could not stop plugin advertisement: " + exception.getMessage());
        }
    }

    private static Object readField(Object target, String fieldName) {
        try {
            Field field = target.getClass().getDeclaredField(fieldName);
            field.setAccessible(true);
            return field.get(target);
        } catch (Exception exception) {
            Log.w(LogTag, "Field " + fieldName + " unavailable: " + exception.getMessage());
            return null;
        }
    }

    /** Routes the error through the plugin's Unity message channel so it reaches the C# error callback. */
    private static void reportError(String message) {
        Log.e(LogTag, message);
        try {
            Class<?> pluginClass = Class.forName(PluginClassName);
            Method sendMethod = pluginClass.getMethod(PluginSendMethod, String.class);
            sendMethod.invoke(null, ErrorPrefix + message);
        } catch (Exception exception) {
            Log.w(LogTag, "Could not report error to Unity: " + exception.getMessage());
        }
    }
}
