namespace SchoolDashboard.Algorithms;

public static class MergeSort
{
    // O(n log n), ổn định. before(a, b) = true nếu a đứng trước b
    public static List<T> Sort<T>(List<T> a, Func<T, T, bool> before)
    {
        if (a.Count <= 1) return a;
        int mid = a.Count / 2;
        var left = Sort(a.GetRange(0, mid), before);
        var right = Sort(a.GetRange(mid, a.Count - mid), before);
        var result = new List<T>(a.Count);
        int i = 0, j = 0;
        while (i < left.Count && j < right.Count)
            result.Add(before(right[j], left[i]) ? right[j++] : left[i++]);
        while (i < left.Count) result.Add(left[i++]);
        while (j < right.Count) result.Add(right[j++]);
        return result;
    }
}
