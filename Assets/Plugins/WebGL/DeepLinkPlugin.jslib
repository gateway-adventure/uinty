mergeInto(LibraryManager.library, {
    GetURLPath: function() {
        var path = window.location.search || "";
        if (path.startsWith('?')) {
            path = path.substring(1);
        }
        var bufferSize = lengthBytesUTF8(path) + 1;
        var buffer = _malloc(bufferSize);
        stringToUTF8(path, buffer, bufferSize);
        return buffer;
    }
});
