#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>

extern "C" {
    void _iOSCopyToClipboard(const char* text) {
        if (text == NULL) {
            return;
        }
        
        UIPasteboard *pasteboard = [UIPasteboard generalPasteboard];
        NSString *nsText = [NSString stringWithUTF8String:text];
        pasteboard.string = nsText;
    }
    
    bool _iOSHasClipboardContent() {
        UIPasteboard *pasteboard = [UIPasteboard generalPasteboard];
        
        if (@available(iOS 10.0, *)) {
            return [pasteboard hasStrings];
        } else {
            return pasteboard.string != nil && pasteboard.string.length > 0;
        }
    }
    
    const char* _iOSPasteFromClipboard() {
        UIPasteboard *pasteboard = [UIPasteboard generalPasteboard];
        
        if (@available(iOS 10.0, *)) {
            if ([pasteboard hasStrings]) {
                NSString *text = pasteboard.string;
                if (text != nil && text.length > 0) {
                    return strdup([text UTF8String]);
                }
            }
        } else {
            NSString *text = pasteboard.string;
            if (text != nil && text.length > 0) {
                return strdup([text UTF8String]);
            }
        }
        
        return strdup("");
    }
}
