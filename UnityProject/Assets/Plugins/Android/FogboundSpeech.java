package com.vansyson.fogbound;

import android.app.Activity;
import android.content.Intent;
import android.os.Bundle;
import android.speech.RecognitionListener;
import android.speech.RecognizerIntent;
import android.speech.SpeechRecognizer;

import java.util.ArrayList;

/**
 * Thin bridge over android.speech.SpeechRecognizer for Fogbound Casebook (C#: Fogbound.Services.NativeSpeech).
 * All recognizer calls run on the UI thread, as Android requires. Results go back through {@link Listener},
 * implemented in C# by an AndroidJavaProxy.
 */
public final class FogboundSpeech {
    public interface Listener {
        void onPartial(String text);
        void onFinal(String text);
        void onError(String code);
    }

    private SpeechRecognizer recognizer;

    public static boolean isAvailable(Activity activity) {
        return SpeechRecognizer.isRecognitionAvailable(activity);
    }

    /** @param languageTag BCP-47 tag, e.g. "vi-VN" or "en-GB". */
    public void start(final Activity activity, final String languageTag, final Listener listener) {
        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                destroyRecognizer();
                recognizer = SpeechRecognizer.createSpeechRecognizer(activity);
                recognizer.setRecognitionListener(new RecognitionListener() {
                    @Override public void onReadyForSpeech(Bundle params) { }
                    @Override public void onBeginningOfSpeech() { }
                    @Override public void onRmsChanged(float rmsdB) { }
                    @Override public void onBufferReceived(byte[] buffer) { }
                    @Override public void onEndOfSpeech() { }
                    @Override public void onEvent(int eventType, Bundle params) { }

                    @Override
                    public void onPartialResults(Bundle partialResults) {
                        String text = first(partialResults);
                        if (text != null) listener.onPartial(text);
                    }

                    @Override
                    public void onResults(Bundle results) {
                        String text = first(results);
                        listener.onFinal(text != null ? text : "");
                    }

                    @Override
                    public void onError(int error) {
                        listener.onError(errorName(error));
                    }
                });
                Intent intent = new Intent(RecognizerIntent.ACTION_RECOGNIZE_SPEECH);
                intent.putExtra(RecognizerIntent.EXTRA_LANGUAGE_MODEL, RecognizerIntent.LANGUAGE_MODEL_FREE_FORM);
                intent.putExtra(RecognizerIntent.EXTRA_LANGUAGE, languageTag);
                intent.putExtra(RecognizerIntent.EXTRA_PARTIAL_RESULTS, true);
                intent.putExtra(RecognizerIntent.EXTRA_MAX_RESULTS, 1);
                // Keep audio on the device where the recogniser supports it (privacy policy).
                intent.putExtra(RecognizerIntent.EXTRA_PREFER_OFFLINE, true);
                recognizer.startListening(intent);
            }
        });
    }

    public void stop(Activity activity) {
        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                if (recognizer != null) recognizer.stopListening();
            }
        });
    }

    public void release(Activity activity) {
        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                destroyRecognizer();
            }
        });
    }

    private void destroyRecognizer() {
        if (recognizer != null) {
            recognizer.destroy();
            recognizer = null;
        }
    }

    private static String first(Bundle bundle) {
        if (bundle == null) return null;
        ArrayList<String> list = bundle.getStringArrayList(SpeechRecognizer.RESULTS_RECOGNITION);
        return list != null && !list.isEmpty() ? list.get(0) : null;
    }

    private static String errorName(int error) {
        switch (error) {
            case SpeechRecognizer.ERROR_NO_MATCH: return "no_match";
            case SpeechRecognizer.ERROR_SPEECH_TIMEOUT: return "timeout";
            case SpeechRecognizer.ERROR_INSUFFICIENT_PERMISSIONS: return "permission";
            case SpeechRecognizer.ERROR_NETWORK:
            case SpeechRecognizer.ERROR_NETWORK_TIMEOUT: return "network";
            case SpeechRecognizer.ERROR_RECOGNIZER_BUSY: return "busy";
            case SpeechRecognizer.ERROR_AUDIO: return "audio";
            default: return "error_" + error;
        }
    }
}
