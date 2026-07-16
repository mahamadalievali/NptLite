namespace NptLite.Bank.Services;
//рассчет комиссиий
public class CommissionCalculator : ICommissionCalculator
{
    public decimal Calculate(decimal amount) => amount switch
    {
        <= 0m       => 0m,
        <= 20000m   => 10m,
        <= 100000m  => 35m,
        <= 500000m  => 50m,
        <= 1000000m => 70m,
        _           => 150m
    };
}
