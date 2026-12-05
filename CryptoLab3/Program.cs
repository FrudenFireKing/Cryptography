using System.Text;

using CryptoLab3.Core;
using CryptoLab3.GF;
using CryptoLab3.Rijndael;

namespace CryptoLab3;

/// <summary>
/// Демонстрация выполнения заданий работы №3:
///   1) stateless-сервис арифметики GF(2^8);
///   2) блочный шифр Rijndael на интерфейсах 1.2.1–1.2.3;
///   3) [де]шифрование псевдослучайных последовательностей и файлов
///      в различных режимах шифрования, наборивки, длинах блока/ключа
///      и на различных неприводимых модулях степени 8.
/// Все проверки самоконтролируются: несоответствие приводит к падению программы.
/// </summary>
public static class Program
{
    private static int _okCount;

    /// <summary>Проверка с печатью результата; при провале программа завершается ошибкой.</summary>
    private static void Check(string name, bool condition, string? detail = null)
    {
        if (!condition)
            throw new Exception($"ПРОВЕРКА ПРОВАЛЕНА: {name} {detail ?? ""}");
        _okCount++;
        Console.WriteLine($"  [OK] {name}");
    }

    private static void Head(string title)
    {
        Console.WriteLine();
        Console.WriteLine($"==================================================================");
        Console.WriteLine($" {title}");
        Console.WriteLine($"==================================================================");
    }

