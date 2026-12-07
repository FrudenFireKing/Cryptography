using System.Collections.Generic;
using System.Numerics;

namespace CryptoLab4.PrimitiveRoots;

/// <summary>
/// Элементарная теория чисел, необходимая для поиска первообразных корней:
/// разложение на множители, функция Эйлера и быстрое возведение в степень
/// по модулю (двоичный алгоритм, реализованный самостоятельно).
/// </summary>
public static class NumberTheory
{
    /// <summary>
    /// Разложение числа на простые множители пробными делениями до корня.
    /// Возвращает пары (простое, степень) в порядке возрастания простых.
    /// Для n &lt;= 10^5 работает мгновенно.
    /// </summary>
    public static List<(long Prime, int Power)> Factorize(long n)
    {
        var factors = new List<(long Prime, int Power)>();
        if (n <= 1)
        {
            return factors;
        }

        int power = 0;
        while (n % 2 == 0)
        {
            n /= 2;
            power++;
        }
        if (power > 0)
        {
            factors.Add((2, power));
        }

        for (long d = 3; d * d <= n; d += 2)
        {
            power = 0;
            while (n % d == 0)
            {
                n /= d;
                power++;
            }
            if (power > 0)
            {
                factors.Add((d, power));
            }
        }

        if (n > 1)
        {
            factors.Add((n, 1)); // оставшийся простой делитель, больший корня из исходного n
        }
        return factors;
    }

    /// <summary>Функция Эйлера phi(n): количество чисел в [1..n], взаимно простых с n.</summary>
    public static long EulerPhi(long n)
    {
        if (n <= 1)
        {
            return 1;
        }

        long result = n;
        foreach ((long prime, _) in Factorize(n))
        {
            result = result / prime * (prime - 1);
        }
        return result;
    }

    /// <summary>Проверка простоты пробными делениями (для чисел до 10^12 и внутри тестов).</summary>
    public static bool IsPrime(long n)
    {
        if (n < 2)
        {
            return false;
        }
        if (n % 2 == 0)
        {
            return n == 2;
        }
        for (long d = 3; d * d <= n; d += 2)
        {
            if (n % d == 0)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>НОД алгоритмом Евклида.</summary>
    public static long Gcd(long a, long b)
    {
        while (b != 0)
        {
            (a, b) = (b, a % b);
        }
        return a;
    }

    /// <summary>
    /// Двоичное возведение в степень по модулю для 64-битных чисел.
    /// Применяется в задании 1 при n &lt;= 10^5: промежуточные произведения
    /// не превышают (10^5 - 1)^2, что заведомо меньше 2^63.
    /// </summary>
    public static long ModPow(long value, long exponent, long modulus)
    {
        if (modulus <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(modulus));
        }
        if (modulus == 1)
        {
            return 0;
        }

        long result = 1;
        value %= modulus;
        while (exponent > 0)
        {
            if ((exponent & 1) != 0)
            {
                result = result * value % modulus;
            }
            value = value * value % modulus;
            exponent >>= 1;
        }
        return result;
    }

    /// <summary>
    /// Двоичное возведение в степень по модулю для чисел произвольной длины.
    /// Используется в протоколе Диффи–Хеллмана (задание 2); реализовано
    /// самостоятельно, готовые реализации не применяются.
    /// </summary>
    public static BigInteger ModPow(BigInteger value, BigInteger exponent, BigInteger modulus)
    {
        if (modulus <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(modulus));
        }
        if (modulus == BigInteger.One)
        {
            return BigInteger.Zero;
        }

        BigInteger result = BigInteger.One;
        value %= modulus;
        while (exponent > 0)
        {
            if (!exponent.IsEven)
            {
                result = result * value % modulus;
            }
            value = value * value % modulus;
            exponent >>= 1;
        }
        return result;
    }
}
