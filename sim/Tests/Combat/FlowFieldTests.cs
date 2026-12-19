using DaoTriThuc.Domain.Combat.Map;
using NUnit.Framework;

namespace DaoTriThuc.Tests.Combat
{
    public class FlowFieldTests
    {
        [Test]
        public void PedestalRemainsSolidWhenAnOverlappingStructureFalls()
        {
            var grid = new CombatGrid(3, 1, 2000);
            var field = new FlowField(grid, new GridCell(2, 0), 6);
            var pad = new GridCell(1, 0);
            field.SetCost(pad, 0);
            field.SetBlocked(pad, true);
            field.SetBlocked(pad, false);
            Assert.That(field.DistanceAt(new GridCell(0, 0)), Is.EqualTo(long.MaxValue));
            Assert.That(field.StepsTo(2)[0], Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void RoutesAroundExpensiveBlockAndRefreshesWhenItFalls()
        {
            var grid = new CombatGrid(5, 3, 2000);
            var source = new GridCell(0, 1);
            var obstacle = new GridCell(2, 1);
            var field = new FlowField(grid, new GridCell(4, 1), 6);
            field.SetBlocked(obstacle, true);

            Assert.That(field.DistanceAt(source), Is.EqualTo(6));
            Assert.That(field.TryGetNextCell(grid.Center(new GridCell(1, 1)), out GridCell detour), Is.True);
            Assert.That(detour, Is.EqualTo(new GridCell(1, 0)));

            field.SetBlocked(obstacle, false);
            Assert.That(field.DistanceAt(source), Is.EqualTo(4));
            Assert.That(field.TryGetNextCell(grid.Center(new GridCell(1, 1)), out GridCell direct), Is.True);
            Assert.That(direct, Is.EqualTo(obstacle));
        }

        [Test]
        public void ChoosesBlockedCellWhenDetourCostsMore()
        {
            var grid = new CombatGrid(5, 7, 2000);
            var field = new FlowField(grid, new GridCell(4, 3), 6);
            for (int row = 0; row < 6; row++)
            {
                field.SetBlocked(new GridCell(2, row), true);
            }

            var source = new GridCell(1, 3);
            Assert.That(field.DistanceAt(source), Is.EqualTo(8));
            Assert.That(field.TryGetNextCell(new PositionMm(3999, 6000), out GridCell next), Is.True);
            Assert.That(next, Is.EqualTo(new GridCell(2, 3)));
            Assert.That(field.IsBlocked(next), Is.True);
        }

        [Test]
        public void ReportsNoDirectionAtTargetOrOutsideGrid()
        {
            var grid = new CombatGrid(2, 2, 2000);
            var goal = new GridCell(1, 1);
            var field = new FlowField(grid, goal, 6);

            Assert.That(field.DistanceAt(goal), Is.Zero);
            Assert.That(field.TryGetNextCell(grid.Center(goal), out _), Is.False);
            Assert.That(field.TryGetNextCell(new PositionMm(-1, 100), out _), Is.False);
            Assert.That(field.TryGetNextCell(new PositionMm(4000, 100), out _), Is.False);
        }
    }
}