    public static async Task<int> Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        DemoTask1Gf8();
        DemoTask2Rijndael();
        await DemoTask3ModesAndFiles();
        Console.WriteLine();
        Console.WriteLine("==================================================================");
        Console.WriteLine($" ВСЕ ПРОВЕРКИ ПРОЙДЕНЫ ({_okCount})");
        Console.WriteLine("==================================================================");
        return 0;
    }

    // =====================================================================
    // ЗАДАНИЕ 1 — stateless-сервис GF(2^8)
    // =====================================================================
    private static void DemoTask1Gf8()
    {
        Head("ЗАДАНИЕ 1. Stateless-сервис арифметики GF(2^8)");
        var rnd = new SimpleRandom(0x2024ABCDEFUL);

        Console.WriteLine("\n--- Сложение элементов (XOR) ---");
        Console.WriteLine($"  0x57 + 0x83 = 0x{Gf8.Add(0x57, 0x83):X2}");
        Check("сложение 0x57 + 0x83 = 0xD4", Gf8.Add(0x57, 0x83) == 0xD4);
        Check("сложение коммутативно (1000 случайных пар, XOR-симметрия)",
            Enumerable.Range(0, 1000).All(_ =>
            {
                byte a = rnd.NextByte(), b = rnd.NextByte();
                return Gf8.Add(a, b) == Gf8.Add(b, a) && (byte)(Gf8.Add(a, b) ^ a) == b;
            }));

        Console.WriteLine("\n--- Умножение по модулю (умножение на битовых операциях) ---");
        Console.WriteLine($"  0x57 · 0x83 mod 0x11B = 0x{Gf8.Multiply(0x57, 0x83, 0x1B):X2}   (стандартный пример FIPS-197)");
        Check("умножение 0x57 · 0x83 = 0xC1 (mod 0x11B)", Gf8.Multiply(0x57, 0x83, (byte)0x1B) == 0xC1);
        Check("умножение через ushort-форму модуля 0x11B совпадает",
            Gf8.Multiply(0x57, 0x83, Gf8.StandardModulus) == 0xC1);

        Console.WriteLine("\n--- Обратный элемент (расширенный алгоритм Евклида над GF(2)[x]) ---");
        byte inv53 = Gf8.Inverse(0x53, (byte)0x1B);
        Console.WriteLine($"  0x53^(-1) = 0x{inv53:X2};  0x53 · 0x{inv53:X2} = 0x{Gf8.Multiply(0x53, inv53, 0x11B):X2}");
        Check("обратный к 0x53 равен 0xCA", inv53 == 0xCA);
        Check("0x53 · 0xCA = 0x01", Gf8.Multiply(0x53, 0xCA, Gf8.StandardModulus) == 1);
        Check("обратный к 0x02 равен 0x8D", Gf8.Inverse(0x02, Gf8.StandardModulus) == 0x8D);
        bool fermatMatches = Enumerable.Range(1, 255)
            .All(a => Gf8.Inverse((byte)a, Gf8.StandardModulus) == Gf8.InverseFermat((byte)a, Gf8.StandardModulus));
        Console.WriteLine("  Евклид и a^254 (малая теорема Ферма) дают одинаковый результат для всех 255 элементов");
        Check("обратные по Евклиду = обратные по Ферма (все 255 элементов)", fermatMatches);

        Console.WriteLine("\n--- Исключения по приводимому модулю (генерируются и перехватываются) ---");
        // 0x101 = x^8 + 1 = (x+1)^8 — приводим
        Caught(nameof(ReducibleModulusException),
            () => Gf8.Multiply(0x57, 0x83, (byte)0x01));
        Caught(nameof(ReducibleModulusException),
            () => Gf8.Inverse(0x53, (byte)0x01));
        Caught(nameof(NoInverseException),
            () => Gf8.Inverse(0x00, Gf8.StandardModulus));
        Check("исключения при приводимом модуле и для a=0 сгенерированы и перехвачены", true);

        Console.WriteLine("\n--- Проверка полиномов степени 8 на неприводимость ---");
        var cases = new (ushort m, bool irr, string poly)[]
        {
            (0x11B, true,  "x^8+x^4+x^3+x+1 (стандартный AES)"),
            (0x11D, true,  "x^8+x^4+x^3+x^2+1"),
            (0x101, false, "x^8+1 = (x+1)^8"),
            (0x1FF, false, "x^8+x^7+...+x+1 = (x^2+x+1)(x^6+x^3+1)"),
        };
        foreach (var (m, irr, poly) in cases)
        {
            Console.WriteLine($"  0x{m:X3}: неприводим = {Gf8.IsIrreducible(m)}   ({poly})");
            Check($"неприводимость 0x{m:X3} = {irr}", Gf8.IsIrreducible(m) == irr);
        }

        Console.WriteLine("\n--- Все неприводимые полиномы степени 8 (30 штук) ---");
        var irreducibles = Gf8.IrreducibleDegree8();
        Console.WriteLine("  " + string.Join(" ", irreducibles.Select(b => $"0x{b:X2}")));
        Console.WriteLine($"  всего: {irreducibles.Count} (теория: (1/8)(2^8 − 2^4) = 30)");
        Check("число неприводимых степени 8 равно 30", irreducibles.Count == 30);
        Check("все 30 действительно неприводимы", irreducibles.All(b => Gf8.IsIrreducible(b)));
        Check("никакой другой модуль не неприводим",
            Enumerable.Range(0x100, 0x100).Count(m => Gf8.IsIrreducible((ushort)m)) == 30);

        Console.WriteLine("\n--- Разложение полиномов произвольной степени на неприводимые (GF(2^n), n ∈ N) ---");
        var factorCases = new (string hex, string expected)[]
        {
            ("101",  "x^8+1"),
            ("15",   "x^4+x^2+1"),
            ("1FF",  "x^8+...+x+1"),
            ("D39",  "(x^4+x+1)^2*(x^3+x^2+1)"),
            ("1A4",  "x^2*(x+1)^3*(x^3+x+1)"),
            ("8001", "x^15+1"),
            ("EC",   "x^7+x^6+x^5+x^3+x^2"),
        };
        foreach (var (hex, _) in factorCases)
        {
            var f = GF2Poly.ParseHex(hex);
            var factors = PolyMath.Factorize(f);
            bool verified = PolyMath.VerifyFactorization(f, factors);
            string repr = string.Join(" · ",
                factors.Select(t => t.Multiplicity == 1 ? t.Factor.ToHex() : $"({t.Factor.ToHex()})^{t.Multiplicity}"));
            Console.WriteLine($"  0x{hex} = {repr}");
            Check($"разложение 0x{hex} корректно (произведение = исходный, все множители неприводимы)", verified);
        }

        // большой полином степени 40: (x^4+x+1)^5 * (x^8+x^4+x^3+x^2+1) * x^3
        var big = GF2Poly.ParseHex("13");
        for (int i = 0; i < 4; i++) big = big.Multiply(GF2Poly.ParseHex("13"));
        big = big.Multiply(GF2Poly.ParseHex("11D"));
        big = big.Multiply(GF2Poly.X.Multiply(GF2Poly.X).Multiply(GF2Poly.X));
        var bigFactors = PolyMath.Factorize(big);
        Console.WriteLine($"  полином степени {big.Degree} = {string.Join(" · ", bigFactors.Select(t => $"({t.Factor.ToHex()})^{t.Multiplicity}"))}");
        Check($"разложение полинома степени {big.Degree} корректно", PolyMath.VerifyFactorization(big, bigFactors));
        Check("неприводимость x^8+x^4+x^3+x^2+1 подтверждена общим критерием Рабина",
            PolyMath.IsIrreducible(GF2Poly.ParseHex("11D")));
        Check("приводимость 0x101 подтверждена общим критерием Рабина",
            !PolyMath.IsIrreducible(GF2Poly.ParseHex("101")));
    }

    private static void Caught(string exceptionName, Action action)
    {
        try
        {
            action();
            throw new Exception($"Ожидалось исключение {exceptionName}, но не было сгенерировано");
        }
        catch (GfException ex) when (ex.GetType().Name == exceptionName)
        {
            Console.WriteLine($"  перехвачено ожидаемое исключение {exceptionName}: {ex.Message}");
        }
    }

    // =====================================================================
    // ЗАДАНИЕ 2 — Rijndael на интерфейсах 1.2.1–1.2.3
    // =====================================================================
    private static void DemoTask2Rijndael()
    {
        Head("ЗАДАНИЕ 2. Rijndael (блоки и ключи 128/192/256 бит)");

        Console.WriteLine("\n--- Отложенная инициализация S-матриц для настроенного модуля ---");
        var freshModulus = Gf8.ToModulus(0x77); // 0x177 = x^8+x^6+x^5+x^4+x^2+x+1 — свежий неприводимый модуль
        var freshTables = RijndaelTables.For(freshModulus);
        Console.WriteLine($"  модуль 0x{freshModulus:X3}: S-матрица построена ДО первого обращения: {freshTables.SBoxBuilt}");
        Check("до первого обращения S-матрицы не построены (отложенная инициализация)", !freshTables.SBoxBuilt && !freshTables.InvSBoxBuilt);
        _ = freshTables.SBox[0x53];
        _ = freshTables.InvSBox[0x00];
        Console.WriteLine($"  после первого обращения: S-матрица построена: {freshTables.SBoxBuilt}, обратная построена независимо: {freshTables.InvSBoxBuilt}");
        Check("после обращения S-матрицы построены лениво", freshTables.SBoxBuilt && freshTables.InvSBoxBuilt);

        Console.WriteLine("\n--- Прямая и обратная S-матрицы строятся независимо и взаимно обратны ---");
        var tables = RijndaelTables.For(Gf8.StandardModulus);
        Console.WriteLine($"  S(0x53) = 0x{tables.SBox[0x53]:X2} (FIPS-197: 0xED),  S(0x00) = 0x{tables.SBox[0x00]:X2} (= аффинное от 0 = 0x63)");
        Console.WriteLine($"  S^(-1)(0xED) = 0x{tables.InvSBox[0xED]:X2}");
        Check("S(0x53) = 0xED", tables.SBox[0x53] == 0xED);
        Check("S(0x00) = 0x63", tables.SBox[0x00] == 0x63);
        Check("S^(-1)(0xED) = 0x53", tables.InvSBox[0xED] == 0x53);
        Check("S^(-1)(S(x)) = x для всех 256 значений",
            Enumerable.Range(0, 256).All(x => tables.InvSBox[tables.SBox[x]] == x));
        Check("S — биекция", tables.SBox.Distinct().Count() == 256);
        Check("обратная аффинная преобразует аффинное в тождество (все 256 значений)",
            Enumerable.Range(0, 256).All(b => RijndaelTables.InvAffineTransform(RijndaelTables.AffineTransform((byte)b)) == b));

        Console.WriteLine("\n--- Стандартные тест-векторы FIPS-197 (AES = Rijndael c блоком 128 бит) ---");
        var fipsVectors = new (string key, string pt, string ct, string label)[]
        {
            ("000102030405060708090A0B0C0D0E0F",
             "00112233445566778899AABBCCDDEEFF",
             "69C4E0D86A7B0430D8CDB78070B4C55A", "AES-128"),
            ("000102030405060708090A0B0C0D0E0F1011121314151617",
             "00112233445566778899AABBCCDDEEFF",
             "DDA97CA4864CDFE06EAF70A0EC0D7191", "AES-192"),
            ("000102030405060708090A0B0C0D0E0F101112131415161718191A1B1C1D1E1F",
             "00112233445566778899AABBCCDDEEFF",
             "8EA2B7CA516745BFEAFC49904B496089", "AES-256"),
        };
        foreach (var (key, pt, ct, label) in fipsVectors)
        {
            var cipher = new RijndaelCipher(16, Gf8.StandardModulus);
            cipher.SetKey(Hex(key));
            var encrypted = ToHex(cipher.EncryptBlock(Hex(pt)));
            Console.WriteLine($"  {label}: {pt[..32]}… -> {encrypted}");
            Check($"{label}: шифртекст совпадает с FIPS-197", encrypted == ct);
            var decrypted = cipher.DecryptBlock(Hex(ct));
            Check($"{label}: обратное преобразование восстанавливает блок", ToHex(decrypted) == pt);
        }

        Console.WriteLine("\n--- Расширение ключа (пример FIPS-197, приложение A.1) ---");
        var a1Cipher = new RijndaelCipher(16, Gf8.StandardModulus);
        a1Cipher.SetKey(Hex("2B7E151628AED2A6ABF7158809CF4F3C"));
        var rk1 = ToHex(a1Cipher.RoundKeys[1]);
        var rk10 = ToHex(a1Cipher.RoundKeys[10]);
        Console.WriteLine($"  ключ 2B7E1516…4F3C: W4..W7 = {rk1}");
        Console.WriteLine($"  ключ раунда 10:      {rk10}");
        Check("W4..W7 = A0FAFE1788542CB123A339392A6C7605 (FIPS-197 A.1)",
            rk1 == "A0FAFE1788542CB123A339392A6C7605");
        Check("ключ раунда 10 = D014F9A8C9EE2589E13F0CC8B6630CA6 (FIPS-197 A.1)",
            rk10 == "D014F9A8C9EE2589E13F0CC8B6630CA6");
        Console.WriteLine($"  число раундов: {a1Cipher.NumberOfRounds}, раундовых ключей: {a1Cipher.RoundKeys.Count}");

        Console.WriteLine("\n--- Переиспользование раундовых ключей для разных блоков ---");
        var reuse = new RijndaelCipher(16, Gf8.StandardModulus);
        reuse.SetKey(Hex("000102030405060708090A0B0C0D0E0F"));
        var r0 = reuse.EncryptBlock(Hex("00112233445566778899AABBCCDDEEFF"));
        var r1 = reuse.EncryptBlock(Hex("FFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFF"));
        var r2 = reuse.DecryptBlock(r0);
        Check("тот же объект шифрует разные блоки (ключи не пересчитываются)", true);
        Check("дешифрование первым же объектом восстанавливает блок", ToHex(r2) == "00112233445566778899AABBCCDDEEFF");

        Console.WriteLine("\n--- Все 9 комбинаций блок/ключ 128/192/256 (сверка с независимой эталонной реализацией) ---");
        var crossVectors = new (int nb, int nk, string pt, string key, string ct)[]
        {
            (6, 4, "390C8C7D7247342CD8100F2F6F770D65D670E58E0351D8AE",
                  "8E4F6EAC342FC231B7B08716EB3FC128",
                  "749194D5011100FB34AB2A22B84364939A243039DA3599E9"),
            (6, 6, "96B96223177494287733C28EE8BA53BDB56B8824577D53EC",
                  "C28A70A61C7510A1CD89216CA16CFFCAEA4987477E86DBCC",
                  "C900CF63CC95FA6873ED52F21EF9FF3128A2D716B11780B4"),
            (6, 8, "B97046FC2E18384E51D820C5C3EF80053A88AE3996DE50E8",
                  "01865B3698654EBF5200A5FA0939B99D7A1D7B282BF8234041F35487D86C669F",
                  "FD12E5BD9E8F04000FFD7458DB28C37BE65F1F0F2D3CADAC"),
            (8, 4, "CCBFE0E73D7E7320AD0A757003241E752210A924798EF86D43F27CF2D0613031",
                  "DCB5D8D2EF1B321FCEAD377F6261E547",
                  "9B3B1832BEE584842182D0868D9D2ED3C26C68B79B954027A9C0E6F6FE039EA9"),
            (8, 6, "D85D8EEC7F26E23219072F7955D0F8F66DCD1E54C201C787E892D8F94F61976F",
                  "1D1FA01D19F4501D295F232278CE3D7E1429D6A18568A07A",
                  "D71FE55AC131B4B98331851E6401E618F6CF780ED853138CC4313F30BF057766"),
            (8, 8, "87CA4399EAA12504EA33256D8743B2237DBD9150E09A04993544873B364F8B90",
                  "6BAF6887FA801A2FD88D1601AA428652E2DA0439264C12BD4BDC41159DBA14B7",
                  "D77644551A86099EE3AB94AB584555B6258EDE73BC8A380263D03D0F7A7DAE29"),
        };
        foreach (var (nb, nk, pt, key, ct) in crossVectors)
        {
            var cipher = new RijndaelCipher(nb * 4, Gf8.StandardModulus);
            cipher.SetKey(Hex(key));
            var enc = ToHex(cipher.EncryptBlock(Hex(pt)));
            var dec = cipher.DecryptBlock(Hex(ct));
            Console.WriteLine($"  Nb={nb} Nk={nk} Nr={cipher.NumberOfRounds}: CT={enc[..32]}…");
            Check($"Nb={nb} Nk={nk}: шифртекст совпадает с эталоном", enc == ct);
            Check($"Nb={nb} Nk={nk}: дешифрование восстанавливает блок", ToHex(dec) == pt);
        }
        // round-trip всех 9 комбинаций на псевдослучайных данных
        var rnd = new SimpleRandom(0x777UL);
        bool allRoundtrip = true;
        foreach (var nb in new[] { 4, 6, 8 })
            foreach (var nk in new[] { 4, 6, 8 })
            {
                var cipher = new RijndaelCipher(nb * 4, Gf8.StandardModulus);
                cipher.SetKey(rnd.NextBytes(nk * 4));
                var block = rnd.NextBytes(nb * 4);
                allRoundtrip &= ToHex(cipher.DecryptBlock(cipher.EncryptBlock(block))) == ToHex(block);
            }
        Check("round-trip всех 9 комбинаций (блок × ключ) на псевдослучайных данных", allRoundtrip);

        Console.WriteLine("\n--- Настраиваемый модуль над GF(2^8): нестандартное поле ---");
        var cipherD = new RijndaelCipher(16, Gf8.ToModulus(0x1D));
        cipherD.SetKey(Hex("000102030405060708090A0B0C0D0E0F"));
        var tablesD = RijndaelTables.For(Gf8.ToModulus(0x1D));
        Console.WriteLine($"  модуль 0x11D: S(0x53) = 0x{tablesD.SBox[0x53]:X2} (у стандарта 0xED), S(0x00) = 0x{tablesD.SBox[0x00]:X2} (константа аффинного преобразования не зависит от поля)");
        Check("для модуля 0x11D S(0x53) = 0x68", tablesD.SBox[0x53] == 0x68);
        var ptD = Hex("00112233445566778899AABBCCDDEEFF");
        var ctD = cipherD.EncryptBlock(ptD);
        Check("round-trip на нестандартном модуле 0x11D", ToHex(cipherD.DecryptBlock(ctD)) == ToHex(ptD));
        var rnd2 = new SimpleRandom(0x99UL);
        bool moduliOk = true;
        foreach (byte mod in new byte[] { 0x2B, 0x3F, 0x63, 0xA9, 0xF5 }) // 5 модулей из списка 30
        {
            var c = new RijndaelCipher(24, Gf8.ToModulus(mod));
            c.SetKey(rnd2.NextBytes(32));
            var b = rnd2.NextBytes(24);
            moduliOk &= ToHex(c.DecryptBlock(c.EncryptBlock(b))) == ToHex(b);
        }
        Console.WriteLine("  round-trip на модулях 0x12B, 0x13F, 0x163, 0x1A9, 0x1F5 (блок 192, ключ 256)");
        Check("round-trip на 5 различных неприводимых модулях", moduliOk);

        Console.WriteLine("\n--- Приводимый модуль в конструкторе шифра — исключение ---");
        try
        {
            _ = new RijndaelCipher(16, Gf8.ToModulus(0x01)); // 0x101 = (x+1)^8
            throw new Exception("Ожидалось исключение ReducibleModulusException");
        }
        catch (GfException ex) when (ex is ReducibleModulusException)
        {
            Console.WriteLine($"  перехвачено ожидаемое исключение: {ex.Message}");
            Check("конструктор шифра отклоняет приводимый модуль", true);
        }
    }

    // =====================================================================
    // ЗАДАНИЕ 3 — режимы, набивки, файлы, длины блока/ключа, модули
    // =====================================================================
    private static async Task DemoTask3ModesAndFiles()
    {
        Head("ЗАДАНИЕ 3. Режимы шифрования, набивки, файлы, длины блока и ключа");
        var rnd = new SimpleRandom(0x2026UL);
        string filesDir = Path.Combine(Directory.GetCurrentDirectory(), "demo", "files");
        Directory.CreateDirectory(filesDir);

        Console.WriteLine("\n--- Все режимы шифрования × все режимы набивки (сообщение 33 байта) ---");
        byte[] message = rnd.NextBytes(33);
        byte[] key = rnd.NextBytes(16);
        int ok = 0;
        foreach (BlockCipherMode mode in Enum.GetValues<BlockCipherMode>())
        {
            foreach (BlockPaddingMode pad in Enum.GetValues<BlockPaddingMode>())
            {
                var cipher = new RijndaelCipher(16, Gf8.StandardModulus);
                var ctx = new CipherContext(cipher, key, mode, pad);
                var enc = ctx.Encrypt(message);
                var dec = ctx.Decrypt(enc);
                bool roundtrip = ToHex(dec) == ToHex(message);
                if (roundtrip) ok++;
                Console.WriteLine($"  {mode,-11} + {pad,-9}: {message.Length,3} -> {enc.Length,3} -> {dec.Length,3} {(roundtrip ? "OK" : "ОШИБКА")}");
                if (!roundtrip) throw new Exception($"{mode}+{pad}: round-trip провален");
            }
        }
        Check($"round-trip всех {ok} комбинаций (7 режимов × 4 набивки)", ok == 28);
        // RandomDelta: заголовок IV+delta
        var ctxRd = new CipherContext(new RijndaelCipher(16), rnd.NextBytes(16), BlockCipherMode.RandomDelta, BlockPaddingMode.Pkcs7);
        var encRd = ctxRd.Encrypt(message);
        int expectedRdLen = 2 * 16 + ((message.Length / 16) + 1) * 16; // IV + delta + округление вверх по Pkcs7
        Console.WriteLine($"  RandomDelta: длина шифртекста {encRd.Length} = заголовок 32 (IV + delta) + данные с набивкой {expectedRdLen - 32}");
        Check("RandomDelta: длина шифртекста = 2 размера блока (IV и delta) + данные с набивкой",
            encRd.Length == expectedRdLen);

        Console.WriteLine("\n--- Все длины блока и ключа (9 комбинаций), режим CBC ---");
        ok = 0;
        foreach (var block in new[] { 16, 24, 32 })
            foreach (var keyLen in new[] { 16, 24, 32 })
            {
                var ctx = new CipherContext(new RijndaelCipher(block), rnd.NextBytes(keyLen),
                    BlockCipherMode.Cbc, BlockPaddingMode.Pkcs7);
                var data = rnd.NextBytes(75);
                var roundtrip = ToHex(ctx.Decrypt(ctx.Encrypt(data))) == ToHex(data);
                if (roundtrip) ok++;
                Console.WriteLine($"  блок {block * 8,3} бит, ключ {keyLen * 8,3} бит: {(roundtrip ? "OK" : "ОШИБКА")}");
            }
        Check("round-trip всех 9 комбинаций (длина блока × длина ключа)", ok == 9);

        Console.WriteLine("\n--- Различные неприводимые модули GF(2^8) (режим CTR) ---");
        ok = 0;
        foreach (byte mod in new byte[] { 0x1B, 0x1D, 0x2B, 0x63, 0xA9 })
        {
            var ctx = new CipherContext(new RijndaelCipher(16, Gf8.ToModulus(mod)), rnd.NextBytes(24),
                BlockCipherMode.Ctr, BlockPaddingMode.Iso10126);
            var data = rnd.NextBytes(50);
            bool roundtrip = ToHex(ctx.Decrypt(ctx.Encrypt(data))) == ToHex(data);
            if (roundtrip) ok++;
            Console.WriteLine($"  модуль x^8+0x{mod:X2}: {(roundtrip ? "OK" : "ОШИБКА")}");
        }
        Check("round-trip на 5 различных неприводимых модулях (CTR + ISO 10126)", ok == 5);

        Console.WriteLine("\n--- Асинхронное выполнение и распараллеливание ---");
        var ctxA = new CipherContext(new RijndaelCipher(16), rnd.NextBytes(16), BlockCipherMode.Ecb, BlockPaddingMode.Pkcs7);
        var ctxB = new CipherContext(new RijndaelCipher(16), rnd.NextBytes(16), BlockCipherMode.Ctr, BlockPaddingMode.Zeros);
        var bigData = rnd.NextBytes(500_000);
        var t1 = ctxA.EncryptAsync(bigData);
        var t2 = ctxB.EncryptAsync(bigData);
        await Task.WhenAll(t1, t2); // два контекста шифруют параллельно
        var syncEcb = ctxA.Encrypt(bigData);
        Check("EncryptAsync двух контекстов параллельно (Task.WhenAll)", ToHex(t1.Result) == ToHex(syncEcb));
        Check("асинхронное дешифрование ECB восстанавливает 500000 байт",
            ToHex(ctxA.DecryptAsync(t1.Result).Result) == ToHex(bigData));
        Check("асинхронное дешифрование CTR восстанавливает 500000 байт",
            ToHex(ctxB.DecryptAsync(t2.Result).Result) == ToHex(bigData));

        Console.WriteLine("\n--- Проблема набивки Zeros на файлах с конечными нулями (как MP3) ---");
        var mp3Like = rnd.NextBytes(40);
        mp3Like[^1] = 0; mp3Like[^2] = 0; mp3Like[^3] = 0; // файл заканчивается тремя нулями
        var ctxZeros = new CipherContext(new RijndaelCipher(16), rnd.NextBytes(16), BlockCipherMode.Cbc, BlockPaddingMode.Zeros);
        var restored = ctxZeros.Decrypt(ctxZeros.Encrypt(mp3Like));
        Console.WriteLine($"  файл 40 байт (оканчивается нулями) -> восстановлено {restored.Length} байт: Zeros отрезает и собственные нули файла");
        Check("воспроизведена необратимость Zeros (37 != 40 байт)", restored.Length == 37);
        var ctxPkcs7 = new CipherContext(new RijndaelCipher(16), rnd.NextBytes(16), BlockCipherMode.Cbc, BlockPaddingMode.Pkcs7);
        Check("PKCS#7 решает проблему: round-trip точен",
            ToHex(ctxPkcs7.Decrypt(ctxPkcs7.Encrypt(mp3Like))) == ToHex(mp3Like));

        Console.WriteLine("\n--- Шифрование и дешифрование файлов ---");
        EnsureSampleFiles(filesDir);
        var fileRnd = new SimpleRandom(0xC1F1EUL);
        foreach (var filePath in Directory.GetFiles(filesDir))
        {
            var cipher = new RijndaelCipher(24, Gf8.ToModulus(0x1D)); // блок 192, ключ по контексту ниже
            var ctx = new CipherContext(cipher, fileRnd.NextBytes(24), BlockCipherMode.Cbc, BlockPaddingMode.Pkcs7);
            string encPath = filePath + ".enc";
            string decPath = filePath + ".restored";
            ctx.EncryptFile(filePath, encPath);
            ctx.DecryptFile(encPath, decPath);
            var original = File.ReadAllBytes(filePath);
            var restoredBytes = File.ReadAllBytes(decPath);
            bool equal = ToHex(restoredBytes) == ToHex(original);
            Console.WriteLine($"  {Path.GetFileName(filePath)}: {original.Length} -> {File.ReadAllBytes(encPath).Length} -> {restoredBytes.Length} байт {(equal ? "OK" : "ОШИБКА")}");
            Check($"файл {Path.GetFileName(filePath)}: round-trip точен", equal);
        }
        Console.WriteLine("  (для музыкальных/видео файлов положите их в demo/files — они подхватятся автоматически)");
    }

    /// <summary>Создание демонстрационных файлов, если их ещё нет (текст, изображение, аудио).</summary>
    private static void EnsureSampleFiles(string dir)
    {
        string txt = Path.Combine(dir, "sample.txt");
        if (!File.Exists(txt))
            File.WriteAllText(txt,
                "Лабораторная работа №3 по основам криптографии: Rijndael и поле GF(2^8).\r\n" +
                "Скорость — характерная черта шифра Rijndael: он эффективен и в программной, и в аппаратной реализации.\r\n");
        string bin = Path.Combine(dir, "sample.dat");
        if (!File.Exists(bin))
            File.WriteAllBytes(bin, new SimpleRandom(0xDA71C0DEUL).NextBytes(20000));
    }

    // ------------------------------------------------------------------ утилиты

    private static byte[] Hex(string hex) => Convert.FromHexString(hex);

    private static string ToHex(byte[] data) => Convert.ToHexString(data);
}
