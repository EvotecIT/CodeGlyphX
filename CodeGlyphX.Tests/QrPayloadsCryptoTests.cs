using System;
using System.Globalization;
using CodeGlyphX.Payloads;
using Xunit;

namespace CodeGlyphX.Tests;

public sealed class QrPayloadsCryptoTests {
    [Fact]
    public void Monero_UsesTheSchemeAndParametersWalletsParse() {
        Assert.Equal("monero:48addr", QrPayloads.Monero("48addr").Text);
        Assert.Equal(
            "monero:48addr?recipient_name=Alice%20%26%20Bob&tx_amount=1.25&tx_description=Invoice%2042",
            QrPayloads.Monero("48addr", 1.25m, "Alice & Bob", "Invoice 42").Text);
        Assert.Equal("monero:48addr?tx_payment_id=abc", QrPayloads.Monero("monero:48addr", paymentId: "abc").Text);
    }

    [Theory]
    [InlineData("123456.789")]
    [InlineData("0.000000000001")]
    [InlineData("18446744.073709551615")]
    public void Monero_DecimalAmountIsExact(string amount) {
        var value = decimal.Parse(amount, CultureInfo.InvariantCulture);
        Assert.Equal("monero:48addr?tx_amount=" + amount, QrPayloads.Monero("48addr", value).Text);
    }

    [Fact]
    public void Monero_SinglePrecisionAmountNeverUsesExponentNotation() {
        Assert.Equal("monero:48addr?tx_amount=0.00001", QrPayloads.Monero("48addr", 0.00001f).Text);
        Assert.Equal("monero:48addr?tx_amount=0.1", QrPayloads.Monero("48addr", 0.1f).Text);
        Assert.Equal("monero:48addr?tx_amount=0.12345678", QrPayloads.Monero("48addr", 0.12345678f).Text);
        Assert.Equal("monero:48addr?tx_amount=0.000000000001", QrPayloads.Monero("48addr", 1e-12f).Text);
    }

    [Fact]
    public void Monero_IntegerAmountKeepsTheOriginalParameterOrder() {
        Assert.Equal("monero:48addr?tx_payment_id=abc&tx_amount=2", QrPayloads.Monero("48addr", 2, "abc").Text);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("0.0000000000001")]
    [InlineData("18446744.073709551616")]
    public void Monero_RejectsAmountsItCannotRepresent(string amount) {
        var value = decimal.Parse(amount, CultureInfo.InvariantCulture);
        Assert.Throws<ArgumentOutOfRangeException>(() => QrPayloads.Monero("48addr", value));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(9e-13f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Monero_RejectsInvalidSinglePrecisionAmounts(float amount) {
        Assert.Throws<ArgumentOutOfRangeException>(() => QrPayloads.Monero("48addr", amount));
    }

    [Theory]
    [InlineData(0.00000001, "0.00000001")]
    [InlineData(0.5, "0.5")]
    [InlineData(50, "50")]
    [InlineData(20999999.12345678, "20999999.12345678")]
    [InlineData(83999999.12345678, "83999999.12345678")]
    [InlineData(34000000.0000006, "34000000.0000006")]
    [InlineData(40000000.0000006, "40000000.0000006")]
    public void BitcoinLike_KeepsEverySmallestUnit(double amount, string expected) {
        Assert.Equal("bitcoin:bc1qexample?amount=" + expected, QrPayloads.BitcoinLike(QrBitcoinLikeType.Bitcoin, "bc1qexample", amount).Text);
    }

    [Theory]
    [InlineData(-1.5)]
    [InlineData(0.000000009)]
    [InlineData(100000000)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void BitcoinLike_RejectsAmountsInsteadOfDroppingThem(double amount) {
        Assert.Throws<ArgumentOutOfRangeException>(() => QrPayloads.BitcoinLike(QrBitcoinLikeType.Bitcoin, "bc1qexample", amount));
    }

    [Fact]
    public void BitcoinLike_ZeroRequestsNoSpecificAmount() {
        Assert.Equal("bitcoin:bc1qexample", QrPayloads.BitcoinLike(QrBitcoinLikeType.Bitcoin, "bc1qexample", 0).Text);
    }

    [Theory]
    [InlineData("qexample")]
    [InlineData("bitcoincash:qexample")]
    public void BitcoinLike_WritesTheCashAddressPrefixOnce(string address) {
        Assert.Equal("bitcoincash:qexample", QrPayloads.BitcoinLike(QrBitcoinLikeType.BitcoinCash, address).Text);
    }

    [Fact]
    public void Builders_RejectAnAddressThatIsOnlyAScheme() {
        Assert.Throws<ArgumentException>(() => QrPayloads.Monero("monero:"));
        Assert.Throws<ArgumentException>(() => QrPayloads.BitcoinLike(QrBitcoinLikeType.BitcoinCash, "bitcoincash:"));
    }
}
