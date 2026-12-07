mergeInto(LibraryManager.library, {
  WebGLRequestClipboardPermission: function() {
    console.log("🔐 Requesting clipboard permission...");
    
    if (!navigator.clipboard || !navigator.clipboard.writeText) {
      console.warn("⚠️ Clipboard API not available");
      return;
    }
    
    navigator.clipboard.writeText("").then(function() {
      console.log("✅ Clipboard permission granted");
      navigator.clipboard.readText().then(function() {
        console.log("✅ Clipboard read permission granted");
      }).catch(function(err) {
        console.log("ℹ️ Clipboard read permission may require user action:", err);
      });
    }).catch(function(err) {
      console.warn("⚠️ Clipboard permission denied:", err);
    });
  },

  WebGLCopyToClipboard: function(textPtr) {
    var text = UTF8ToString(textPtr);
    
    if (!navigator.clipboard) {
      console.warn("⚠️ Clipboard API not available, using fallback");
      fallbackCopy(text);
      return;
    }
    
    navigator.clipboard.writeText(text).then(function() {
      console.log("✅ Copied to clipboard");
    }).catch(function(err) {
      console.warn("⚠️ Clipboard copy failed, using fallback:", err);
      fallbackCopy(text);
    });
    
    function fallbackCopy(text) {
      var textArea = document.createElement("textarea");
      textArea.value = text;
      textArea.style.position = "fixed";
      textArea.style.top = "0";
      textArea.style.left = "0";
      textArea.style.width = "2em";
      textArea.style.height = "2em";
      textArea.style.padding = "0";
      textArea.style.border = "none";
      textArea.style.outline = "none";
      textArea.style.boxShadow = "none";
      textArea.style.background = "transparent";
      document.body.appendChild(textArea);
      textArea.focus();
      textArea.select();
      
      try {
        var successful = document.execCommand('copy');
        console.log(successful ? "✅ Fallback copy successful" : "❌ Fallback copy failed");
      } catch (err) {
        console.error("❌ Fallback copy error:", err);
      }
      
      document.body.removeChild(textArea);
    }
  },

  WebGLPasteFromClipboard: function(gameObjectPtr, callbackPtr) {
    var gameObjectName = UTF8ToString(gameObjectPtr);
    var callbackName = UTF8ToString(callbackPtr);
    
    if (!navigator.clipboard || !navigator.clipboard.readText) {
      console.warn("⚠️ Clipboard read API not available, using fallback");
      fallbackPaste();
      return;
    }
    
    navigator.clipboard.readText().then(function(text) {
      SendMessage(gameObjectName, callbackName, text);
      console.log("✅ Pasted from clipboard");
    }).catch(function(err) {
      console.warn("⚠️ Clipboard paste failed, using fallback:", err);
      fallbackPaste();
    });
    
    function fallbackPaste() {
      var textArea = document.createElement("textarea");
      textArea.style.position = "fixed";
      textArea.style.top = "0";
      textArea.style.left = "0";
      textArea.style.width = "2em";
      textArea.style.height = "2em";
      textArea.style.padding = "0";
      textArea.style.border = "none";
      textArea.style.outline = "none";
      textArea.style.boxShadow = "none";
      textArea.style.background = "transparent";
      document.body.appendChild(textArea);
      textArea.focus();
      
      try {
        document.execCommand('paste');
        var text = textArea.value;
        SendMessage(gameObjectName, callbackName, text);
        console.log("✅ Fallback paste successful");
      } catch (err) {
        SendMessage(gameObjectName, callbackName, "");
        console.error("❌ Fallback paste error:", err);
      }
      
      document.body.removeChild(textArea);
    }
  }
});
