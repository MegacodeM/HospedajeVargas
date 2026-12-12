using HospedajeVargas.Api.Orchestration;
using Xunit;

namespace Hv.UnitTests;
public sealed class OperationsBoardRulesTests
{
    [Theory]
    [InlineData(0,11,59,false)]
    [InlineData(0,12,0,false)]
    [InlineData(0,12,1,true)]
    [InlineData(-1,9,0,true)]
    [InlineData(1,23,0,false)]
    public void Overdue_uses_the_historical_local_checkout_cutoff(int dayOffset,int hour,int minute,bool expected)
    {
        var today=new DateOnly(2026,12,11);
        Assert.Equal(expected,OperationsBoardRules.IsOverdue(today.AddDays(dayOffset),today,new TimeOnly(hour,minute),new TimeOnly(12,0)));
    }
}
