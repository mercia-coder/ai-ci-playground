namespace Giving;

/// <summary>
/// The result of calculating the processing fee for a single gift.
/// </summary>
/// <param name="GiftAmount">The amount the donor intends to give.</param>
/// <param name="Fee">The processing fee, rounded to cents.</param>
/// <param name="DonorCharged">The total charged to the donor's card.</param>
/// <param name="ChurchReceives">The amount the church receives after the fee.</param>
public sealed record FeeResult(
    decimal GiftAmount,
    decimal Fee,
    decimal DonorCharged,
    decimal ChurchReceives);

/// <summary>
/// Calculates card processing fees for gifts: 2.9% + $0.30 per gift.
/// </summary>
public static class FeeCalculator
{
    public const decimal PercentageRate = 0.029m;
    public const decimal FixedFee = 0.30m;

    /// <summary>
    /// Calculates the processing fee for a gift.
    /// </summary>
    /// <param name="giftAmount">
    /// The gift amount. Must be greater than zero and in whole cents (at most two
    /// decimal places, e.g. 10.05). Trailing zeros such as 10.050 are allowed.
    /// </param>
    /// <param name="donorCoversFee">
    /// When true, the donor is charged extra so that, after the processor takes
    /// 2.9% + $0.30 of the total charge, the church receives the full gift amount.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The gift is zero or less, the gift has fractions of a cent (more than two
    /// non-zero decimal places, e.g. 10.005), or the donor does not cover the fee and the gift
    /// is smaller than or equal to the fee (the church would receive nothing or a
    /// negative amount).
    /// </exception>
    public static FeeResult Calculate(decimal giftAmount, bool donorCoversFee = false)
    {
        if (giftAmount <= 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(giftAmount), giftAmount, "Gift amount must be greater than zero.");
        }

        if (giftAmount != Round(giftAmount))
        {
            throw new ArgumentOutOfRangeException(
                nameof(giftAmount), giftAmount,
                "Gift amount must be in whole cents (at most two decimal places).");
        }

        if (donorCoversFee)
        {
            // Gross up: charge = (gift + fixed) / (1 - rate), so that
            // charge - (charge * rate + fixed) == gift.
            decimal charge = Round((giftAmount + FixedFee) / (1m - PercentageRate));
            return new FeeResult(
                GiftAmount: giftAmount,
                Fee: charge - giftAmount,
                DonorCharged: charge,
                ChurchReceives: giftAmount);
        }

        decimal fee = Round(giftAmount * PercentageRate + FixedFee);
        if (giftAmount <= fee)
        {
            throw new ArgumentOutOfRangeException(
                nameof(giftAmount), giftAmount,
                $"Gift amount must be larger than the processing fee of {fee:0.00}, " +
                "otherwise the church receives nothing. " +
                "Choose a larger gift or let the donor cover the fee.");
        }

        return new FeeResult(
            GiftAmount: giftAmount,
            Fee: fee,
            DonorCharged: giftAmount,
            ChurchReceives: giftAmount - fee);
    }

    private static decimal Round(decimal amount) =>
        Math.Round(amount, 2, MidpointRounding.AwayFromZero);
}
