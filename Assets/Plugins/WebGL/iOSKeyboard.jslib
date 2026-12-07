mergeInto(LibraryManager.library, {

    iOS_ShowKeyboard: function (currentTextPtr, goNamePtr) {
        var currentText = UTF8ToString(currentTextPtr);
        var goName = UTF8ToString(goNamePtr);

        var el = document.getElementById('unity-ios-kboverlay');
        if (!el) {
            el = document.createElement('textarea');
            el.id = 'unity-ios-kboverlay';
            el.rows = 1;
            el.style.cssText = [
                'position:fixed','top:0','left:0','width:100%',
                'height:44px','font-size:16px','z-index:99999',
                'background:#fff','color:#000','border:none',
                'padding:8px 12px','box-sizing:border-box','outline:none',
                'border-bottom:1px solid #ccc'
            ].join(';');
            el.autocapitalize = 'none';
            el.autocorrect = 'off';
            el.spellcheck = false;
            document.body.appendChild(el);

            el.addEventListener('input', function () {
                SendMessage(goName, 'OnIOSTextChanged', el.value);
            });
            el.addEventListener('blur', function () {
                el.style.display = 'none';
                SendMessage(goName, 'OnIOSKeyboardClosed', '');
            });
        }

        el.style.display = 'block';
        el.value = currentText;
        // Delay required — iOS ignores focus() called directly inside a touch event
        setTimeout(function () { el.focus(); el.setSelectionRange(el.value.length, el.value.length); }, 80);
    },

    iOS_HideKeyboard: function () {
        var el = document.getElementById('unity-ios-kboverlay');
        if (el) { el.blur(); el.style.display = 'none'; }
    }
});
