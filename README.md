# Cryptography Labs

**Cryptography · Number Theory · Symmetric & Public-Key Encryption · Finite Fields**

A collection of university laboratory assignments exploring cryptographic algorithms, mathematical foundations, software architecture, and practical encryption.

> From bit permutations and Feistel networks to RSA, finite fields, and AES.

![Status](https://img.shields.io/badge/status-completed-brightgreen?style=flat-square)
![Course](https://img.shields.io/badge/course-Cryptography-6478B8?style=flat-square)
![Labs](https://img.shields.io/badge/labs-3%2F3-brightgreen?style=flat-square)
![.NET](https://img.shields.io/badge/.NET-10%20%2F%208-512BD4?style=flat-square)

---

## Contents

- [Learning Map](#learning-map)
- [Laboratories](#laboratories)
- [Getting Started](#getting-started)
- [Lecture Notes & Resources](#lecture-notes--resources)
- [Repository Structure](#repository-structure)
- [Implementation Principles](#implementation-principles)

## Learning Map

The project follows the path from low-level bit manipulation to public-key cryptography and cryptanalysis, and finally to finite-field arithmetic and the Rijndael cipher.

```mermaid
flowchart TD
    A["01 · Bit Manipulation"] --> B["02 · Feistel Networks"]
    B --> C["03 · DES & DEAL"]
    C --> D["04 · Block Cipher Modes"]
    D --> E["05 · Number Theory"]
    E --> F["06 · Primality Testing"]
    F --> G["07 · RSA"]
    G --> H["08 · Wiener Attack"]
    H --> I["09 · GF(2) Polynomials"]
    I --> J["10 · Polynomial Factorization"]
    J --> K["11 · Field GF(2^8)"]
    K --> L["12 · Rijndael & AES"]

    style A fill:#172554,stroke:#60A5FA,color:#FFFFFF
    style B fill:#172554,stroke:#60A5FA,color:#FFFFFF
    style C fill:#172554,stroke:#60A5FA,color:#FFFFFF
    style D fill:#172554,stroke:#60A5FA,color:#FFFFFF
    style E fill:#312E81,stroke:#A5B4FC,color:#FFFFFF
    style F fill:#312E81,stroke:#A5B4FC,color:#FFFFFF
    style G fill:#312E81,stroke:#A5B4FC,color:#FFFFFF
    style H fill:#312E81,stroke:#A5B4FC,color:#FFFFFF
    style I fill:#4C1D95,stroke:#C4B5FD,color:#FFFFFF
    style J fill:#4C1D95,stroke:#C4B5FD,color:#FFFFFF
    style K fill:#4C1D95,stroke:#C4B5FD,color:#FFFFFF
    style L fill:#4C1D95,stroke:#C4B5FD,color:#FFFFFF
```

<sub>Conceptual learning map based on all three laboratory assignments. The sequence groups related topics and does not necessarily represent the order of implementation.</sub>

## Laboratories

### Lab 01 — Symmetric Cryptography

**Status:** Completed

**Focus:** Block ciphers, software architecture, and data encryption.

| Topic | Implementation |
|---|---|
| Bit permutations | Configurable P-block with bit-indexing conventions |
| Cryptographic architecture | Interfaces for key scheduling, round transformations, and symmetric encryption |
| Feistel networks | Reusable Feistel network implementation |
| DES | Encryption and decryption using custom components |
| Block cipher modes | ECB, CBC, PCBC, CFB, OFB, CTR, and Random Delta |
| Padding schemes | Zeros, ANSI X.923, PKCS7, and ISO 10126 |
| File encryption | Processing byte sequences and files |
| DEAL | Feistel-based cipher using DES as a round function |

**Key concepts:** bitwise operations, interfaces, abstraction, adapters, asynchronous execution, parallelization, and block cipher modes.

**Lecture roadmap**

- [DES and Feistel networks — Lecture 5 search](https://www.youtube.com/results?search_query=Christof+Paar+Lecture+5+DES+Encryption)
- [DES key schedule and decryption — Lecture 6 search](https://www.youtube.com/results?search_query=Christof+Paar+Lecture+6+DES+Key+Schedule+Decryption)
- [Block cipher modes — Lecture 9](https://www.youtube.com/watch?v=4FBgb2uobWI)
- [Multiple encryption and brute-force attacks — Lecture 10](https://www.youtube.com/results?search_query=Christof+Paar+Lecture+10+Multiple+Encryption+Brute+Force+Attacks)

[View Lab 01 →](./CryptoLab1/)

---

### Lab 02 — Number Theory & Public-Key Cryptography

**Status:** Completed

**Focus:** Mathematical primitives, primality testing, RSA, and cryptanalysis.

| Topic | Implementation |
|---|---|
| Number theory service | Legendre and Jacobi symbols |
| GCD algorithms | Euclidean and binary Euclidean algorithms |
| Extended Euclidean algorithm | GCD and Bézout coefficients |
| Modular arithmetic | Modular exponentiation |
| Arithmetic functions | Euler's totient function and Carmichael's function |
| Primality testing | Fermat, Solovay–Strassen, and Miller–Rabin |
| RSA | Key generation, encryption, and decryption |
| Cryptanalysis | Wiener attack on vulnerable RSA public keys |

**Key concepts:** modular arithmetic, prime numbers, algorithmic complexity, probabilistic algorithms, design patterns, and public-key cryptography.

**Lecture roadmap**

- [Number theory for public-key cryptography — Lecture 11](https://www.youtube.com/watch?v=fq6SXByItUI)
- [RSA and efficient exponentiation — Lecture 12](https://www.youtube.com/watch?v=QSlWzKNbKrU)
- [Supplementary material: Understanding Cryptography](https://www.cryptography-textbook.com/online-course/)

The Wiener attack and the specific primality-testing implementations require additional study beyond the topics covered directly by these lecture titles.

[View Lab 02 →](./CryptoLab2/)

---

### Lab 03 — GF(2^8) & the Rijndael Cipher (AES)

**Status:** Completed

**Focus:** Finite-field arithmetic, polynomial factorization, and the Rijndael block cipher built on the Lab 01 architecture.

| Topic | Implementation |
|---|---|
| GF(2^8) service | Stateless service: addition, multiplication, and inversion via the Euclidean algorithm and Fermat's little theorem |
| Invalid field setup | Explicit exceptions for reducible moduli and elements without an inverse |
| Binary polynomials | Arbitrary-degree polynomials as bit arrays: XOR, multiplication, division, GCD, square, root, derivative |
| Polynomial factorization | Rabin's irreducibility test, distinct-degree and equal-degree factorization (Cantor–Zassenhaus) |
| Irreducible moduli | Verification of all 30 irreducible polynomials of degree 8 over GF(2) |
| Rijndael tables | S-box and inverse S-box generated lazily per modulus, independently of each other |
| Key expansion | Nk = 4/6/8, extra SubWord for 256-bit keys, Rcon computed in the configured field |
| Round transformation | Forward round (SB, SR, MC, ARK) and the equivalent inverse cipher (ISB, ISR, IMC, ARK) |
| Rijndael cipher | Blocks and keys of 128/192/256 bits in any combination, Nr = max(Nb, Nk) + 6, configurable modulus |
| Demonstration | All 7 modes, all 4 paddings, 5 irreducible moduli, text/image/audio/binary files, async execution and Parallel.For |

**Key concepts:** finite fields GF(2^8), polynomial arithmetic over GF(2), substitution–permutation networks, irreducible polynomials, probabilistic irreducibility testing, polynomial factorization, and the Rijndael/AES design.

**Verification (74 self-checks)**

- Standard FIPS-197 test vectors for AES-128/192/256;
- Key expansion from FIPS-197 Appendix A.1;
- Six vectors for 192/256-bit blocks checked against an independent reference implementation of the Rijndael v2 specification;
- Inverses computed via the Euclidean algorithm versus a^254 for all 255 non-zero field elements;
- All 30 irreducible polynomials of degree 8 and correctness of the factorizations.

**Lecture roadmap**

- [Galois fields — Christof Paar search](https://www.youtube.com/results?search_query=Christof+Paar+Galois+Fields)
- [Rijndael and AES — Christof Paar search](https://www.youtube.com/results?search_query=Christof+Paar+Rijndael+AES)
- [Supplementary material: Understanding Cryptography](https://www.cryptography-textbook.com/online-course/)

[View Lab 03 →](./CryptoLab3/)

---

## Getting Started

Each laboratory is a self-contained console application built on modern .NET.

```bash
git clone https://github.com/FrudenFireKing/Cryptography.git
cd Cryptography/CryptoLab1
dotnet run
```

Every application runs a set of built-in demonstrations: encryption and decryption round trips over byte sequences and files, comparisons of block cipher modes and padding schemes, and checks against published test vectors where available. Results are printed to the console, and generated files (encrypted and restored copies) are written to a local demo folder.

**Requirements:** the .NET SDK (Lab 01 and Lab 03 target .NET 10.0, Lab 02 targets .NET 8.0; adjust `TargetFramework` in the `.csproj` if your SDK is older). Each lab folder contains its own README with a description of the tasks, the architecture, and the demonstrations.

---

## Lecture Notes & Resources

A curated collection of learning materials for revising the theory behind the implementations.

| Resource | Topics |
|---|---|
| [Christof Paar — Introduction to Cryptography](https://www.cryptography-textbook.com/online-course/) | Video lectures and supplementary materials |
| [Lecture 1 - Intro to Cryptography](https://youtu.be/2aHkqB2-46k?si=tcvrm_o1fDcmlKG4) | Classification, basics/setup, Substitution cipher, attacks |
| [Lecture 2 - Modular Arithmetic & Historical Ciphers](https://youtu.be/W1SY6qKZrUk?si=mCEBpZMRvoEdqw3Z) | Modular arithmetic, Rings, Caesar Cipher, Affine Cipher |
| [Lecture 5 - Data Encryption Standard (DES): Encryption](https://youtu.be/kPBJIhpcZgE?si=LSG7BMQ3oSzBIjap) | DES Intro, Feistel Network, DES Internals |
| [LEcture 6 - DES: Key Schedule & Decryption](https://youtu.be/l-7YW06BFNs?si=RJYHJEJxXm_AnPgp) | Key Schedule, DES decrypt, DES security, DES alternatives |
| [Lecture 9 — Modes of Operation for Block Ciphers](https://www.youtube.com/watch?v=4FBgb2uobWI) | ECB, CBC, CFB, OFB, CTR |
| [Lecture 10 - Multiple Encryption and Brute-Force Attacks](https://youtu.be/M10BVpTCzGg?si=C7K3R3Os9lRle-Kk) | Double encryption, Triple Encryption, Brute-Force Attacks |
| [Lecture 11 — Number Theory for PKC](https://www.youtube.com/watch?v=fq6SXByItUI) | Euclidean algorithm, Extended Euclidean algorithm, Euler's totient function, Euler's theorem |
| [Lecture 12 — RSA & Efficient Exponentiation](https://www.youtube.com/watch?v=QSlWzKNbKrU) | RSA, Fast Exponentiation, Square-and-Multiply Algorithm |
| [Lecture 7 - Intro to Galois Field AES](https://youtu.be/x1v2tX4_dkQ?si=jnoDTYBxKQc4vAwF) |  Intro to Finite Fields (Galois Field), Prime Fields (GF(p)), Extension Fields (GF(p^m)) |
| [Lecture 8 - Advanced Encryption Standard (AES)](https://youtu.be/NHuibtoL_qk?si=6lX7XtUT8g8OIlJK) | Structure of AES, Internals: Layers, SubBytes, ShiftRows, MixCol |
| [Lecture 13 - Diffie-Hellman Key Exchange and the Discrete Log Problem](https://youtu.be/aeOzBCbwxUo?si=5HihWg7-j20H3jSq) | Finite Groups, Cyclic Groups, Fermat's Theorem |
| [Lecture 14 - The Generalized Discrete Log Problem and the Security of Diffie-Hellman](https://youtu.be/IGqrbM52wtg?si=XcWJWTp_rDFaAASK) | Review of discrete logarithm problem, Diffie-Hellman problem, The Generalized DLP, Attacks |
| [Understanding Cryptography — Textbook](https://link.springer.com/book/10.1007/978-3-642-04101-3) | Theoretical background and worked examples |

The lecture links are supplementary study resources; the laboratory specifications remain the primary source of implementation requirements.

## Repository Structure

```text
Cryptography/
├── README.md
├── CryptoLab1/               # Symmetric cryptography: DES, DEAL, modes
│   ├── README.md
│   ├── Program.cs
│   ├── Core/                 # Interfaces, padding, modes, file encryption
│   ├── Feistel/
│   ├── Des/
│   ├── Deal/
│   └── demo/                 # Demonstration files
├── CryptoLab2/               # Number theory and public-key cryptography
│   ├── README.md
│   ├── Program.cs
│   ├── NumberTheory/
│   ├── Primality/
│   ├── Rsa/
│   ├── Attacks/
│   └── Common/
└── CryptoLab3/               # GF(2^8) arithmetic and the Rijndael cipher
    ├── README.txt
    ├── Program.cs            # Self-checking demonstration (74 checks)
    ├── Core/                 # Reusable interfaces and context from Lab 01
    ├── GF/                   # Task 1: stateless GF(2^8) service
    ├── Rijndael/             # Task 2: Rijndael on the Lab 01 interfaces
    └── demo/                 # Task 3: demonstration files
```

Each laboratory folder is a self-contained .NET console project with its own README, source code, and demo materials. Build output (`bin/`, `obj/`) is omitted from the tree.

## Implementation Principles

- **From scratch:** cryptographic algorithms are implemented without relying on ready-made encryption implementations, in accordance with the laboratory requirements.
- **Modular design:** reusable components and interfaces separate mathematical operations from cryptographic algorithms.
- **Testing:** implementations are checked using reproducible examples and encryption/decryption round trips.
- **Practical experiments:** the assignments include demonstrations on byte sequences and files where required.
- **Theory meets practice:** each laboratory is linked to relevant lecture material for further study.
