using System.Collections.Generic;
using CryptoLab4.PrimitiveRoots;

namespace CryptoLab4.PrimitiveRoots;

/// <summary>
/// Задание 1: поиск всех первообразных корней из 1 в кольце вычетов Z_n.
///
/// Теорема существования (Указание 1): в Z_n существует ровно phi(phi(n))
/// первообразных корней тогда и только тогда, когда n = 2, n = 4, n = p^k
/// либо n = 2*p^k для нечётного простого p и k &gt;= 1. Для остальных n
/// первообразных корней не существует.
///
/// Критерий проверки (Указание 2): g — первообразный корень по модулю n
/// тогда и только тогда, когда gcd(g, n) = 1 и g^(phi(n)/p) != 1 (mod n)
/// для всех простых p, делящих phi(n).
///
/// Перечисление всех корней (Указание 3): если g — первообразный корень,
/// то все корни имеют вид g^i (mod n), где i в [1..phi(n)] и gcd(i, phi(n)) = 1.
/// </summary>
public static class PrimitiveRootFinder
{
    /// <summary>Существует ли в Z_n хотя бы один первообразный корень (Указание 1).</summary>
    public static bool HasPrimitiveRoots(long n)
    {
        if (n == 2 || n == 4)
        {
            return true;
        }

        List<(long Prime, int Power)> factors = NumberTheory.Factorize(n);
        if (factors.Count == 1 && factors[0].Prime != 2)
        {
            return true; // n = p^k, p нечётное простое
        }
        if (factors.Count == 2 && factors[0].Prime == 2 && factors[0].Power == 1)
        {
            return true; // n = 2 * p^k, p нечётное простое
        }
        return false;
    }

    /// <summary>
    /// Число первообразных корней в Z_n: phi(phi(n)) при существовании,
    /// иначе 0.
    /// </summary>
    public static long CountPrimitiveRoots(long n)
    {
        if (!HasPrimitiveRoots(n))
        {
            return 0;
        }
        return NumberTheory.EulerPhi(NumberTheory.EulerPhi(n));
    }

    /// <summary>
    /// Критерий первообразного корня (Указание 2): g в диапазоне [1..n-1],
    /// gcd(g, n) = 1 и g^(phi(n)/p) != 1 (mod n) для каждого простого p | phi(n).
    /// Для n = 2 диапазон простых делителей phi(2) = 1 пуст, поэтому корнем
    /// является g = 1.
    /// </summary>
    public static bool IsPrimitiveRoot(long g, long n)
    {
        if (g < 1 || g >= n || NumberTheory.Gcd(g, n) != 1)
        {
            return false;
        }

        long phi = NumberTheory.EulerPhi(n);
        foreach ((long prime, _) in NumberTheory.Factorize(phi))
        {
            if (NumberTheory.ModPow(g, phi / prime, n) == 1)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Наименьший первообразный корень по модулю n; -1, если корней не
    /// существует (условие Указания 1 нарушено).
    /// </summary>
    public static long SmallestPrimitiveRoot(long n)
    {
        if (!HasPrimitiveRoots(n))
        {
            return -1;
        }
        for (long g = 1; g < n; g++)
        {
            if (IsPrimitiveRoot(g, n))
            {
                return g;
            }
        }
        return -1;
    }

    /// <summary>
    /// Все первообразные корни из 1 в Z_n (Указание 3): множество
    /// { g^i mod n : i в [1..phi(n)], gcd(i, phi(n)) = 1 }, где g — наименьший
    /// корень. Список отсортирован по возрастанию; пуст, если корней нет.
    /// </summary>
    public static List<long> AllPrimitiveRoots(long n)
    {
        var roots = new List<long>();
        long g = SmallestPrimitiveRoot(n);
        if (g == -1)
        {
            return roots;
        }

        long phi = NumberTheory.EulerPhi(n);
        for (long i = 1; i <= phi; i++)
        {
            if (NumberTheory.Gcd(i, phi) == 1)
            {
                roots.Add(NumberTheory.ModPow(g, i, n));
            }
        }
        roots.Sort();
        return roots;
    }
}
