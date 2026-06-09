using Xunit;

public class CalculatorTests
{
    [Fact]
    public void TestDivide()
    {
        var calculator = new Calculator();
        Assert.Equal(5, calculator.Divide(10, 2));
    }
}
