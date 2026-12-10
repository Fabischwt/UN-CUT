using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Uncut
{
    internal sealed class UncutCaseCatalog
    {
        internal const string ResourceFolder = "UNCUT/Cases";
        readonly List<CaseData> cases = new List<CaseData>(Cases.All);

        internal IReadOnlyList<CaseData> All => cases;

        internal CaseData Get(string id) => cases.First(data => data.id == id);

        internal static UncutCaseCatalog Load()
        {
            var catalog = new UncutCaseCatalog();
            foreach (var asset in Resources.LoadAll<TextAsset>(ResourceFolder).OrderBy(a => a.name, StringComparer.Ordinal))
            {
                if (!UncutCaseFile.TryRead(asset.text, out var data, out var error))
                {
                    Debug.LogWarning($"[UNCUT Cases] {asset.name}: {error}");
                    continue;
                }
                if (catalog.cases.Any(existing => existing.id == data.id))
                {
                    Debug.LogWarning($"[UNCUT Cases] {asset.name}: duplicate case ID '{data.id}'.");
                    continue;
                }
                catalog.cases.Add(data);
            }

            var validIds = new HashSet<string>(catalog.cases.Select(data => data.id));
            foreach (var data in catalog.cases.Skip(Cases.All.Count))
            {
                if (string.IsNullOrEmpty(data.next) || validIds.Contains(data.next)) continue;
                Debug.LogWarning($"[UNCUT Cases] {data.id}: unknown next case '{data.next}'.");
                data.next = null;
            }
            return catalog;
        }
    }
}
