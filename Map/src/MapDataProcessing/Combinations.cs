// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal static class Combinations
    {
        private static Dictionary<long, List<List<int>>> _combinationDictionary = new Dictionary<long, List<List<int>>>();

        // Returns C(n, k), the number of k-combinations from a set of n elements
        // (n >= 0 and 0 <= k <= n)
        internal static int GetCount(int n, int k)
        {
            return GetCombinations(n, k).Count();
        }

        // Returns the (j+1)th element of the (i+1)th k-combination of the set {0, 1, ..., n - 1}
        // (0 <= i <= C(n, k) - 1 and 0 <= j <= k - 1)
        internal static int Get(int n, int k, int i, int j)
        {
            return GetCombinations(n, k)[i][j];
        }

        private static List<List<int>> GetCombinations(int n, int k)
        {
            long key = ((long)n << 32) + (long)k;
            List<List<int>>? combinations;
            if (_combinationDictionary.TryGetValue(key, out combinations))
            {
                return combinations;
            }

            combinations = new List<List<int>>();
            if (n >= 0 && k >= 0 && k <= n)
            {
                if (k == 0)
                {
                    combinations.Add(new List<int>());
                }
                else if (k == n)
                {
                    List<int> combination = new List<int>();
                    int p;
                    for (p = 0; p < n; ++p)
                    {
                        combination.Add(p);
                    }

                    combinations.Add(combination);
                }
                else
                {
                    List<List<int>> combination0 = GetCombinations(n - 1, k - 1);

                    int p, q = combination0.Count();
                    for (p = 0; p < q; ++p)
                    {
                        List<int> combination = new List<int>(combination0[p]);
                        combination.Add(n - 1);
                        combinations.Add(combination);
                    }

                    combination0 = GetCombinations(n - 1, k);
                    q = combination0.Count();
                    for (p = 0; p < q; ++p)
                    {
                        combinations.Add(combination0[p]);
                    }
                }
            }

            _combinationDictionary.Add(key, combinations);
            return combinations;
        }
    }
}
