using CryptoLab4.Core;
using CryptoLab4.DiffieHellman;

namespace CryptoLab4.Demo;

/// <summary>
/// Единая точка создания шифров DES и Rijndael из предыдущих лабораторных.
///
/// В проект уже включены копии Core/, Feistel/, Des/ (лаба 1) и Rijndael/, GF/
/// (лаба 3) — исходный код без изменений, кроме переименования пространств
/// имён в CryptoLab4.* (см. README.md). Если используются собственные версии
/// шифров с другими сигнатурами конструкторов, поправьте только два вызова
/// ниже — весь остальной код от них не зависит.
/// </summary>
public static class CipherAdapters
{
    /// <summary>DES из лабораторной работы №1: блок 8 байт, ключ 8 байт.</summary>
    public static ISymmetricCipher CreateDes()
    {
        return new Des.DesCipher();
    }

    /// <summary>
    /// Rijndael из лабораторной работы №3: блоки 128/192/256 бит, ключи
    /// 128/192/256 бит, настраиваемый модуль GF(2^8). Для демонстрации
    /// обмена ключами используется ключ 256 бит (Nk = 8).
    /// </summary>
    public static ISymmetricCipher CreateRijndael()
    {
        return new Rijndael.RijndaelCipher();
    }
}
