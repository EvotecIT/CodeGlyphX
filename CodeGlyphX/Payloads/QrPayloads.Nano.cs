using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;

namespace CodeGlyphX.Payloads;

public static partial class QrPayloads {
    // Amounts are 128-bit unsigned counts of raw (1 XNO = 10^30 raw).
    internal static readonly BigInteger MaxNanoAmountRaw = (BigInteger.One << 128) - 1;

    /// <summary>
    /// Builds a Nano (XNO) payment request URI payload: <c>nano:&lt;address&gt;?amount=&lt;raw&gt;&amp;label=...&amp;message=...</c>.
    /// </summary>
    /// <param name="address">The receiving account, <c>nano_</c> or legacy <c>xrb_</c> prefix, with or without the <c>nano:</c> URI scheme.
    /// The address is fully validated, including its Blake2b checksum.</param>
    /// <param name="amountRaw">The amount in raw units (1 XNO = 10^30 raw), or <see langword="null"/> to request no specific amount.</param>
    /// <param name="label">An optional recipient label.</param>
    /// <param name="message">An optional payment message.</param>
    /// <exception cref="ArgumentException">The address is empty, malformed, or its checksum does not match.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The amount is zero, negative, or greater than 2^128 - 1 raw.</exception>
    public static QrPayloadData Nano(string address, BigInteger? amountRaw = null, string? label = null, string? message = null) {
        const string scheme = "nano:";
        var target = RemoveUriScheme(address, scheme);
        if (!IsValidNanoAddress(target)) {
            throw new ArgumentException("Address must be a valid Nano account (nano_ or xrb_ prefix, 60 base32 characters and a matching checksum).", nameof(address));
        }

        var parts = new List<string>(3);
        if (amountRaw.HasValue) {
            if (amountRaw.Value.Sign <= 0 || amountRaw.Value > MaxNanoAmountRaw) {
                throw new ArgumentOutOfRangeException(nameof(amountRaw), "Amount must be greater than 0 and at most 2^128 - 1 raw.");
            }
            parts.Add("amount=" + amountRaw.Value.ToString(CultureInfo.InvariantCulture));
        }
        if (!string.IsNullOrEmpty(label)) parts.Add("label=" + Uri.EscapeDataString(label));
        if (!string.IsNullOrEmpty(message)) parts.Add("message=" + Uri.EscapeDataString(message));

        var query = parts.Count > 0 ? "?" + string.Join("&", parts.ToArray()) : string.Empty;
        return new QrPayloadData(scheme + target + query);
    }

    /// <summary>
    /// Checks a Nano (XNO) account address: <c>nano_</c> or <c>xrb_</c> prefix, 52 base32 characters for the
    /// 256-bit public key and 8 for the checksum, which must equal the byte-reversed 5-byte Blake2b hash of the key.
    /// </summary>
    /// <param name="address">The address to check, without a URI scheme.</param>
    /// <returns><see langword="true"/> when the address is well formed and its checksum matches.</returns>
    internal static bool IsValidNanoAddress(string? address) {
        if (string.IsNullOrEmpty(address)) return false;
        int prefixLength;
        if (address!.StartsWith("nano_", StringComparison.Ordinal)) {
            prefixLength = 5;
        } else if (address.StartsWith("xrb_", StringComparison.Ordinal)) {
            prefixLength = 4;
        } else {
            return false;
        }
        if (address.Length != prefixLength + 60) return false;

        // 60 characters are 300 bits: 4 zero padding bits, the 256-bit key, then the 40-bit checksum.
        var bits = new byte[300];
        for (var i = 0; i < 60; i++) {
            var value = NanoBase32Alphabet.IndexOf(address[prefixLength + i]);
            if (value < 0) return false;
            for (var b = 0; b < 5; b++) {
                bits[i * 5 + b] = (byte)((value >> (4 - b)) & 1);
            }
        }
        for (var i = 0; i < 4; i++) {
            if (bits[i] != 0) return false;
        }

        var key = new byte[32];
        for (var i = 0; i < 256; i++) {
            key[i / 8] |= (byte)(bits[4 + i] << (7 - (i % 8)));
        }
        var checksum = new byte[5];
        for (var i = 0; i < 40; i++) {
            checksum[i / 8] |= (byte)(bits[260 + i] << (7 - (i % 8)));
        }

        var hash = Blake2b(key, 5);
        for (var i = 0; i < 5; i++) {
            if (checksum[i] != hash[4 - i]) return false;
        }
        return true;
    }

    private const string NanoBase32Alphabet = "13456789abcdefghijkmnopqrstuwxyz";

    private static readonly ulong[] Blake2bIv = {
        0x6a09e667f3bcc908UL, 0xbb67ae8584caa73bUL, 0x3c6ef372fe94f82bUL, 0xa54ff53a5f1d36f1UL,
        0x510e527fade682d1UL, 0x9b05688c2b3e6c1fUL, 0x1f83d9abfb41bd6bUL, 0x5be0cd19137e2179UL
    };

