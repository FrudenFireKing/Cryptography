using System.Diagnostics;
using System.Numerics;
using System.Text;
using CryptoLab4.Core;
using CryptoLab4.Demo;
using CryptoLab4.DiffieHellman;
using CryptoLab4.PrimitiveRoots;

namespace CryptoLab4;

/// <summary>
/// Лабораторная работа №4: первообразные корни из 1 в Z_n и протокол
/// Диффи–Хеллмана для разделения ключей DES/Rijndael.
///
/// Режимы запуска:
///   dotnet run                 — оба задания с самопроверками;
///   dotnet run -- roots 25     — все первообразные корни по модулю 25;
///   dotnet run -- --genprime   — задание 2 с генерацией нового безопасного простого.
/// Аргумент "dh-peer" используется программой для дочернего процесса
/// (вторая сторона протокола) и вручную не вызывается.
/// </summary>
public static class Program
{
    private const long SweepLimit = 100_000;

    public static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        if (args.Length >= 1 && args[0] == "dh-peer")
        {
            return RunDhPeer();
        }
        if (args.Length >= 2 && args[0] == "roots" && long.TryParse(args[1], out long onlyN))
        {
            return RunRootsFor(onlyN);
        }

        bool generatePrime = args.Contains("--genprime");

        DemoTask1();
        DemoTask2(generatePrime);

