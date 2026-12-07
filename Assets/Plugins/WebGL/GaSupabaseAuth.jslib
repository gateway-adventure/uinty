// Supabase Auth helpers for the GAAPP WebGL build.
// - Session persistence in window.localStorage (same-origin only).
// - OAuth / email-confirmation callback parsing (PKCE "code", errors, implicit tokens),
//   which also strips those parameters from the address bar so they are not bookmarked or shared.
// - Same-tab navigation for the OAuth redirect (avoids popup blockers, esp. Safari).
mergeInto(LibraryManager.library, {

    GaAuth_StorageSet: function (keyPtr, valuePtr) {
        try {
            window.localStorage.setItem(UTF8ToString(keyPtr), UTF8ToString(valuePtr));
            return 1;
        } catch (e) {
            return 0;
        }
    },

    GaAuth_StorageGet: function (keyPtr) {
        var value = null;
        try {
            value = window.localStorage.getItem(UTF8ToString(keyPtr));
        } catch (e) {
            value = null;
        }
        if (value === null) {
            return 0;
        }
        var size = lengthBytesUTF8(value) + 1;
        var buffer = _malloc(size);
        stringToUTF8(value, buffer, size);
        return buffer;
    },

    GaAuth_StorageRemove: function (keyPtr) {
        try {
            window.localStorage.removeItem(UTF8ToString(keyPtr));
        } catch (e) {
        }
    },

    // Returns a JSON object with any auth callback parameters found in the query or hash,
    // or null when there are none. Found parameters are removed from the URL.
    GaAuth_ConsumeCallback: function () {
        var authKeys = [
            "code", "error", "error_code", "error_description",
            "access_token", "refresh_token", "expires_in", "expires_at",
            "token_type", "type", "provider_token", "provider_refresh_token"
        ];
        var queryParams = new URLSearchParams((window.location.search || "").substring(1));
        var hashParams = new URLSearchParams((window.location.hash || "").substring(1));
        var found = {};
        var hasAny = false;

        authKeys.forEach(function (key) {
            var value = queryParams.get(key);
            if (value === null) {
                value = hashParams.get(key);
            }
            if (value !== null) {
                found[key] = value;
                hasAny = true;
            }
            queryParams.delete(key);
            hashParams.delete(key);
        });

        if (!hasAny) {
            return 0;
        }

        var remainingQuery = queryParams.toString();
        var remainingHash = hashParams.toString();
        var cleanUrl = window.location.pathname +
            (remainingQuery ? "?" + remainingQuery : "") +
            (remainingHash ? "#" + remainingHash : "");
        try {
            window.history.replaceState(null, document.title, cleanUrl);
        } catch (e) {
        }

        var json = JSON.stringify(found);
        var size = lengthBytesUTF8(json) + 1;
        var buffer = _malloc(size);
        stringToUTF8(json, buffer, size);
        return buffer;
    },

    GaAuth_NavigateSameTab: function (urlPtr) {
        window.location.assign(UTF8ToString(urlPtr));
    }
});
