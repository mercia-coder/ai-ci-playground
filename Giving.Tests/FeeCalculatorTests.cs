using System.Globalization;

namespace Giving.Tests;

public class FeeCalculatorTests
{
    [Fact]
    public void NormalGift_ChurchReceivesGiftMinusFee()
    {
        var result = FeeCalculator.Calculate(100.00m);

        Assert.Equal(3.20m, result.Fee);            // 100 * 2.9% + 0.30
        Assert.Equal(100.00m, result.DonorCharged);
        Assert.Equal(96.80m, result.ChurchReceives);
    }

    [Fact]
    public void VerySmallGift_FixedFeeDominates()
    {
        var result = FeeCalculator.Calculate(1.00m);

        Assert.Equal(0.33m, result.Fee);            // 0.029 + 0.30 = 0.329 -> 0.33
        Assert.Equal(1.00m, result.DonorCharged);
        Assert.Equal(0.67m, result.ChurchReceives);
    }

    [Fact]
    public void VeryLargeGift_CalculatesWithoutPrecisionLoss()
    {
        var result = FeeCalculator.Calculate(1_000_000.00m);

        Assert.Equal(29_000.30m, result.Fee);
        Assert.Equal(970_999.70m, result.ChurchReceives);
    }

    [Fact]
    public void MidpointFee_RoundsAwayFromZero()
    {
        // 5.00 * 0.029 + 0.30 = 0.445 -> 0.45 (banker's rounding would give 0.44)
        var result = FeeCalculator.Calculate(5.00m);

        Assert.Equal(0.45m, result.Fee);
        Assert.Equal(4.55m, result.ChurchReceives);
    }

    [Fact]
    public void DonorCoversFee_ChurchReceivesFullGift()
    {
        var result = FeeCalculator.Calculate(100.00m, donorCoversFee: true);

        // (100 + 0.30) / 0.971 = 103.2955... -> 103.30
        Assert.Equal(103.30m, result.DonorCharged);
        Assert.Equal(3.30m, result.Fee);
        Assert.Equal(100.00m, result.ChurchReceives);
    }

    [Fact]
    public void DonorCoversFee_VerySmallGift()
    {
        var result = FeeCalculator.Calculate(1.00m, donorCoversFee: true);

        // (1 + 0.30) / 0.971 = 1.3388... -> 1.34
        Assert.Equal(1.34m, result.DonorCharged);
        Assert.Equal(0.34m, result.Fee);
        Assert.Equal(1.00m, result.ChurchReceives);
    }

    [Fact]
    public void DonorCoversFee_VeryLargeGift()
    {
        var result = FeeCalculator.Calculate(1_000_000.00m, donorCoversFee: true);

        // (1,000,000.30) / 0.971 = 1,029,866.4263... -> 1,029,866.43
        Assert.Equal(1_029_866.43m, result.DonorCharged);
        Assert.Equal(29_866.43m, result.Fee);
        Assert.Equal(1_000_000.00m, result.ChurchReceives);
    }

    [Theory]
    [InlineData("1.00")]
    [InlineData("10.00")]
    [InlineData("25.00")]
    [InlineData("100.00")]
    [InlineData("1234.56")]
    public void DonorCoversFee_ProcessorFeeOnChargeLeavesFullGift(string gift)
    {
        // Attributes can't hold decimal literals, so parse from a string (never via double).
        decimal giftAmount = decimal.Parse(gift, CultureInfo.InvariantCulture);
        var result = FeeCalculator.Calculate(giftAmount, donorCoversFee: true);

        // What the processor actually takes from the charged amount.
        decimal processorFee = Math.Round(
            result.DonorCharged * FeeCalculator.PercentageRate + FeeCalculator.FixedFee,
            2, MidpointRounding.AwayFromZero);

        Assert.Equal(giftAmount, result.DonorCharged - processorFee);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-0.01")]
    [InlineData("-100")]
    public void ZeroOrNegativeGift_Throws(string gift)
    {
        decimal giftAmount = decimal.Parse(gift, CultureInfo.InvariantCulture);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => FeeCalculator.Calculate(giftAmount));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => FeeCalculator.Calculate(giftAmount, donorCoversFee: true));
    }

    [Theory]
    [InlineData("0.01")]   // fee 0.30
    [InlineData("0.10")]   // fee 0.30
    [InlineData("0.30")]   // fee 0.3087 -> 0.31
    public void GiftSmallerThanFee_DonorDoesNotCover_Throws(string gift)
    {
        decimal giftAmount = decimal.Parse(gift, CultureInfo.InvariantCulture);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => FeeCalculator.Calculate(giftAmount));
    }

    [Theory]
    [InlineData("0.01")]
    [InlineData("0.10")]
    [InlineData("0.30")]
    public void GiftSmallerThanFee_DonorCoversFee_IsAllowed(string gift)
    {
        decimal giftAmount = decimal.Parse(gift, CultureInfo.InvariantCulture);

        var result = FeeCalculator.Calculate(giftAmount, donorCoversFee: true);

        Assert.Equal(giftAmount, result.ChurchReceives);
    }

    [Fact]
    public void GiftEqualToFee_DonorDoesNotCover_Throws()
    {
        // 0.31 * 0.029 + 0.30 = 0.30899 -> 0.31, so the gift equals the fee
        // and the church would receive 0.00.
        Assert.Throws<ArgumentOutOfRangeException>(
            () => FeeCalculator.Calculate(0.31m));
    }

    [Fact]
    public void GiftEqualToFee_DonorCoversFee_IsAllowed()
    {
        var result = FeeCalculator.Calculate(0.31m, donorCoversFee: true);

        // (0.31 + 0.30) / 0.971 = 0.6282... -> 0.63
        Assert.Equal(0.63m, result.DonorCharged);
        Assert.Equal(0.31m, result.ChurchReceives);
    }

    [Fact]
    public void SmallestGiftAboveFee_ChurchReceivesOneCent()
    {
        // 0.32 * 0.029 + 0.30 = 0.30928 -> 0.31
        var result = FeeCalculator.Calculate(0.32m);

        Assert.Equal(0.31m, result.Fee);
        Assert.Equal(0.01m, result.ChurchReceives);
    }

    [Theory]
    [InlineData("10.005")]
    [InlineData("10.001")]
    [InlineData("0.001")]
    [InlineData("0.009")]
    [InlineData("100.999")]
    [InlineData("1000000.0001")]
    public void GiftWithFractionOfCent_Throws(string gift)
    {
        decimal giftAmount = decimal.Parse(gift, CultureInfo.InvariantCulture);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => FeeCalculator.Calculate(giftAmount, donorCoversFee: false));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => FeeCalculator.Calculate(giftAmount, donorCoversFee: true));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GiftWithTrailingZeros_IsAllowed(bool donorCoversFee)
    {
        // 10.000m has scale 3 but is still a whole number of cents.
        var result = FeeCalculator.Calculate(10.000m, donorCoversFee);
        var expected = FeeCalculator.Calculate(10.00m, donorCoversFee);

        Assert.Equal(expected, result);
    }
}
