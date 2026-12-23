// Fogbound Casebook — system share sheet (C#: Fogbound.Services.NativeShare). UIKit only; nothing is stored or sent
// by the game itself.
#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>

extern UIViewController* UnityGetGLViewController(void);

extern "C" {

void FBShare_Open(const char* text, const char* imagePath)
{
    NSMutableArray* items = [NSMutableArray array];
    if (text != NULL && strlen(text) > 0) [items addObject:[NSString stringWithUTF8String:text]];
    if (imagePath != NULL)
    {
        UIImage* image = [UIImage imageWithContentsOfFile:[NSString stringWithUTF8String:imagePath]];
        if (image != nil) [items addObject:image];
    }
    UIViewController* host = UnityGetGLViewController();
    if (items.count == 0 || host == nil || host.presentedViewController != nil) return;

    UIActivityViewController* sheet = [[UIActivityViewController alloc] initWithActivityItems:items applicationActivities:nil];
    // "Save Image" needs a photo-library usage text the game does not have; iOS ends the app without it.
    sheet.excludedActivityTypes = @[UIActivityTypeSaveToCameraRoll, UIActivityTypeAssignToContact];
    // iPad shows the sheet as a popover and crashes without an anchor.
    UIPopoverPresentationController* popover = sheet.popoverPresentationController;
    if (popover != nil)
    {
        popover.sourceView = host.view;
        popover.sourceRect = CGRectMake(CGRectGetMidX(host.view.bounds), CGRectGetMidY(host.view.bounds), 1, 1);
        popover.permittedArrowDirections = 0;
    }
    [host presentViewController:sheet animated:YES completion:nil];
}

}
