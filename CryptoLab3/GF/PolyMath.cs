using System.Numerics;

using CryptoLab3.Core;

namespace CryptoLab3.GF;

/// <summary>
/// Функционал для двоичных полиномов произвольной степени над GF(2)
/// (задание к работе №3, п. 1: неприводимость и разложение на неприводимые множители).
/// </summary>
public static class PolyMath
{
    /// <summary>
    /// Проверка произвольного двоичного полинома степени n ≥ 1 на неприводимость
    /// над GF(2) по критерию Рабина:
    ///   f неприводим  ⇔  x^(2^n) ≡ x (mod f)  и  НОД(x^(2^(n/p)) − x, f) = 1
    /// для всех простых делителей p числа n.
    /// x^(2^k) mod f вычисляется k-кратным возведением в квадрат по модулю f
    /// (квадрат в GF(2)[x] — чистая битовая операция, см. GF2Poly.Square).
    /// </summary>
    public static bool IsIrreducible(GF2Poly f)
    {
        int n = f.Degree;
        if (n < 1) return false;        // 0 и константы неприводимыми не считаются
        if (n == 1) return true;        // x и x+1 неприводимы

        // условие 1: f | x^(2^n) − x
        var w = GF2Poly.X;
        for (int i = 0; i < n; i++) w = w.Square().Mod(f);
        if (!w.Equals(GF2Poly.X)) return false;

        // условие 2: для каждого простого p | n: НОД(x^(2^(n/p)) − x, f) = 1
        foreach (int p in PrimeDivisors(n))
        {
            int k = n / p;
            var g = GF2Poly.X;
            for (int i = 0; i < k; i++) g = g.Square().Mod(f);
            g = g.Xor(GF2Poly.X); // x^(2^k) − x = x^(2^k) + x
            if (!GF2Poly.Gcd(g, f).IsOne) return false;
        }
        return true;
    }

    private static IReadOnlyList<int> PrimeDivisors(int n)
    {
        var result = new List<int>();
        for (int p = 2; p * p <= n; p++)
        {
            if (n % p == 0)
            {
                result.Add(p);
                while (n % p == 0) n /= p;
            }
        }
        if (n > 1) result.Add(n);
        return result;
    }

    // ------------------------------------------------------------------ факторизация

