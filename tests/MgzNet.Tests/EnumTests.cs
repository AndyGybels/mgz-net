using MgzNet;
using MgzNet.Fast;

namespace MgzNet.Tests;

public class EnumTests
{
    [Fact]
    public void ActionValuesMatchUpstream()
    {
        Assert.Equal(129, (int)ActionType.DeQueue);
        Assert.Equal(255, (int)ActionType.Postgame);
        Assert.Equal(-1, (int)ActionType.Error);
        Assert.Equal(105, (int)ActionType.Wall);
        Assert.Equal(196, (int)ActionType.DeTribute);
    }

    [Fact]
    public void ConstantsPorted()
    {
        Assert.Equal("Arabia", Constants.DeMapNames[9]);
        Assert.Equal("standard", Constants.Speeds[169]);
    }

    [Fact]
    public void PythonNamesRoundTrip()
    {
        Assert.Equal("DE_QUEUE", ActionTypeNames.ToPython(ActionType.DeQueue));
        Assert.Equal("DE_107_A", ActionTypeNames.ToPython(ActionType.De107A));
        Assert.Equal("DE_UNKNOWN_131", ActionTypeNames.ToPython(ActionType.DeUnknown131));
        Assert.Equal("RATHA_ABILITY", ActionTypeNames.ToPython(ActionType.RathaAbility));
        Assert.Equal("BACK_TO_WORK", ActionTypeNames.ToPython(ActionType.BackToWork));
        Assert.Equal("POSTGAME", ActionTypeNames.ToPython(ActionType.Postgame));
    }
}
