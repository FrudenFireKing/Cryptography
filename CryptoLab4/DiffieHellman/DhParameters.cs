using System.Numerics;
using CryptoLab4.PrimitiveRoots;

namespace CryptoLab4.DiffieHellman;

/// <summary>Параметры протокола Диффи–Хеллмана: модуль p и основание g.</summary>
public sealed class DhParameters
{
    public DhParameters(BigInteger p, BigInteger g)
    {
        P = p;
        G = g;
    }

    /// <summary>Безопасное простое p = 2q + 1, где q — простое.</summary>
    public BigInteger P { get; }

    /// <summary>Первообразный корень (образующая) по модулю p.</summary>
    public BigInteger G { get; }

    /// <summary>q = (p - 1) / 2.</summary>
    public BigInteger Q => (P - 1) / 2;

    /// <summary>
    /// Демонстрационные параметры по умолчанию: безопасное простое p длиной
    /// 256 бит. Проверено отдельно: p и q = (p-1)/2 просты, а наименьший
    /// первообразный корень по модулю p равен g = 2, то есть
    /// 2^q = p - 1 (mod p) и 2^2 != 1 (mod p).
    /// </summary>
    public static DhParameters Default { get; } = new(
        BigInteger.Parse("83417862089842061911805235665782397212864749135570433677227155749138899345123"),
        new BigInteger(2));

    /// <summary>
    /// Генерация нового безопасного простого p = 2q + 1 заданной битовой
    /// длины тестом Миллера–Рабина (для демонстрации; в промышленных
    /// системах используются стандартизованные группы, например RFC 3526).
    /// </summary>
    public static DhParameters GenerateSafePrime(int bits, LabRandom random)
    {
        while (true)
        {
            BigInteger q = random.NextBigIntegerInRange(
                BigInteger.One << (bits - 2), (BigInteger.One << (bits - 1)) - 1);
            if (!q.IsEven && MillerRabin.IsProbablePrime(q))
            {
                BigInteger p = 2 * q + 1;
                if (p.GetBitLength() == bits && MillerRabin.IsProbablePrime(p))
                {
                    BigInteger g = FindSmallestGenerator(p);
                    if (g > 0)
                    {
                        return new DhParameters(p, g);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Наименьшая образующая (первообразный корень) по модулю безопасного
    /// простого p = 2q + 1. Для безопасного простого делители phi(p) = 2q —
    /// это 2 и q, поэтому g — первообразный корень тогда и только тогда,
    /// когда g^q = p - 1 (mod p) (следовательно g^((p-1)/2) != 1) и g^2 != 1
    /// (mod p). Возвращает -1, если образующая не найдена (не должна
    /// происходить для безопасного простого).
    /// </summary>
    public static BigInteger FindSmallestGenerator(BigInteger p)
    {
        BigInteger q = (p - 1) / 2;
        for (BigInteger g = 2; g < 100000; g++)
        {
            if (NumberTheory.ModPow(g, q, p) == p - 1 && NumberTheory.ModPow(g, 2, p) != 1)
            {
                return g;
            }
        }
        return BigInteger.MinusOne;
    }
}