    /// <summary>
    /// Разложение двоичного полинома произвольной степени на неприводимые
    /// множители над GF(2) с кратностями. Схема:
    ///   1) выделяется множитель x^k (конечные нули);
    ///   2) если f' = 0, то f — полный квадрат: f = g(x)^2, факторизуем √f
    ///      и удваиваем кратности;
    ///   3) иначе g = НОД(f, f') содержит кратные множители (рекурсия),
    ///      h = f / g свободно от квадратов и раскладывается алгоритмом
    ///      «различных степеней» (DDF) с до-расщеплением по следу (EDF).
    /// </summary>
    public static IReadOnlyList<(GF2Poly Factor, int Multiplicity)> Factorize(GF2Poly f)
    {
        var acc = new List<(GF2Poly, int)>();
        FactorInto(f, acc);
        // упорядочиваем: по степени, затем по значению
        return acc.OrderBy(t => t.Item1.Degree).ThenBy(t => t.Item1.ToHex(), StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static void FactorInto(GF2Poly f, List<(GF2Poly, int)> acc)
    {
        if (f.IsZero || f.Degree <= 0) return; // константы множителями не считаем

        // 1) множитель x^k
        int k = f.TrailingZeroBits;
        if (k > 0)
        {
            AddFactor(acc, GF2Poly.X, k);
            f = f.ShiftRight(k);
            if (f.IsOne) return;
        }

        // 2) f' = 0 ⇒ f — квадрат
        var d = f.Derivative();
        if (d.IsZero)
        {
            var inner = new List<(GF2Poly, int)>();
            FactorInto(f.Sqrt(), inner);
            foreach (var (factor, mult) in inner)
                AddFactor(acc, factor, 2 * mult);
            return;
        }

        // 3) отделяем свободную от квадратов часть
        var g = GF2Poly.Gcd(f, d);
        FactorInto(g, acc);                       // кратные множители — рекурсивно
        var squarefree = f.Divide(g);             // h = f / g (squarefree)
        foreach (var p in FactorSquarefree(squarefree))
            AddFactor(acc, p, 1);
    }

    /// <summary>
    /// Факторизация свободного от квадратов полинома (константный член = 1)
    /// алгоритмом различающихся степеней (distinct-degree factorization):
    /// НОД(f, x^(2^d) − x) — произведение всех неприводимых делителей степени d.
    /// </summary>
    private static List<GF2Poly> FactorSquarefree(GF2Poly f)
    {
        var result = new List<GF2Poly>();
        if (f.Degree <= 0) return result;
        if (f.Degree == 1) { result.Add(f); return result; }

        var w = GF2Poly.X.Mod(f); // x mod f
        int d = 0;
        while (true)
        {
            d++;
            w = w.Square().Mod(f);            // w = x^(2^d) mod f
            var g = GF2Poly.Gcd(f, w.Xor(GF2Poly.X));
            if (!g.IsOne)
            {
                result.AddRange(Edf(g, d));
                f = f.Divide(g);
                if (f.IsOne) return result;
            }
            // если deg f < 2(d+1), оставшийся f — неприводимый
            if (f.Degree < 2 * (d + 1))
            {
                if (f.Degree >= 1) result.Add(f);
                return result;
            }
        }
    }

    /// <summary>
    /// Расщепление произведения неприводимых полиномов одной степени d (EDF).
    /// Используется след случайного элемента:
    ///   Tr(r) = r + r² + r⁴ + … + r^(2^(d−1)) — элемент GF(2) при приведении
    /// по неприводимому делителю степени d, поэтому НОД(Tr(r), g) с вероятностью
    /// ~1/2 даёт нетривиальное расщепление (алгоритм Кантора–Цассенхауза над GF(2)).
    /// </summary>
    private static List<GF2Poly> Edf(GF2Poly g, int d)
    {
        if (g.Degree == d) return new List<GF2Poly> { g }; // уже неприводимый
        while (true)
        {
            var r = RandomPoly(g.Degree);
            var trace = GF2Poly.Zero;
            var s = r.Mod(g);
            for (int i = 0; i < d; i++)
            {
                trace = trace.Xor(s);
                s = s.Square().Mod(g);
            }
            if (trace.IsZero) continue;
            var h = GF2Poly.Gcd(trace, g);
            if (h.Degree > 0 && h.Degree < g.Degree)
            {
                var res = Edf(h, d);
                res.AddRange(Edf(g.Divide(h), d));
                return res;
            }
            var h2 = GF2Poly.Gcd(trace.Xor(GF2Poly.One), g);
            if (h2.Degree > 0 && h2.Degree < g.Degree)
            {
                var res = Edf(h2, d);
                res.AddRange(Edf(g.Divide(h2), d));
                return res;
            }
            // тривиальное расщепление — пробуем другое r (детерминированный генератор)
        }
    }

    /// <summary>Детерминированный «случайный» полином 1 ≤ deg &lt; degreeBound.</summary>
    private static GF2Poly RandomPoly(int degreeBound)
    {
        int deg = 1 + (int)(_rng.NextULong() % (ulong)Math.Max(1, degreeBound - 1));
        var words = new ulong[deg / 64 + 1];
        for (int i = 0; i < words.Length; i++) words[i] = _rng.NextULong();
        words[^1] |= 1UL << (deg % 64);            // гарантируем старший коэффициент
        words[0] |= 1;                             // гарантируем ненулевой полином
        return GF2PolyNormalize(words);
    }

    private static GF2Poly GF2PolyNormalize(ulong[] words)
    {
        // строим полином через hex (простой и безопасный путь)
        var sb = new System.Text.StringBuilder();
        sb.Append(words[^1].ToString("X"));
        for (int i = words.Length - 2; i >= 0; i--)
            sb.Append(words[i].ToString("X16"));
        return GF2Poly.ParseHex(sb.ToString());
    }

    private static readonly SimpleRandom _rng = new(0xC0FFEE1234567890UL);

    private static void AddFactor(List<(GF2Poly, int)> acc, GF2Poly factor, int extraMultiplicity)
    {
        for (int i = 0; i < acc.Count; i++)
        {
            if (acc[i].Item1.Equals(factor))
            {
                acc[i] = (factor, acc[i].Item2 + extraMultiplicity);
                return;
            }
        }
        acc.Add((factor, extraMultiplicity));
    }

    /// <summary>
    /// Контроль факторизации: произведение всех множителей в соответствующих
    /// кратностях должно совпасть с исходным полиномом, а каждый множитель —
    /// быть неприводимым. Используется в демонстрации.
    /// </summary>
    public static bool VerifyFactorization(GF2Poly f, IReadOnlyList<(GF2Poly Factor, int Multiplicity)> factors)
    {
        GF2Poly product = GF2Poly.One;
        foreach (var (factor, mult) in factors)
        {
            if (!IsIrreducible(factor)) return false;
            var pow = GF2Poly.One;
            for (int i = 0; i < mult; i++) pow = pow.Multiply(factor);
            product = product.Multiply(pow);
        }
        return product.Equals(f);
    }
}
