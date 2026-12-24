using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace CodeGlyphX.Payloads;

public static partial class QrPayloads {
    /// <summary>
    /// Builds a Bitcoin-like URI payload.
    /// </summary>
    /// <param name="type">The URI scheme to use.</param>
    /// <param name="address">The receiving address, with or without its matching URI scheme prefix.</param>
    /// <param name="amount">The amount in whole coins, rounded to eight decimal places. Zero or <see langword="null"/> requests no specific amount.</param>
    /// <param name="label">An optional recipient label.</param>
    /// <param name="message">An optional payment message.</param>
    /// <exception cref="ArgumentOutOfRangeException">The amount is negative, not finite, smaller than the smallest coin unit, or too large to represent exactly.</exception>
    public static QrPayloadData BitcoinLike(QrBitcoinLikeType type, string address, double? amount = null, string? label = null, string? message = null) {
        var scheme = type.ToString().ToLowerInvariant() + ":";
        var target = RemoveUriScheme(address, scheme);
        string? encLabel = string.IsNullOrEmpty(label) ? null : Uri.EscapeDataString(label);
        string? encMessage = string.IsNullOrEmpty(message) ? null : Uri.EscapeDataString(message);
        string? encAmount = amount.HasValue && amount.Value != 0d ? FormatBitcoinLikeAmount(amount.Value) : null;

        var parts = new List<string>(3);
        if (!string.IsNullOrEmpty(encLabel)) parts.Add("label=" + encLabel);
        if (!string.IsNullOrEmpty(encMessage)) parts.Add("message=" + encMessage);
        if (!string.IsNullOrEmpty(encAmount)) parts.Add("amount=" + encAmount);

        var query = parts.Count > 0 ? "?" + string.Join("&", parts.ToArray()) : string.Empty;
        return new QrPayloadData(scheme + target + query);
    }

    /// <summary>
    /// Builds a Monero URI payload.
    /// </summary>
    /// <param name="address">The receiving address.</param>
    /// <param name="amount">The amount in XMR. Use the <see cref="decimal"/> overload for exact amounts, because <see cref="float"/> keeps only about seven significant digits.</param>
    /// <param name="paymentId">A legacy standalone payment ID. Monero has deprecated these; use an integrated address instead.</param>
    /// <param name="recipientName">An optional recipient name.</param>
    /// <param name="description">An optional payment description.</param>
    /// <exception cref="ArgumentOutOfRangeException">The amount is not positive, is smaller than the smallest Monero unit, or exceeds the largest supported amount.</exception>
    public static QrPayloadData Monero(string address, float? amount = null, string? paymentId = null, string? recipientName = null, string? description = null) {
        return BuildMonero(address, amount.HasValue ? MoneroAmountFromSingle(amount.Value) : null, paymentId, recipientName, description);
    }

    /// <summary>
    /// Builds a Monero URI payload with an exact amount.
    /// </summary>
    /// <param name="address">The receiving address.</param>
    /// <param name="amount">The amount in XMR, with up to twelve decimal places.</param>
    /// <param name="recipientName">An optional recipient name.</param>
    /// <param name="description">An optional payment description.</param>
    /// <exception cref="ArgumentOutOfRangeException">The amount is not positive, has more than twelve decimal places, or exceeds the largest supported amount.</exception>
    // The lower priority keeps integer arguments bound to the original overload, whose third parameter differs.
    [OverloadResolutionPriority(-1)]
    public static QrPayloadData Monero(string address, decimal amount, string? recipientName = null, string? description = null) {
        return BuildMonero(address, amount, null, recipientName, description);
    }

    private static QrPayloadData BuildMonero(string address, decimal? amount, string? paymentId, string? recipientName, string? description) {
        const string scheme = "monero:";
        var target = RemoveUriScheme(address, scheme);
        var parts = new List<string>(4);
        if (!string.IsNullOrEmpty(paymentId)) parts.Add("tx_payment_id=" + Uri.EscapeDataString(paymentId));
        if (!string.IsNullOrEmpty(recipientName)) parts.Add("recipient_name=" + Uri.EscapeDataString(recipientName));
        if (amount.HasValue) parts.Add("tx_amount=" + FormatMoneroAmount(amount.Value));
        if (!string.IsNullOrEmpty(description)) parts.Add("tx_description=" + Uri.EscapeDataString(description));

        var query = parts.Count > 0 ? "?" + string.Join("&", parts.ToArray()) : string.Empty;
        return new QrPayloadData(scheme + target + query);
    }

    private static string RemoveUriScheme(string address, string scheme) {
        if (string.IsNullOrEmpty(address)) throw new ArgumentException("Address must not be empty.", nameof(address));
        var target = address.StartsWith(scheme, StringComparison.OrdinalIgnoreCase) ? address.Substring(scheme.Length) : address;
        if (target.Length == 0) throw new ArgumentException("Address must not be empty.", nameof(address));
        return target;
    }

