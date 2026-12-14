using UnityEngine;

public static class ArrayExtension
{
    public static T Random<T>(this T[] array)
    {
        int max = array.Length;
        return array[UnityEngine.Random.Range(0, max)];
    }
}
