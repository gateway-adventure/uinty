mergeInto(LibraryManager.library, {
    OpenFileDialog: function(gameObjectNamePtr, functionNamePtr) {

        var gameObjectName = UTF8ToString(gameObjectNamePtr);
        var functionName = UTF8ToString(functionNamePtr);

        const MAX_SIZE = 1024;      // Maximum width or height
     

        var input = document.createElement("input");
        input.type = "file";
        input.accept = "image/*";
        input.style.display = "none";

        // Must be attached to the DOM before clicking — browsers block detached file inputs
        document.body.appendChild(input);

        var cleanup = function() {
            if (input.parentNode) {
                document.body.removeChild(input);
            }
        };

        // Handle user cancelling the dialog without selecting a file
        input.addEventListener("cancel", function() {
            cleanup();
            SendMessage(gameObjectName, functionName, "");
        });

        input.onchange = function(event) {

            var file = event.target.files[0];

            cleanup();

            if (!file) {
                SendMessage(gameObjectName, functionName, "");
                return;
            }

            var reader = new FileReader();

            reader.onload = function(e) {

                var img = new Image();

                img.onload = function() {

                    var width = img.width;
                    var height = img.height;

                    // Preserve aspect ratio
                    if (width > height) {
                        if (width > MAX_SIZE) {
                            height = Math.round(height * MAX_SIZE / width);
                            width = MAX_SIZE;
                        }
                    } else {
                        if (height > MAX_SIZE) {
                            width = Math.round(width * MAX_SIZE / height);
                            height = MAX_SIZE;
                        }
                    }

                    var canvas = document.createElement("canvas");
                    canvas.width = width;
                    canvas.height = height;

                    var ctx = canvas.getContext("2d");
                    ctx.imageSmoothingEnabled = true;
                    ctx.imageSmoothingQuality = "high";
                    ctx.drawImage(img, 0, 0, width, height);

                    // Convert to compressed png
                    var dataURL = canvas.toDataURL("image/png");
                    var base64 = dataURL.split(",")[1];

                    console.log("Original: " + img.width + "x" + img.height);
                    console.log("Resized : " + width + "x" + height);
                    console.log("Base64 length: " + base64.length);

                    SendMessage(gameObjectName, functionName, base64);
                };

                img.onerror = function() {
                    console.error("Failed to decode image.");
                    SendMessage(gameObjectName, functionName, "");
                };

                img.src = e.target.result;
            };

            reader.onerror = function() {
                SendMessage(gameObjectName, functionName, "");
            };

            reader.readAsDataURL(file);
        };

        input.click();
    },

    FocusCanvas: function() {
        if (typeof Module !== 'undefined' && Module.canvas) {
            Module.canvas.focus();
        }
    }
});