        Console.WriteLine();
        Console.WriteLine("Все проверки выполнены успешно.");
        return 0;
    }

    // ------------------------------------------------------------------
    // Задание 1: первообразные корни
    // ------------------------------------------------------------------

    private static void DemoTask1()
    {
        Console.WriteLine("=== Задание 1. Все первообразные корни из 1 в Z_n ===");
        Console.WriteLine();

        Console.WriteLine("1.1. Вычисление всех первообразных корней для показательных n");
        Console.WriteLine("     (корни найдены перечислением по Указанию 3 и каждый проверен");
        Console.WriteLine("      критерием Указания 2; число корней сверено с phi(phi(n))):");
        long[] samples = { 2, 3, 4, 7, 8, 9, 10, 11, 12, 14, 15, 16, 18, 22, 23, 24, 25, 26, 27, 34, 49, 50, 54, 98, 100, 121, 125, 242, 250, 343, 625 };
        foreach (long n in samples)
        {
            long phi = NumberTheory.EulerPhi(n);
            long expected = PrimitiveRootFinder.CountPrimitiveRoots(n);
            List<long> roots = PrimitiveRootFinder.AllPrimitiveRoots(n);

            Check.That(roots.Count == expected, $"n={n}: перечисление дало {roots.Count}, а phi(phi(n)) = {expected}");
            foreach (long root in roots)
            {
                Check.That(PrimitiveRootFinder.IsPrimitiveRoot(root, n), $"n={n}: элемент {root} не удовлетворяет критерию Указания 2");
            }

            if (roots.Count == 0)
            {
                Console.WriteLine($"  n = {n,6} ({DescribeForm(n)}): phi(n) = {phi,4}, первообразных корней нет");
            }
            else
            {
                Console.WriteLine($"  n = {n,6} ({DescribeForm(n)}): phi(n) = {phi,4}, корней phi(phi(n)) = {expected}: {Join(roots, 14)}");
            }
        }

        Console.WriteLine();
        Console.WriteLine("1.2. Перекрёстная проверка для всех n <= 500: множества корней, найденные");
        Console.WriteLine("     критерием Указания 2 и прямым вычислением порядка каждого элемента,");
        Console.WriteLine("     обязаны совпадать:");
        int mismatches = 0;
        for (long n = 2; n <= 500; n++)
        {
            long phi = NumberTheory.EulerPhi(n);
            var byOrder = new SortedSet<long>();
            for (long g = 1; g < n; g++)
            {
                if (NumberTheory.Gcd(g, n) == 1 && OrderByPhiDivision(g, n, phi) == phi)
                {
                    byOrder.Add(g);
                }
            }
            List<long> byCriterion = PrimitiveRootFinder.AllPrimitiveRoots(n);
            if (!byOrder.SetEquals(byCriterion))
            {
                mismatches++;
            }
        }
        Check.That(mismatches == 0, $"перекрёстная проверка дала {mismatches} расхождений");
        Console.WriteLine("  [OK] расхождений нет: критерий эквивалентен прямому вычислению порядка");

        Console.WriteLine();
        Console.WriteLine($"1.3. Полный проход по всем n <= {SweepLimit} (демонстрация из задания):");
        var stopwatch = Stopwatch.StartNew();
        long withRoots = 0;
        long totalRoots = 0;
        long maxSmallest = 0;
        long maxSmallestN = 0;
        int enumerated = 0;
        long bigSampleCounter = 0;
        for (long n = 2; n <= SweepLimit; n++)
        {
            if (!PrimitiveRootFinder.HasPrimitiveRoots(n))
            {
                continue; // теорема Указания 1: корней нет, перебор не тратим
            }
            withRoots++;
            long smallest = PrimitiveRootFinder.SmallestPrimitiveRoot(n);
            Check.That(smallest != -1, $"n={n}: теорема обещает корни, наименьший не найден");
            long count = PrimitiveRootFinder.CountPrimitiveRoots(n);
            totalRoots += count;
            if (smallest > maxSmallest)
            {
                maxSmallest = smallest;
                maxSmallestN = n;
            }

            if (count <= 512)
            {
                VerifyEnumeration(n, smallest, count);
                enumerated++;
            }
            else if (bigSampleCounter++ % 100 == 0)
            {
                VerifyEnumeration(n, smallest, count);
                enumerated++;
            }
        }
        stopwatch.Stop();
        Console.WriteLine($"  Чисел n <= 100000, имеющих первообразные корни: {withRoots}");
        Console.WriteLine($"  Суммарное число корней (сумма phi(phi(n)) по этим n): {totalRoots}");
        Console.WriteLine($"  Максимальный наименьший корень: {maxSmallest} (достигается при n = {maxSmallestN})");
        Console.WriteLine($"  Полное перечисление с проверкой каждого корня выполнено для {enumerated} значений n");
        Console.WriteLine($"  Время полного прохода: {stopwatch.Elapsed.TotalSeconds:F2} c");

        Console.WriteLine();
        Console.WriteLine("1.4. Почему у отдельных n корней нет, хотя phi(phi(n)) > 0:");
        ExplainAbsence(12);
        ExplainAbsence(24);
        ExplainAbsence(100);
        Console.WriteLine("  Форма n должна быть 2, 4, p^k или 2*p^k — иначе порядок любого");
        Console.WriteLine("  элемента строго меньше phi(n) (показатель Кармайкла < phi(n)).");
    }

    private static void VerifyEnumeration(long n, long smallest, long count)
    {
        List<long> roots = PrimitiveRootFinder.AllPrimitiveRoots(n);
        Check.That(roots.Count == count, $"n={n}: перечисление дало {roots.Count}, формула phi(phi(n)) = {count}");
        Check.That(roots.Count == 0 || roots[0] == smallest, $"n={n}: наименьший элемент перечисления не совпал с наименьшим корнем");
        foreach (long root in roots)
        {
            Check.That(PrimitiveRootFinder.IsPrimitiveRoot(root, n), $"n={n}: {root} не удовлетворяет критерию Указания 2");
        }
    }

    private static void ExplainAbsence(long n)
    {
        long inner = NumberTheory.EulerPhi(n);
        Console.WriteLine($"  n = {n} ({DescribeForm(n)}): phi(n) = {inner}, phi(phi(n)) = {NumberTheory.EulerPhi(inner)}, но корней нет");
    }

    private static string DescribeForm(long n)
    {
        if (n == 2)
        {
            return "n = 2";
        }
        if (n == 4)
        {
            return "n = 4";
        }
        List<(long Prime, int Power)> factors = NumberTheory.Factorize(n);
        if (factors.Count == 1)
        {
            return $"p^k, p = {factors[0].Prime}, k = {factors[0].Power}";
        }
        if (factors.Count == 2 && factors[0].Prime == 2 && factors[0].Power == 1)
        {
            return $"2*p^k, p = {factors[1].Prime}, k = {factors[1].Power}";
        }
        return "форма не допускает корней";
    }

    /// <summary>Порядок элемента: начинаем с phi(n) и делим на простые, пока g^(order/p) = 1.</summary>
    private static long OrderByPhiDivision(long g, long n, long phi)
    {
        long order = phi;
        foreach ((long prime, _) in NumberTheory.Factorize(phi))
        {
            while (order % prime == 0 && NumberTheory.ModPow(g, order / prime, n) == 1)
            {
                order /= prime;
            }
        }
        return order;
    }

    private static string Join(List<long> values, int maxShown)
    {
        string head = string.Join(", ", values.Take(maxShown));
        return values.Count <= maxShown ? head : $"{head}, ... (всего {values.Count})";
    }

    // ------------------------------------------------------------------
    // Задание 2: протокол Диффи–Хеллмана между двумя процессами
    // ------------------------------------------------------------------

    private static void DemoTask2(bool generatePrime)
    {
        Console.WriteLine();
        Console.WriteLine("=== Задание 2. Протокол Диффи–Хеллмана между двумя процессами ===");
        Console.WriteLine();

        DhParameters parameters = generatePrime
            ? DhParameters.GenerateSafePrime(256, new LabRandom())
            : DhParameters.Default;
        BigInteger p = parameters.P;
        BigInteger g = parameters.G;
        BigInteger q = parameters.Q;

        Console.WriteLine("Открытые параметры протокола:");
        Console.WriteLine($"  p = {p}");
        Console.WriteLine($"  g = {g}");
        Console.WriteLine($"  p = 2q + 1, q = {q}");
        if (generatePrime)
        {
            Console.WriteLine("  (безопасное простое сгенерировано тестом Миллера–Рабина в этой сессии)");
        }

        Check.That(MillerRabin.IsProbablePrime(p), "p не проходит тест Миллера–Рабина");
        Check.That(MillerRabin.IsProbablePrime(q), "q = (p-1)/2 не простое — p не безопасное простое");
        Check.That(NumberTheory.ModPow(g, 2, p) != 1, "g^2 = 1 (mod p), g не является образующей");
        Check.That(NumberTheory.ModPow(g, q, p) == p - 1, "g^q != p-1, g не является первообразным корнем");
        Console.WriteLine("  [OK] p — безопасное простое, g — первообразный корень по модулю p");
        Console.WriteLine("       (критерий Указания 2: простые делители phi(p) = 2q — это 2 и q)");

        // Два процесса: родительский выступает стороной A, дочерний — стороной B.
        var startInfo = new ProcessStartInfo
        {
            FileName = Environment.ProcessPath ?? throw new InvalidOperationException("Путь текущего исполняемого файла не найден"),
            Arguments = "dh-peer",
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        using Process peer = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Не удалось запустить дочерний процесс");

        try
        {
            var random = new LabRandom();
            BigInteger a = random.NextBigIntegerInRange(2, p - 2);  // закрытая экспонента стороны A
            BigInteger openA = NumberTheory.ModPow(g, a, p);        // открытый ключ A = g^a mod p

            peer.StandardInput.WriteLine($"PARAMS {p} {g}");        // открытые параметры по каналу
            // Сторона B генерирует закрытую экспоненту b и публикует B = g^b mod p:
            BigInteger openB = BigInteger.Parse(ReadPeerLine(peer, "PUB "));
            // Сторона A вычисляет общий секрет K = B^a mod p:
            BigInteger secretA = NumberTheory.ModPow(openB, a, p);
            peer.StandardInput.WriteLine($"PUB {openA}");           // сторона A публикует A = g^a mod p

            byte[] keyDesA = KeyDerivation.DeriveKey(secretA, 8);   // ключ DES: 64 бита
            byte[] keyRijA = KeyDerivation.DeriveKey(secretA, 32);  // ключ Rijndael-256: 256 бит

            // Сторона B вычисляет K = A^b mod p и сообщает свои ключи для сравнения:
            string keysLine = ReadPeerLine(peer, "KEYS ");
            string[] keyParts = keysLine.Split(' ');
            byte[] keyDesB = KeyDerivation.FromHex(keyParts[0]);
            byte[] keyRijB = KeyDerivation.FromHex(keyParts[1]);

            Console.WriteLine();
            Console.WriteLine($"Общий секрет K (одинаков у обеих сторон): {secretA}");
            Console.WriteLine($"Ключ DES (8 байт):        {KeyDerivation.ToHex(keyDesA)}");
            Console.WriteLine($"Ключ Rijndael (32 байта): {KeyDerivation.ToHex(keyRijA)}");
            Check.That(keyDesA.SequenceEqual(keyDesB), "ключи DES двух процессов не совпали");
            Check.That(keyRijA.SequenceEqual(keyRijB), "ключи Rijndael двух процессов не совпали");
            Console.WriteLine("  [OK] ключи обоих процессов совпали, хотя по каналу передавались только p, g, A, B");

            // Сторона A шифрует сообщения полученными ключами и отправляет их стороне B.
            ISymmetricCipher des = CipherAdapters.CreateDes();
            des.SetKey(keyDesA);
            byte[] ivDes = new byte[des.BlockSize];
            random.NextBytes(ivDes, des.BlockSize);
            byte[] message1 = Encoding.UTF8.GetBytes("Ключ DES доставлен по открытому каналу с помощью Диффи-Хеллмана!");
            byte[] ciphertext1 = CbcDemo.Encrypt(des, ivDes, message1);
            peer.StandardInput.WriteLine($"DESMSG {KeyDerivation.ToHex(ivDes)} {KeyDerivation.ToHex(ciphertext1)}");

            ISymmetricCipher rijndael = CipherAdapters.CreateRijndael();
            rijndael.SetKey(keyRijA);
            byte[] ivRij = new byte[rijndael.BlockSize];
            random.NextBytes(ivRij, rijndael.BlockSize);
            byte[] message2 = Encoding.UTF8.GetBytes("Rijndael-256: ключ 256 бит получен из общего секрета Диффи-Хеллмана!");
            byte[] ciphertext2 = CbcDemo.Encrypt(rijndael, ivRij, message2);
            peer.StandardInput.WriteLine($"RJMSG {KeyDerivation.ToHex(ivRij)} {KeyDerivation.ToHex(ciphertext2)}");

            byte[] decrypted1 = KeyDerivation.FromHex(ReadPeerLine(peer, "DEC1 "));
            byte[] decrypted2 = KeyDerivation.FromHex(ReadPeerLine(peer, "DEC2 "));
            Check.That(decrypted1.SequenceEqual(message1), "сообщение 1 восстановлено стороной B неверно");
            Check.That(decrypted2.SequenceEqual(message2), "сообщение 2 восстановлено стороной B неверно");
            Console.WriteLine($"  Сообщение 1 (DES-CBC, блок {des.BlockSize} байт): \"{Encoding.UTF8.GetString(decrypted1)}\"");
            Console.WriteLine($"  Сообщение 2 (Rijndael-CBC, блок {rijndael.BlockSize} байт): \"{Encoding.UTF8.GetString(decrypted2)}\"");
            Console.WriteLine("  [OK] сторона B расшифровала оба сообщения, тексты совпали с исходными");

            peer.StandardInput.WriteLine("BYE");
        }
        finally
        {
            if (!peer.HasExited)
            {
                peer.Kill(entireProcessTree: true);
            }
        }

        Console.WriteLine();
        Console.WriteLine("Наблюдатель канала видит только p, g, A и B. Чтобы получить K, ему нужно");
        Console.WriteLine("решить задачу дискретного логарифмирования — найти a из A = g^a (mod p).");
    }

    private static string ReadPeerLine(Process peer, string expectedPrefix)
    {
        string? line = peer.StandardOutput.ReadLine();
        if (line == null || !line.StartsWith(expectedPrefix, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Некорректный ответ дочернего процесса: ожидался префикс \"{expectedPrefix}\", получено \"{line ?? "<поток завершён>"}\"");
        }
        return line[expectedPrefix.Length..];
    }

    /// <summary>
    /// Дочерний процесс — сторона B протокола. Построчный ASCII-протокол
    /// через стандартные потоки: PARAMS p g / PUB B / KEYS k8 k32 /
    /// DEC1 hex / DEC2 hex / BYE.
    /// </summary>
    private static int RunDhPeer()
    {
        BigInteger p = BigInteger.Zero;
        BigInteger b = BigInteger.Zero;
        byte[] keyDes = Array.Empty<byte>();
        byte[] keyRij = Array.Empty<byte>();
        ISymmetricCipher des = CipherAdapters.CreateDes();
        ISymmetricCipher rijndael = CipherAdapters.CreateRijndael();
        var random = new LabRandom();

        string? line;
        while ((line = Console.ReadLine()) != null)
        {
            string[] parts = line.Split(' ');
            switch (parts[0])
            {
                case "PARAMS":
                {
                    p = BigInteger.Parse(parts[1]);
                    BigInteger g = BigInteger.Parse(parts[2]);
                    b = random.NextBigIntegerInRange(2, p - 2);
                    Console.WriteLine("PUB " + NumberTheory.ModPow(g, b, p)); // B = g^b mod p
                    break;
                }
                case "PUB":
                {
                    BigInteger openA = BigInteger.Parse(parts[1]);
                    BigInteger secret = NumberTheory.ModPow(openA, b, p); // K = A^b mod p
                    keyDes = KeyDerivation.DeriveKey(secret, 8);
                    keyRij = KeyDerivation.DeriveKey(secret, 32);
                    Console.WriteLine($"KEYS {KeyDerivation.ToHex(keyDes)} {KeyDerivation.ToHex(keyRij)}");
                    break;
                }
                case "DESMSG":
                {
                    des.SetKey(keyDes);
                    byte[] iv = KeyDerivation.FromHex(parts[1]);
                    byte[] plaintext = CbcDemo.Decrypt(des, iv, KeyDerivation.FromHex(parts[2]));
                    Console.WriteLine("DEC1 " + KeyDerivation.ToHex(plaintext));
                    break;
                }
                case "RJMSG":
                {
                    rijndael.SetKey(keyRij);
                    byte[] iv = KeyDerivation.FromHex(parts[1]);
                    byte[] plaintext = CbcDemo.Decrypt(rijndael, iv, KeyDerivation.FromHex(parts[2]));
                    Console.WriteLine("DEC2 " + KeyDerivation.ToHex(plaintext));
                    break;
                }
                case "BYE":
                    return 0;
                default:
                    Console.Error.WriteLine("Неизвестная команда протокола: " + parts[0]);
                    return 1;
            }
            Console.Out.Flush();
        }
        return 0;
    }

    private static int RunRootsFor(long n)
    {
        if (n < 2)
        {
            Console.WriteLine("n должно быть не меньше 2");
            return 1;
        }

        long phi = NumberTheory.EulerPhi(n);
        Console.WriteLine($"n = {n}: форма {DescribeForm(n)}, phi(n) = {phi}");
        if (!PrimitiveRootFinder.HasPrimitiveRoots(n))
        {
            Console.WriteLine("Первообразных корней нет: форма n не относится к 2, 4, p^k, 2*p^k");
            return 0;
        }

        List<long> roots = PrimitiveRootFinder.AllPrimitiveRoots(n);
        Console.WriteLine($"Число первообразных корней phi(phi(n)) = {PrimitiveRootFinder.CountPrimitiveRoots(n)}");
        Console.WriteLine($"Наименьший первообразный корень: {PrimitiveRootFinder.SmallestPrimitiveRoot(n)}");
        Console.WriteLine("Все первообразные корни: " + string.Join(" ", roots));
        return 0;
    }
}

/// <summary>Самопроверка: при нарушении условия программа печатает причину и завершается с ошибкой.</summary>
internal static class Check
{
    public static void That(bool condition, string message)
    {
        if (!condition)
        {
            Console.WriteLine();
            Console.WriteLine("ПРОВЕРКА ПРОВАЛЕНА: " + message);
            Environment.Exit(1);
        }
    }
}
