mergeInto(LibraryManager.library, {
    // Debounced, non-overlapping FS.syncfs: rapid calls collapse into one sync,
    // and any request made while a sync is running triggers another sync afterwards
    // so no write is ever lost.
    SyncFilesystem: function () {
        var SYNC_DEBOUNCE_MS = 250;

        if (!Module.gaappFsSync) {
            var state = { isSyncing: false, isPending: false, timer: null };

            state.run = function () {
                state.isSyncing = true;
                state.isPending = false;
                FS.syncfs(false, function (err) {
                    if (err) { console.error("FS.syncfs error:", err); }
                    state.isSyncing = false;
                    if (state.isPending) { state.schedule(); }
                });
            };

            state.schedule = function () {
                if (state.timer) { clearTimeout(state.timer); }
                state.timer = setTimeout(function () {
                    state.timer = null;
                    if (state.isSyncing) { state.isPending = true; return; }
                    state.run();
                }, SYNC_DEBOUNCE_MS);
            };

            Module.gaappFsSync = state;
        }

        var sync = Module.gaappFsSync;
        if (sync.isSyncing) { sync.isPending = true; }
        else { sync.schedule(); }
    },
});
