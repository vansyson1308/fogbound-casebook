using System.Collections.Generic;
using UnityEngine;

namespace Fogbound.Runtime
{
    /// <summary>Clones an inactive template child into a container (lists of cards, chips, transcript lines).</summary>
    public static class UiList
    {
        /// <summary>Destroys every child except the template(s).</summary>
        public static void Clear(Transform container, params GameObject[] keep)
        {
            var keepSet = new HashSet<GameObject>(keep);
            for (var i = container.childCount - 1; i >= 0; i--)
            {
                var child = container.GetChild(i).gameObject;
                if (keepSet.Contains(child)) continue;
                child.SetActive(false);
                Object.Destroy(child);
            }
        }

        public static T Add<T>(T template, Transform container, string name) where T : Component
        {
            var item = Object.Instantiate(template, container, false);
            item.name = name;
            item.gameObject.SetActive(true);
            return item;
        }
    }
}
