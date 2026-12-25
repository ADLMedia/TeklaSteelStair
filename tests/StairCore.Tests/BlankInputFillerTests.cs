using System;
using System.Collections.Generic;
using StairCore.Models;
using Xunit;

namespace StairCore.Tests
{
    public class BlankInputFillerTests
    {
        private class Data
        {
            public int Layout = int.MinValue;
            public int StringerType = -1;
            public double StairWidth = 0;
            public double Going = double.NaN;
            public double RlGrabZOff = -50;
            public double FlightGap = 0;
            public double PlateWidth = 300;
            public string StringerProfile = "  ";
            public string StringerMaterial = null;
            public string BoltDel = "";
            public string RlSpcList = "";
        }

        private static readonly Dictionary<string, string> BuiltIn = new Dictionary<string, string>
        {
            { "Layout", "0" }, { "StringerType", "1" }, { "StairWidth", "1000" }, { "Going", "280" }, { "PlateWidth", "280" },
            { "StringerProfile", "P200*100*2" }, { "StringerMaterial", "S235JR" }, { "BoltDel", "" }
        };

        private static bool Unset(object v) { return v is int i && i == int.MinValue || v is double d && d == int.MinValue || v is string s && s == ""; }

        [Fact]
        public void BlankAndInvalid_GetUsableValues_RealValuesStay()
        {
            var lastUsed = new Dictionary<string, string> { { "Going", "300" }, { "StairWidth", "-5" }, { "BoltDel", "1 4" }, { "RlSpcList", "900 900" } };
            int n;
            var src = new Data();
            Data d = BlankInputFiller.Fill(src, lastUsed, BuiltIn, Unset, out n);

            Assert.Equal(0, d.Layout);
            Assert.Equal(1, d.StringerType);
            Assert.Equal(1000, d.StairWidth);   // last used value is invalid -> built-in
            Assert.Equal(300, d.Going);         // last used value wins
            Assert.Equal("P200*100*2", d.StringerProfile);
            Assert.Equal("S235JR", d.StringerMaterial);
            Assert.Equal(-50, d.RlGrabZOff);    // negative is meaningful here
            Assert.Equal(0, d.FlightGap);
            Assert.Equal(300, d.PlateWidth);
            Assert.Equal("", d.BoltDel);        // blank means "none", never another stair's list
            Assert.Equal("", d.RlSpcList);
            Assert.Equal(6, n);
            Assert.Equal(0, src.StairWidth);    // input object untouched
        }
    }
}
