#nullable enable
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace Fogbound.Services
{
    /// <summary>
    /// The phone's own share sheet. iOS shares text and pictures (Plugins/iOS/FogboundShare.mm). DECISION: Android shares
    /// text only for now: handing a picture to another app needs a file provider in the manifest, and saving it to the
    /// player's gallery without asking is not acceptable.
    /// </summary>
    public sealed class NativeShare : IShare
    {
#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void FBShare_Open(string text, string? imagePath);
        public bool Available => true;
        public bool Images => true;
#else
        // "__Internal" symbols exist only in the iOS player.
        private static void FBShare_Open(string text, string? imagePath) { }
        public bool Available => Application.platform == RuntimePlatform.Android;
        public bool Images => false;
#endif

        public Task Text(string t)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            OpenAndroid(t);
#else
            FBShare_Open(t, null);
#endif
            return Task.CompletedTask;
        }

        public Task Image(byte[] png, string t)
        {
            if (!Images) return Text(t);
            // One file, overwritten each time, in a folder the system may clear.
            var path = Path.Combine(Application.temporaryCachePath, "fogbound_share.png");
            File.WriteAllBytes(path, png);
            FBShare_Open(t, path);
            return Task.CompletedTask;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void OpenAndroid(string text)
        {
            try
            {
                using var intentClass = new AndroidJavaClass("android.content.Intent");
                using var intent = new AndroidJavaObject("android.content.Intent", intentClass.GetStatic<string>("ACTION_SEND"));
                intent.Call<AndroidJavaObject>("setType", "text/plain")?.Dispose();
                intent.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<string>("EXTRA_TEXT"), text)?.Dispose();
                using var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, null);
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                activity.Call("startActivity", chooser);
            }
            catch (AndroidJavaException e)
            {
                Debug.LogWarning($"[share] {e.Message}");
            }
        }
#endif
    }

    /// <summary>Platforms without a share sheet: the buttons stay hidden.</summary>
    public sealed class NoShare : IShare
    {
        public bool Available => false;
        public bool Images => false;
        public Task Text(string t) => Task.CompletedTask;
        public Task Image(byte[] png, string t) => Task.CompletedTask;
    }
}