    private static string FormatBitcoinLikeAmount(double amount) {
        // Eight decimal places are exact in a double up to 2^53 units, which covers every supported coin supply.
        const double maxExactAmount = 90_071_992.54740991d;
        const decimal smallestUnit = 0.00000001m;
        var exact = amount > 0d && amount <= maxExactAmount
            ? ParseShortestText(amount, amount, 17, text => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture))
            : 0m;
        if (exact < smallestUnit) {
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be at least 0.00000001 and within the coin supply.");
        }
        return Math.Round(exact, 8, MidpointRounding.AwayFromZero).ToString("0.########", CultureInfo.InvariantCulture);
    }

    private static decimal MoneroAmountFromSingle(float amount) {
        const decimal smallestUnit = 0.000000000001m;
        var exact = amount > 0f && amount <= (float)MaxMoneroAmount
            ? ParseShortestText(amount, amount, 9, text => float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture))
            : 0m;
        if (exact < smallestUnit) {
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be at least 0.000000000001 and within the Monero range.");
        }
        return Math.Round(exact, 12, MidpointRounding.AwayFromZero);
    }

    // The "R" format is not the shortest text on .NET Framework, so search for the digits the caller wrote.
    private static decimal ParseShortestText(IFormattable value, double widened, int maxDigits, Func<string, double> parse) {
        var expectedBits = BitConverter.DoubleToInt64Bits(widened);
        var text = string.Empty;
        for (var digits = 1; digits <= maxDigits; digits++) {
            text = value.ToString("G" + digits.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
            if (BitConverter.DoubleToInt64Bits(parse(text)) == expectedBits) break;
        }
        return decimal.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    // Monero stores amounts as unsigned 64-bit counts of 0.000000000001 XMR.
    private const decimal MaxMoneroAmount = 18446744.073709551615m;

    private static string FormatMoneroAmount(decimal amount) {
        if (amount <= 0m || amount > MaxMoneroAmount) {
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be greater than 0 and within the Monero range.");
        }
        if (Math.Round(amount, 12) != amount) {
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount must not have more than 12 decimal places.");
        }
        return amount.ToString("0.############", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Builds a Shadowsocks URI payload.
    /// </summary>
    public static QrPayloadData ShadowSocks(string hostname, int port, string password, QrShadowSocksMethod method, string? tag = null) {
        return ShadowSocks(hostname, port, password, method, null, tag);
    }

    /// <summary>
    /// Builds a Shadowsocks URI payload with parameters.
    /// </summary>
    public static QrPayloadData ShadowSocks(string hostname, int port, string password, QrShadowSocksMethod method, Dictionary<string, string>? parameters, string? tag = null) {
        if (port < 1 || port > 65535) throw new ArgumentOutOfRangeException(nameof(port), "Port must be between 1 and 65535.");
        var host = Uri.CheckHostName(hostname) == UriHostNameType.IPv6 ? "[" + hostname + "]" : hostname;
        var methodStr = ShadowSocksMethodToString(method);

        string payload;
        if (parameters is null || parameters.Count == 0) {
            var core = $"{methodStr}:{password}@{host}:{port}";
            var b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(core));
            payload = "ss://" + b64 + (string.IsNullOrEmpty(tag) ? string.Empty : ("#" + tag));
        } else {
            var core = methodStr + ":" + password;
            var b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(core)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
            var paramText = string.Join("&", parameters.Select(kv => UrlEncode(kv.Key) + "=" + UrlEncode(kv.Value)).ToArray());
            payload = $"ss://{b64}@{host}:{port}/?{paramText}" + (string.IsNullOrEmpty(tag) ? string.Empty : ("#" + tag));
        }

        return new QrPayloadData(payload);
    }

    /// <summary>
    /// Builds an otpauth URI payload for HOTP/TOTP.
    /// </summary>
    public static QrPayloadData OneTimePassword(
        OtpAuthType type,
        string secretBase32,
        string? label = null,
        string? issuer = null,
        OtpAlgorithm algorithm = OtpAlgorithm.Sha1,
        int digits = 6,
        int? period = 30,
        int? counter = null) {
        if (string.IsNullOrWhiteSpace(secretBase32)) throw new InvalidOperationException("Secret must be a filled out base32 encoded string");
        var secret = secretBase32.Replace(" ", "");
        var issuerEscaped = string.IsNullOrEmpty(issuer) ? null : Uri.EscapeDataString(issuer);
        var labelEscaped = string.IsNullOrEmpty(label) ? null : Uri.EscapeDataString(label);
        if (!string.IsNullOrEmpty(issuer) && issuer!.IndexOf(':') >= 0) throw new InvalidOperationException("Issuer must not have a ':'");
        if (!string.IsNullOrEmpty(label) && label!.IndexOf(':') >= 0) throw new InvalidOperationException("Label must not have a ':'");

        var sb = new StringBuilder();
        sb.Append(type == OtpAuthType.Totp ? "otpauth://totp/" : "otpauth://hotp/");
        if (!string.IsNullOrEmpty(issuerEscaped) && !string.IsNullOrEmpty(labelEscaped)) {
            sb.Append(issuerEscaped).Append(':').Append(labelEscaped);
        } else if (!string.IsNullOrEmpty(issuerEscaped)) {
            sb.Append(issuerEscaped);
        } else if (!string.IsNullOrEmpty(labelEscaped)) {
            sb.Append(labelEscaped);
        }
        sb.Append("?secret=").Append(secret);
        if (!string.IsNullOrEmpty(issuerEscaped)) sb.Append("&issuer=").Append(issuerEscaped);
        if (algorithm != OtpAlgorithm.Sha1) sb.Append("&algorithm=").Append(algorithm == OtpAlgorithm.Sha256 ? "SHA256" : "SHA512");
        if (digits != 6) sb.Append("&digits=").Append(digits);

        if (type == OtpAuthType.Hotp) {
            sb.Append("&counter=").Append(counter ?? 1);
        } else {
            if (!period.HasValue) throw new InvalidOperationException("Period must be set when using TOTP.");
            if (period.Value != 30) sb.Append("&period=").Append(period.Value);
        }

        return new QrPayloadData(sb.ToString());
    }

    private static string ShadowSocksMethodToString(QrShadowSocksMethod method) {
        return method switch {
            QrShadowSocksMethod.Chacha20IetfPoly1305 => "chacha20-ietf-poly1305",
            QrShadowSocksMethod.Aes128Gcm => "aes-128-gcm",
            QrShadowSocksMethod.Aes192Gcm => "aes-192-gcm",
            QrShadowSocksMethod.Aes256Gcm => "aes-256-gcm",
            QrShadowSocksMethod.XChacha20IetfPoly1305 => "xchacha20-ietf-poly1305",
            QrShadowSocksMethod.Aes128Cfb => "aes-128-cfb",
            QrShadowSocksMethod.Aes192Cfb => "aes-192-cfb",
            QrShadowSocksMethod.Aes256Cfb => "aes-256-cfb",
            QrShadowSocksMethod.Aes128Ctr => "aes-128-ctr",
            QrShadowSocksMethod.Aes192Ctr => "aes-192-ctr",
            QrShadowSocksMethod.Aes256Ctr => "aes-256-ctr",
            QrShadowSocksMethod.Camellia128Cfb => "camellia-128-cfb",
            QrShadowSocksMethod.Camellia192Cfb => "camellia-192-cfb",
            QrShadowSocksMethod.Camellia256Cfb => "camellia-256-cfb",
            QrShadowSocksMethod.Chacha20Ietf => "chacha20-ietf",
            QrShadowSocksMethod.Aes256Cb => "aes-256-cfb",
            QrShadowSocksMethod.Aes128Ofb => "aes-128-ofb",
            QrShadowSocksMethod.Aes192Ofb => "aes-192-ofb",
            QrShadowSocksMethod.Aes256Ofb => "aes-256-ofb",
            QrShadowSocksMethod.Aes128Cfb1 => "aes-128-cfb1",
            QrShadowSocksMethod.Aes192Cfb1 => "aes-192-cfb1",
            QrShadowSocksMethod.Aes256Cfb1 => "aes-256-cfb1",
            QrShadowSocksMethod.Aes128Cfb8 => "aes-128-cfb8",
            QrShadowSocksMethod.Aes192Cfb8 => "aes-192-cfb8",
            QrShadowSocksMethod.Aes256Cfb8 => "aes-256-cfb8",
            QrShadowSocksMethod.Chacha20 => "chacha20",
            QrShadowSocksMethod.BfCfb => "bf-cfb",
            QrShadowSocksMethod.Rc4Md5 => "rc4-md5",
            QrShadowSocksMethod.Salsa20 => "salsa20",
            QrShadowSocksMethod.DesCfb => "des-cfb",
            QrShadowSocksMethod.IdeaCfb => "idea-cfb",
            QrShadowSocksMethod.Rc2Cfb => "rc2-cfb",
            QrShadowSocksMethod.Cast5Cfb => "cast5-cfb",
            QrShadowSocksMethod.Salsa20Ctr => "salsa20-ctr",
            QrShadowSocksMethod.Rc4 => "rc4",
            QrShadowSocksMethod.SeedCfb => "seed-cfb",
            QrShadowSocksMethod.Table => "table",
            _ => "aes-256-gcm"
        };
    }

    private static string UrlEncode(string value) {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        var sb = new StringBuilder(value.Length);
        foreach (var c in value) {
            sb.Append(c switch {
                ' ' => "+",
                '\0' => "%00",
                '\t' => "%09",
                '\n' => "%0a",
                '\r' => "%0d",
                '\"' => "%22",
                '#' => "%23",
                '$' => "%24",
                '%' => "%25",
                '&' => "%26",
                '\'' => "%27",
                '+' => "%2b",
                ',' => "%2c",
                '/' => "%2f",
                ':' => "%3a",
                ';' => "%3b",
                '<' => "%3c",
                '=' => "%3d",
                '>' => "%3e",
                '?' => "%3f",
                '@' => "%40",
                '[' => "%5b",
                '\\' => "%5c",
                ']' => "%5d",
                '^' => "%5e",
                '`' => "%60",
                '{' => "%7b",
                '|' => "%7c",
                '}' => "%7d",
                '~' => "%7e",
                _ => c.ToString()
            });
        }
        return sb.ToString();
    }
}
