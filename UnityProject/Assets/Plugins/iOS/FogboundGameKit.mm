// Fogbound Casebook — Game Center achievements bridge (C#: Fogbound.Services.GameCenterAchievements).
// Unity's Social API is deprecated in Unity 6, so the game talks to GameKit directly. GameKit.framework and the Game
// Center capability are added to the Xcode project by Fogbound.EditorTools.GameCenterIosStep.
#import <Foundation/Foundation.h>
#import <GameKit/GameKit.h>
#import <UIKit/UIKit.h>

extern UIViewController* UnityGetGLViewController(void);

static NSMutableArray<NSString*>* gPending;

static void ReportNow(NSString* identifier)
{
    GKAchievement* achievement = [[GKAchievement alloc] initWithIdentifier:identifier];
    achievement.percentComplete = 100.0;
    achievement.showsCompletionBanner = YES;
    [GKAchievement reportAchievements:@[achievement] withCompletionHandler:^(NSError* error) {
        if (error != nil) NSLog(@"[achievements] Game Center rejected %@: %@", identifier, error.localizedDescription);
    }];
}

static void FlushPending(void)
{
    if (gPending == nil) return;
    for (NSString* identifier in gPending) ReportNow(identifier);
    [gPending removeAllObjects];
}

extern "C" {

void FBGameKit_Authenticate(void)
{
    if (gPending == nil) gPending = [NSMutableArray array];
    GKLocalPlayer* player = [GKLocalPlayer localPlayer];
    player.authenticateHandler = ^(UIViewController* viewController, NSError* error) {
        if (viewController != nil)
        {
            [UnityGetGLViewController() presentViewController:viewController animated:YES completion:nil];
            return;
        }
        if ([GKLocalPlayer localPlayer].isAuthenticated) FlushPending();
        else if (error != nil) NSLog(@"[achievements] Game Center sign-in unavailable: %@", error.localizedDescription);
    };
}

void FBGameKit_Report(const char* identifier)
{
    if (identifier == NULL) return;
    NSString* ident = [NSString stringWithUTF8String:identifier];
    if ([GKLocalPlayer localPlayer].isAuthenticated)
    {
        ReportNow(ident);
        return;
    }
    if (gPending == nil) gPending = [NSMutableArray array];
    if (![gPending containsObject:ident]) [gPending addObject:ident];
}

}
