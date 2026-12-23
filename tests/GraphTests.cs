using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace WinSpeed.Tests
{
    public class GraphTests
    {
        [Fact]
        public void ThinningKeepsPeaks()
        {
            var t0 = new DateTime(2026, 1, 1);
            var pts = new List<SpeedHistory.Point>();
            for (int i = 0; i < 14400; i++) pts.Add(new SpeedHistory.Point { T = t0.AddSeconds(i * 0.25), Rx = i == 7001 ? 999 : 1, Tx = 2 });
            var thin = SpeedGraph.Thin(pts, t0, 3600, 500);
            Assert.InRange(thin.Count, 2, 501);
            Assert.Equal(999, thin.Max(p => p.Rx));
        }

        [Fact]
        public void HistoryDropsTheOldest()
        {
            var h = new SpeedHistory(3);
            for (int i = 1; i <= 5; i++) h.Add(DateTime.Today, i, 0);
            Assert.Equal(3, h.Count);
            Assert.Equal(3, h[0].Rx);
            Assert.Equal(5, h[2].Rx);
        }
    }
}
