namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Persistence.Migrations;

public sealed class MarkingLog(int? cutOffInStep)
{
    private int _steps;

    public int Steps => _steps;

    public void Step()
    {
        if (Interlocked.Increment(ref _steps) == cutOffInStep)
        {
            throw new InvalidOperationException("The migrator was cut off before the step committed.");
        }
    }
}
