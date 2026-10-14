using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Remote load root for content packs. Addressables evaluates "{Fogbound.Runtime.PackPaths.CdnBase}" in the remote
    /// load path at runtime, so this one value comes from Remote Config <c>cdn_base</c> at boot.
    /// DECISION: a static is required by Addressables' path evaluation (the only static besides ServiceLocator).
    /// </summary>
    public static class PackPaths
    {
        public const string RemoteConfigKey = "cdn_base";
        public const string DefaultCdnBase = "https://cdn.REPLACE_WITH_DOMAIN/fogbound";

        public static string CdnBase { get; set; } = DefaultCdnBase;

        public static string Label(string packId) => "pack:" + packId;
    }

    /// <summary>
    /// Downloads a pack's Addressables bundles (case JSON + art, label "pack:&lt;id&gt;") with progress, then registers its
    /// cases and sprites. Addressables caches bundles on device, so an installed pack works offline afterwards.
    /// Chapter 1 and the Morning Edition are never in a pack.
    /// </summary>
    public sealed class PackInstaller
    {
        private readonly CaseRepository _cases;
        private readonly ArtCatalog _art;
        private readonly HashSet<string> _installed = new HashSet<string>();

        public PackInstaller(CaseRepository cases, ArtCatalog art)
        {
            _cases = cases;
            _art = art;
        }

        public bool IsInstalled(string packId) => _installed.Contains(packId);

        /// <summary>Progress 0..1 of the current install of <paramref name="packId"/>, for the UI.</summary>
        public event Action<string, float> Progress;

        public async Awaitable<bool> Install(string packId, CancellationToken ct)
        {
            if (_installed.Contains(packId)) return true;
            var label = PackPaths.Label(packId);
            try
            {
                var size = Addressables.GetDownloadSizeAsync(label);
                await Await(size, ct);
                if (size.Status == AsyncOperationStatus.Succeeded && size.Result > 0)
                {
                    var download = Addressables.DownloadDependenciesAsync(label);
                    while (!download.IsDone)
                    {
                        Progress?.Invoke(packId, download.PercentComplete);
                        await Awaitable.NextFrameAsync(ct);
                    }
                    var ok = download.Status == AsyncOperationStatus.Succeeded;
                    Addressables.Release(download);
                    if (!ok)
                    {
                        Debug.LogWarning($"[packs] download of {packId} failed");
                        return false;
                    }
                }
                Addressables.Release(size);

                var caseCount = 0;
                foreach (var text in await LoadAll<TextAsset>(label, ct))
                {
                    _cases.RegisterPackCase(text.text);
                    caseCount++;
                }
                _art.Register(await LoadAll<Sprite>(label, ct));
                Progress?.Invoke(packId, 1f);
                if (caseCount == 0)
                {
                    Debug.LogWarning($"[packs] {packId} has no cases");
                    return false;
                }
                _installed.Add(packId);
                return true;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[packs] install of {packId} failed: {e.Message}");
                return false;
            }
        }

        private static async Awaitable<IList<T>> LoadAll<T>(string label, CancellationToken ct) where T : UnityEngine.Object
        {
            // Look the locations up first: loading a label with no assets of this type fails noisily.
            var locations = Addressables.LoadResourceLocationsAsync(label, typeof(T));
            await Await(locations, ct);
            var any = locations.Status == AsyncOperationStatus.Succeeded && locations.Result.Count > 0;
            if (!any)
            {
                Addressables.Release(locations);
                return Array.Empty<T>();
            }
            var load = Addressables.LoadAssetsAsync<T>(locations.Result, null);
            await Await(load, ct);
            Addressables.Release(locations);
            return load.Status == AsyncOperationStatus.Succeeded ? load.Result.ToList() : (IList<T>)Array.Empty<T>();
        }

        private static async Awaitable Await(AsyncOperationHandle handle, CancellationToken ct)
        {
            while (!handle.IsDone) await Awaitable.NextFrameAsync(ct);
        }

        private static async Awaitable Await<T>(AsyncOperationHandle<T> handle, CancellationToken ct)
        {
            while (!handle.IsDone) await Awaitable.NextFrameAsync(ct);
        }
    }
}
