using System.Collections.Generic;
using System.Numerics;
using CryptoLab4.PrimitiveRoots;

namespace CryptoLab4.DiffieHellman;

/// <summary>
/// Тест Миллера–Рабина на простоту, реализованный самостоятельно.
///
/// Для чисел n &lt; 3.317e24 набор свидетелей {2, 3, 5, ..., 37} даёт
/// детерминированный ответ (известный результат). Для бо'льших чисел
/// свидетели выбираются псевдослучайно: вероятность принять составное
/// число за простое не превышает 4^(-rounds) на каждый раунд.
/// </summary>
public static class MillerRabin
{
    private static readonly long[] SmallBases = { 2, 3, 5, 7, 11, 13, 17, 19, 23, 29, 31, 37 };
    private static readonly BigInteger DeterministicLimit = BigInteger.Parse("3317044064679887385961981");
    private static readonly long[] SmallPrimes = { 2, 3, 5, 7, 11, 13, 17, 19, 23, 29, 31, 37, 41, 43, 47, 53, 59, 61, 67, 71, 73, 79, 83, 89, 97 };

    public static bool IsProbablePrime(BigInteger n, int rounds = 16, LabRandom? random = null)
    {
        if (n < 2)
        {
            return false;
        }
        foreach (long prime in SmallPrimes)
        {
            if (n == prime)
            {
                return true;
            }
            if (n % prime == 0)
            {
                return false;
            }
        }

        // n = d * 2^s + 1, d нечётно
        BigInteger d = n - 1;
        int s = 0;
        while (d.IsEven)
        {
            d >>= 1;
            s++;
        }

        var witnesses = new List<BigInteger>();
        foreach (long baseValue in SmallBases)
        {
            witnesses.Add(baseValue); // неявное преобразование long -> BigInteger
        }
        if (n >= DeterministicLimit)
        {
            random ??= new LabRandom();
            for (int i = 0; i < rounds; i++)
            {
                witnesses.Add(random.NextBigIntegerInRange(2, n - 2));
            }
        }

        foreach (BigInteger a in witnesses)
        {
            if (!WitnessPass(a, d, n, s))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Проверка одного свидетеля: либо a^d = 1 (mod n), либо a^(d*2^r) = n-1
    /// для некоторого r из [0..s-1]. Иначе n составное.
    /// </summary>
    private static bool WitnessPass(BigInteger a, BigInteger d, BigInteger n, int s)
    {
        BigInteger x = NumberTheory.ModPow(a, d, n);
        if (x == BigInteger.One || x == n - 1)
        {
            return true;
        }
        for (int r = 1; r < s; r++)
        {
            x = x * x % n;
            if (x == n - 1)
            {
                return true;
            }
        }
        return false;
    }
}
