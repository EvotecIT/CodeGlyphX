using System;
using System.Globalization;
using System.Numerics;
using CodeGlyphX.Payloads;
using Xunit;

namespace CodeGlyphX.Tests;

public sealed class QrPayloadsNanoTests {
    // The genesis account and the burn account, both with valid checksums.
    private const string Genesis = "nano_3t6k35gi95xu6tergt6p69ck76ogmitsa8mnijtpxm9fkcm736xtoncuohr3";
    private const string Burn = "nano_1111111111111111111111111111111111111111111111111111hifc8npp";

    [Fact]
    public void Nano_WritesTheExactUriText() {
        Assert.Equal("nano:" + Genesis, QrPayloads.Nano(Genesis).Text);
        Assert.Equal(
            "nano:" + Genesis + "?amount=1000000000000000000000000000000&label=Alice%20%26%20Bob&message=Invoice%2042",
            QrPayloads.Nano(Genesis, BigInteger.Pow(10, 30), "Alice & Bob", "Invoice 42").Text);
        Assert.Equal("nano:" + Burn + "?amount=1", QrPayloads.Nano("nano:" + Burn, BigInteger.One).Text);
    }

    [Fact]
    public void Nano_AcceptsTheLegacyXrbPrefix() {
        var legacy = "xrb_" + Genesis.Substring(5);
        Assert.Equal("nano:" + legacy, QrPayloads.Nano(legacy).Text);
    }

    [Fact]
    public void Nano_AcceptsTheLargestAmount() {
        var max = BigInteger.Parse("340282366920938463463374607431768211455", CultureInfo.InvariantCulture);
        Assert.Equal("nano:" + Genesis + "?amount=340282366920938463463374607431768211455", QrPayloads.Nano(Genesis, max).Text);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("340282366920938463463374607431768211456")]
    public void Nano_RejectsAmountsOutsideTheRawRange(string amount) {
        var value = BigInteger.Parse(amount, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        Assert.Throws<ArgumentOutOfRangeException>(() => QrPayloads.Nano(Genesis, value));
    }

    [Theory]
    [InlineData("")]
    [InlineData("nano:")]
    // Checksum: last character changed.
    [InlineData("nano_3t6k35gi95xu6tergt6p69ck76ogmitsa8mnijtpxm9fkcm736xtoncuohr4")]
    // Public key: one character changed, checksum left as it was.
    [InlineData("nano_3t6k35gi96xu6tergt6p69ck76ogmitsa8mnijtpxm9fkcm736xtoncuohr3")]
    // First key character must be 1 or 3 (the four padding bits are zero).
    [InlineData("nano_4t6k35gi95xu6tergt6p69ck76ogmitsa8mnijtpxm9fkcm736xtoncuohr3")]
    // Characters outside the alphabet, wrong length, wrong prefix, upper case.
    [InlineData("nano_3t6k35gi95xu6tergt6p69ck76ogmitsa8mnijtpxm9fkcm736xtoncuohr0")]
    [InlineData("nano_3t6k35gi95xu6tergt6p69ck76ogmitsa8mnijtpxm9fkcm736xtoncuohr")]
    [InlineData("nano-3t6k35gi95xu6tergt6p69ck76ogmitsa8mnijtpxm9fkcm736xtoncuohr3")]
    [InlineData("NANO_3T6K35GI95XU6TERGT6P69CK76OGMITSA8MNIJTPXM9FKCM736XTONCUOHR3")]
    public void Nano_RejectsInvalidAddresses(string address) {
        Assert.Throws<ArgumentException>(() => QrPayloads.Nano(address));
    }

    [Fact]
    public void Nano_ReadsBackAsCryptoPaymentWithRawAmount() {
        var raw = QrPayloads.Nano(Genesis, BigInteger.Pow(10, 30), "Alice", "Invoice 42").Text;

        Assert.True(QrPayloadParser.TryParse(raw, out var parsed));
        Assert.Equal(QrPayloadType.Crypto, parsed.Type);
        Assert.True(parsed.TryGet<QrParsedData.Crypto>(out var crypto));
        Assert.Equal("nano", crypto.Scheme);
        Assert.Equal(Genesis, crypto.Address);
        Assert.Null(crypto.Amount);
        Assert.Equal(BigInteger.Pow(10, 30), crypto.AmountRaw);
        Assert.Equal("Alice", crypto.Label);
        Assert.Equal("Invoice 42", crypto.Message);
        Assert.True(QrPayloadParser.Validate(parsed).IsValid);
    }

    [Fact]
    public void Nano_WithoutAmountReadsBackWithoutAmount() {
        Assert.True(QrPayloadParser.TryParse(QrPayloads.Nano(Burn).Text, out var parsed));
        Assert.True(parsed.TryGet<QrParsedData.Crypto>(out var crypto));
        Assert.Equal(Burn, crypto.Address);
        Assert.Null(crypto.Amount);
        Assert.Null(crypto.AmountRaw);
    }

    [Fact]
    public void Nano_StrictValidationRejectsABadChecksum() {
        const string raw = "nano:nano_3t6k35gi95xu6tergt6p69ck76ogmitsa8mnijtpxm9fkcm736xtoncuohr4?amount=1";
        Assert.True(QrPayloadParser.TryParse(raw, out var parsed));
        var validation = QrPayloadParser.Validate(parsed);
        Assert.False(validation.IsValid);
        Assert.Contains("Nano address is invalid.", validation.Errors);
    }

    [Theory]
    [InlineData("-1", "Nano amount is invalid.")]
    [InlineData("", "Nano amount is invalid.")]
    [InlineData("abc", "Nano amount is invalid.")]
    [InlineData("1.5", "Nano amount is invalid.")]
    [InlineData("0", "Crypto amount must be positive.")]
    [InlineData("340282366920938463463374607431768211456", "Nano amount is out of range.")]
    public void Nano_StrictValidationRejectsABadAmount(string amount, string error) {
        Assert.True(QrPayloadParser.TryParse("nano:" + Genesis + "?amount=" + amount, out var parsed));
        var validation = QrPayloadParser.Validate(parsed);
        Assert.False(validation.IsValid);
        Assert.Contains(error, validation.Errors);
    }

    [Theory]
    [InlineData("nano:nano_3t6k35gi95xu6tergt6p69ck76ogmitsa8mnijtpxm9fkcm736xtoncuohr3")]
    [InlineData("nano:nano_3t6k35gi95xu6tergt6p69ck76ogmitsa8mnijtpxm9fkcm736xtoncuohr3?amount=1")]
    [InlineData("nano:nano_3t6k35gi95xu6tergt6p69ck76ogmitsa8mnijtpxm9fkcm736xtoncuohr3?amount=340282366920938463463374607431768211455")]
    public void Nano_StrictValidationAcceptsValidAmounts(string raw) {
        Assert.True(QrPayloadParser.TryParse(raw, out var parsed));
        var validation = QrPayloadParser.Validate(parsed);
        Assert.True(validation.IsValid, string.Join("; ", validation.Errors));
    }

    [Fact]
    public void OtherSchemesKeepTheDecimalAmount() {
        Assert.True(QrPayloadParser.TryParse("bitcoin:1BoatSLRHtKNngkdXEeobR76b53LETtpyT?amount=0.5", out var parsed));
        Assert.True(parsed.TryGet<QrParsedData.Crypto>(out var crypto));
        Assert.Equal(0.5m, crypto.Amount);
        Assert.Null(crypto.AmountRaw);
    }
}