    private static readonly byte[] Blake2bSigma = {
        0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15,
        14, 10, 4, 8, 9, 15, 13, 6, 1, 12, 0, 2, 11, 7, 5, 3,
        11, 8, 12, 0, 5, 2, 15, 13, 10, 14, 3, 6, 7, 1, 9, 4,
        7, 9, 3, 1, 13, 12, 11, 14, 2, 6, 5, 10, 4, 0, 15, 8,
        9, 0, 5, 7, 2, 4, 10, 15, 14, 1, 11, 12, 6, 8, 3, 13,
        2, 12, 6, 10, 0, 11, 8, 3, 4, 13, 7, 5, 15, 14, 1, 9,
        12, 5, 1, 15, 14, 13, 4, 10, 0, 7, 6, 3, 9, 2, 8, 11,
        13, 11, 7, 14, 12, 1, 3, 9, 5, 0, 15, 4, 8, 6, 2, 10,
        6, 15, 14, 9, 11, 3, 0, 8, 12, 2, 13, 7, 1, 4, 10, 5,
        10, 2, 8, 4, 7, 6, 1, 5, 15, 11, 9, 14, 3, 12, 13, 0
    };

    // Unkeyed BLAKE2b (RFC 7693), kept inline so the payload builders need no package dependency.
    private static byte[] Blake2b(byte[] data, int outputLength) {
        var h = new ulong[8];
        Array.Copy(Blake2bIv, h, 8);
        h[0] ^= 0x01010000UL ^ (ulong)outputLength;

        var block = new byte[128];
        ulong counter = 0;
        var offset = 0;
        do {
            var length = Math.Min(128, data.Length - offset);
            Array.Clear(block, 0, 128);
            Array.Copy(data, offset, block, 0, length);
            offset += length;
            counter += (ulong)length;
            Blake2bCompress(h, block, counter, offset >= data.Length);
        } while (offset < data.Length);

        var output = new byte[outputLength];
        for (var i = 0; i < outputLength; i++) {
            output[i] = (byte)(h[i / 8] >> (8 * (i % 8)));
        }
        return output;
    }

    private static void Blake2bCompress(ulong[] h, byte[] block, ulong counter, bool last) {
        var m = new ulong[16];
        for (var i = 0; i < 16; i++) {
            ulong word = 0;
            for (var b = 7; b >= 0; b--) word = (word << 8) | block[i * 8 + b];
            m[i] = word;
        }

        var v = new ulong[16];
        Array.Copy(h, v, 8);
        Array.Copy(Blake2bIv, 0, v, 8, 8);
        v[12] ^= counter;
        if (last) v[14] = ~v[14];

        for (var round = 0; round < 12; round++) {
            var s = (round % 10) * 16;
            Blake2bMix(v, 0, 4, 8, 12, m[Blake2bSigma[s]], m[Blake2bSigma[s + 1]]);
            Blake2bMix(v, 1, 5, 9, 13, m[Blake2bSigma[s + 2]], m[Blake2bSigma[s + 3]]);
            Blake2bMix(v, 2, 6, 10, 14, m[Blake2bSigma[s + 4]], m[Blake2bSigma[s + 5]]);
            Blake2bMix(v, 3, 7, 11, 15, m[Blake2bSigma[s + 6]], m[Blake2bSigma[s + 7]]);
            Blake2bMix(v, 0, 5, 10, 15, m[Blake2bSigma[s + 8]], m[Blake2bSigma[s + 9]]);
            Blake2bMix(v, 1, 6, 11, 12, m[Blake2bSigma[s + 10]], m[Blake2bSigma[s + 11]]);
            Blake2bMix(v, 2, 7, 8, 13, m[Blake2bSigma[s + 12]], m[Blake2bSigma[s + 13]]);
            Blake2bMix(v, 3, 4, 9, 14, m[Blake2bSigma[s + 14]], m[Blake2bSigma[s + 15]]);
        }

        for (var i = 0; i < 8; i++) h[i] ^= v[i] ^ v[i + 8];
    }

    private static void Blake2bMix(ulong[] v, int a, int b, int c, int d, ulong x, ulong y) {
        var va = v[a];
        var vb = v[b];
        var vc = v[c];
        var vd = v[d];
        va = va + vb + x;
        vd = RotateRight(vd ^ va, 32);
        vc += vd;
        vb = RotateRight(vb ^ vc, 24);
        va = va + vb + y;
        vd = RotateRight(vd ^ va, 16);
        vc += vd;
        vb = RotateRight(vb ^ vc, 63);
        v[a] = va;
        v[b] = vb;
        v[c] = vc;
        v[d] = vd;
    }

    private static ulong RotateRight(ulong value, int count) => (value >> count) | (value << (64 - count));
}
