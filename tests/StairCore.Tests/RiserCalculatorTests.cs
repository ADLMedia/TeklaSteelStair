using System;
using System.Linq;
using StairCore.Engines;
using StairCore.Models;
using Xunit;

namespace StairCore.Tests
{
    public class RiserCalculatorTests
    {
        [Fact]
        public void EqualRisers_SumToTotalRise()
        {
            var p = new StairParameters { UseCustomElevations = true, StartElevation = 500, EndElevation = 3700, AutoRiserCount = false, RiserCount = 18 };
            var r = RiserCalculator.Calculate(p);
            Assert.Equal(3200.0, r.TotalRise, 6);
            Assert.Equal(3200.0, r.RiserHeight * 18, 6);
            Assert.Equal(3200.0 / 18, r.RiserHeight, 9);
        }

        [Fact]
        public void PickedRise_UsedWhenNoCustomElevations()
        {
            var p = new StairParameters { UseCustomElevations = false, PickedVerticalRise = 2800, AutoRiserCount = false, RiserCount = 16 };
            Assert.Equal(175.0, RiserCalculator.Calculate(p).RiserHeight, 9);
        }

        [Theory]
        [InlineData(false, 16)]
        [InlineData(true, 17)]
        public void TreadCount_DependsOnTopTread(bool top, int expected)
        {
            var p = new StairParameters { AutoRiserCount = false, RiserCount = 17, IncludeTopTread = top };
            Assert.Equal(expected, RiserCalculator.Calculate(p).TreadCount);
        }

        [Fact]
        public void AutoGoing_FromSpan()
        {
            var p = new StairParameters { AutoRiserCount = false, RiserCount = 11, AutoGoingFromSpan = true, PickedHorizontalSpan = 2500 };
            var r = RiserCalculator.Calculate(p);
            Assert.Equal(250.0, r.ActualGoing, 9);
            Assert.Equal(2500.0, r.TotalRun, 9);
        }

        [Fact]
        public void ExplicitGoing_WhenAutoOff()
        {
            var p = new StairParameters { Going = 280, AutoGoingFromSpan = false, PickedHorizontalSpan = 9999 };
            Assert.Equal(280.0, RiserCalculator.Calculate(p).ActualGoing, 9);
        }

        [Theory]
        [InlineData(3000, 17)]
        [InlineData(2000, 11)]
        [InlineData(3500, 20)]
        [InlineData(250, 2)]
        public void RecommendRiserCount_IsErgonomic(double rise, int expected)
        {
            Assert.Equal(expected, RiserCalculator.RecommendRiserCount(rise));
        }

        [Fact]
        public void AutoRiserCount_UsesRecommended()
        {
            var p = new StairParameters { UseCustomElevations = false, PickedVerticalRise = 2800, AutoRiserCount = true, RiserCount = 0 };
            Assert.Empty(p.Validate());
            var r = RiserCalculator.Calculate(p);
            Assert.Equal(16, r.RiserCount);
            Assert.Equal(175.0, r.RiserHeight, 6);
        }

        [Fact]
        public void Validate_RejectsBadInput()
        {
            Assert.NotEmpty(new StairParameters { AutoRiserCount = false, RiserCount = 1 }.Validate());
            Assert.NotEmpty(new StairParameters { UseCustomElevations = true, StartElevation = 100, EndElevation = 100 }.Validate());
            Assert.Empty(new StairParameters().Validate());
        }
    }
}
