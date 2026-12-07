mergeInto(LibraryManager.library, {
    SafariOpenURL: function(urlPtr) {
        var url = UTF8ToString(urlPtr);
        var newTab = window.open(url, '_blank');
        if (!newTab || newTab.closed || typeof newTab.closed === 'undefined') {
            // Popup was blocked by Safari — fall back to same-tab navigation
            window.location.href = url;
        }
    }
});
