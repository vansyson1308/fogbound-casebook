// Fogbound Casebook — SFSpeechRecognizer bridge (C#: Fogbound.Services.NativeSpeech).
// Results reach Unity through UnitySendMessage on the receiver GameObject: OnSpeechPartial / OnSpeechFinal /
// OnSpeechError. Recognition runs on-device when the locale supports it (requiresOnDeviceRecognition when available).
#import <Foundation/Foundation.h>
#import <Speech/Speech.h>
#import <AVFoundation/AVFoundation.h>

extern void UnitySendMessage(const char* obj, const char* method, const char* msg);

static SFSpeechRecognizer* gRecognizer;
static SFSpeechAudioBufferRecognitionRequest* gRequest;
static SFSpeechRecognitionTask* gTask;
static AVAudioEngine* gEngine;
static NSString* gReceiver;

static void Send(const char* method, NSString* text)
{
    if (gReceiver == nil) return;
    UnitySendMessage([gReceiver UTF8String], method, [(text ?: @"") UTF8String]);
}

static void StopEngine()
{
    if (gEngine != nil && gEngine.isRunning)
    {
        [gEngine stop];
        [[gEngine inputNode] removeTapOnBus:0];
    }
    [gRequest endAudio];
}

extern "C" bool FBSpeech_IsAvailable(const char* languageTag)
{
    SFSpeechRecognizer* r = [[SFSpeechRecognizer alloc] initWithLocale:[NSLocale localeWithLocaleIdentifier:[NSString stringWithUTF8String:languageTag]]];
    return r != nil && r.isAvailable;
}

extern "C" void FBSpeech_Start(const char* languageTag, const char* receiver)
{
    gReceiver = [NSString stringWithUTF8String:receiver];
    NSString* tag = [NSString stringWithUTF8String:languageTag];
    [SFSpeechRecognizer requestAuthorization:^(SFSpeechRecognizerAuthorizationStatus status) {
        dispatch_async(dispatch_get_main_queue(), ^{
            if (status != SFSpeechRecognizerAuthorizationStatusAuthorized) { Send("OnSpeechError", @"permission"); return; }
            [[AVAudioSession sharedInstance] requestRecordPermission:^(BOOL granted) {
                dispatch_async(dispatch_get_main_queue(), ^{
                    if (!granted) { Send("OnSpeechError", @"permission"); return; }
                    NSError* err = nil;
                    AVAudioSession* session = [AVAudioSession sharedInstance];
                    [session setCategory:AVAudioSessionCategoryPlayAndRecord mode:AVAudioSessionModeMeasurement
                                 options:AVAudioSessionCategoryOptionDefaultToSpeaker | AVAudioSessionCategoryOptionMixWithOthers error:&err];
                    [session setActive:YES withOptions:AVAudioSessionSetActiveOptionNotifyOthersOnDeactivation error:&err];

                    gRecognizer = [[SFSpeechRecognizer alloc] initWithLocale:[NSLocale localeWithLocaleIdentifier:tag]];
                    if (gRecognizer == nil || !gRecognizer.isAvailable) { Send("OnSpeechError", @"unavailable"); return; }
                    gRequest = [[SFSpeechAudioBufferRecognitionRequest alloc] init];
                    gRequest.shouldReportPartialResults = YES;
                    if (@available(iOS 13, *)) {
                        if (gRecognizer.supportsOnDeviceRecognition) gRequest.requiresOnDeviceRecognition = YES;
                    }
                    gEngine = [[AVAudioEngine alloc] init];
                    AVAudioInputNode* input = [gEngine inputNode];
                    AVAudioFormat* format = [input outputFormatForBus:0];
                    [input installTapOnBus:0 bufferSize:1024 format:format block:^(AVAudioPCMBuffer* buffer, AVAudioTime* when) {
                        [gRequest appendAudioPCMBuffer:buffer];
                    }];
                    [gEngine prepare];
                    if (![gEngine startAndReturnError:&err]) { Send("OnSpeechError", @"audio"); return; }
                    gTask = [gRecognizer recognitionTaskWithRequest:gRequest resultHandler:^(SFSpeechRecognitionResult* result, NSError* error) {
                        if (result != nil)
                        {
                            NSString* text = result.bestTranscription.formattedString;
                            Send(result.isFinal ? "OnSpeechFinal" : "OnSpeechPartial", text);
                        }
                        if (error != nil && (result == nil || !result.isFinal)) Send("OnSpeechError", @"no_match");
                        if (error != nil || (result != nil && result.isFinal)) StopEngine();
                    }];
                });
            }];
        });
    }];
}

extern "C" void FBSpeech_Stop()
{
    dispatch_async(dispatch_get_main_queue(), ^{ StopEngine(); });
}
