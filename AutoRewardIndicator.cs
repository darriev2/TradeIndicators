#region Using declarations
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml.Serialization;
using NinjaTrader.Cbi;
using NinjaTrader.Gui;
using NinjaTrader.Gui.Chart;
using NinjaTrader.Gui.SuperDom;
using NinjaTrader.Data;
using NinjaTrader.NinjaScript;
using NinjaTrader.Core.FloatingPoint;
using NinjaTrader.NinjaScript.DrawingTools;
using Point = System.Windows.Point;
using NinjaTrader.Gui.Tools;
#endregion

namespace NinjaTrader.NinjaScript.Indicators
{
	public class AutoRewardIndicator : Indicator
	{
	    private double tickSize;
	
	    protected override void OnStateChange()
	    {
	        if (State == State.SetDefaults)
	        {
	            Description = "Auto Reward Indicator";
	            Name = "AutoRewardIndicator";
	            IsOverlay = true;
				Calculate = Calculate.OnBarClose;
				//IsChartOnly			= true;
	            NumberOfSwings = 2;
	            LookBackBars = 25;
	            TargetRiskRewardRatio = 1;
	            PointValue = 1;
	            StopOrder = false;
	            ShowStopLoss = false;
	            ShowEntryLevel = false;
	            ProfitTargetLine = Brushes.Green;
	            StopLossLine = Brushes.Red;
	            EntryLine = Brushes.Gray;
	        }
	        else if (State == State.Configure)
	        {
	            tickSize = TickSize;
	        }
	    }
	
	    protected override void OnBarUpdate()
	    {
	        if (CurrentBar < LookBackBars + 10)
	            return;
			RemoveDrawObjects();
			
	        bool bullish = Close[0] > (High[0] + Low[0]) / 2;
	
	        List<(double value, double valueSL, double risk, int ind)> results = bullish ? FindLongs() : FindShorts();
			
			int count = 0;
	        foreach (var result in results)
	        {
	            // Draw profit target line
	            Draw.Line(this, $"TargetLine{count}", false, result.ind, result.value, (count * 3 + 1) * -1, result.value, ProfitTargetLine, DashStyleHelper.Solid, 1);
				Draw.Text(this, $"TargetLineLevel{count}", PointValue == 1 ? result.risk.ToString() : $"${result.risk * PointValue}", (count * 3 + 4) * -1, result.value);
	
	            // Draw stop loss line
	            if (ShowStopLoss)
	            {
	                Draw.Line(this, $"StopLossLine{count}", false, result.ind, result.valueSL, -1, result.valueSL, StopLossLine, DashStyleHelper.Solid, 1);
	            }
	
	            // Draw entry level
	            if (ShowEntryLevel)
	            {
	                double entryValue = bullish ? High[0] + (StopOrder ? tickSize : 0) : Low[0] - (StopOrder ? tickSize : 0);
	                Draw.Line(this, $"EntryLine{count}", false, 1, entryValue, -1, entryValue, EntryLine, DashStyleHelper.Solid, 1);
	            }
				count++;
	        }
	    }
	
	    private List<(double value, double valueSL, double risk, int ind)> FindLongs()
	    {
	        double currentHigh = High[0];
	        var lowsIndex = new List<(double value, int index)>();
	        var results = new List<(double value, double valueSL, double risk, int ind)>();
	
	        for (int i = 0; i < LookBackBars + 10; i++)
	        {
	            if (i == 0 || Low[i] != Low[i - 1])
	            {
	                lowsIndex.Add((Low[i], i));
	            }
	        }
	
	        for (int j = 0; j < lowsIndex.Count - 1; j++)
	        {
	            bool isValidLow = (j == 0 || lowsIndex[j].value < lowsIndex[j - 1].value) && lowsIndex[j].value < lowsIndex[j + 1].value;
	
	            if (isValidLow)
	            {
	                double risk = (currentHigh - lowsIndex[j].value + tickSize + (StopOrder ? tickSize : 0)) * TargetRiskRewardRatio;
					
					if (results.Count == 0 || results[results.Count - 1].risk < risk) {
	                	results.Add((currentHigh + risk, lowsIndex[j].value - tickSize, risk, lowsIndex[j].index));
					}
	
	                if (results.Count == NumberOfSwings)
	                    break;
	            }
	        }
	
	        return results;
	    }
	
	    private List<(double value, double valueSL, double risk, int ind)> FindShorts()
	    {
	        double currentLow = Low[0];
	        var highsIndex = new List<(double value, int index)>();
	        var results = new List<(double value, double valueSL, double risk, int ind)>();
	
	        for (int i = 0; i < LookBackBars + 10; i++)
	        {
	            if (i == 0 || High[i] != High[i - 1])
	            {
	                highsIndex.Add((High[i], i));
	            }
	        }
	
	        for (int j = 0; j < highsIndex.Count - 1; j++)
	        {
	            bool isValidHigh = (j == 0 || highsIndex[j].value > highsIndex[j - 1].value) && highsIndex[j].value > highsIndex[j + 1].value;
	
	            if (isValidHigh)
	            {
	                double risk = (highsIndex[j].value - currentLow + tickSize + (StopOrder ? tickSize : 0)) * TargetRiskRewardRatio;
					
					if (results.Count == 0 || results[results.Count - 1].risk < risk) {
	                	results.Add((currentLow - risk, highsIndex[j].value + tickSize, risk, highsIndex[j].index));
					}
	
	                if (results.Count == NumberOfSwings)
	                    break;
	            }
	        }
	
	        return results;
	    }
	
	    #region Properties
	    [NinjaScriptProperty]
	    [Display(Name = "Number of Swings", Order = 1, GroupName = "Parameters")]
	    public int NumberOfSwings { get; set; }
	
	    [NinjaScriptProperty]
	    [Display(Name = "Look Back Bars", Order = 2, GroupName = "Parameters")]
	    public int LookBackBars { get; set; }
	
	    [NinjaScriptProperty]
	    [Display(Name = "Target Risk Reward Ratio", Order = 3, GroupName = "Parameters")]
	    public double TargetRiskRewardRatio { get; set; }
	
	    [NinjaScriptProperty]
	    [Display(Name = "Point Value", Order = 4, GroupName = "Parameters")]
	    public double PointValue { get; set; }
	
	    [NinjaScriptProperty]
	    [Display(Name = "Stop Order", Order = 5, GroupName = "Parameters")]
	    public bool StopOrder { get; set; }
	
	    [NinjaScriptProperty]
	    [Display(Name = "Show Stop Loss", Order = 6, GroupName = "Parameters")]
	    public bool ShowStopLoss { get; set; }
	
	    [NinjaScriptProperty]
	    [Display(Name = "Show Entry Level", Order = 7, GroupName = "Parameters")]
	    public bool ShowEntryLevel { get; set; }
	
	    [XmlIgnore]
	    [Display(Name = "Profit Target Line", Order = 8, GroupName = "Visuals")]
	    public Brush ProfitTargetLine { get; set; }
	
	    [Browsable(false)]
	    public string ProfitTargetLineSerializable
	    {
	        get { return Serialize.BrushToString(ProfitTargetLine); }
	        set { ProfitTargetLine = Serialize.StringToBrush(value); }
	    }
	
	    [XmlIgnore]
	    [Display(Name = "Stop Loss Line", Order = 9, GroupName = "Visuals")]
	    public Brush StopLossLine { get; set; }
	
	    [Browsable(false)]
	    public string StopLossLineSerializable
	    {
	        get { return Serialize.BrushToString(StopLossLine); }
	        set { StopLossLine = Serialize.StringToBrush(value); }
	    }
	
	    [XmlIgnore]
	    [Display(Name = "Entry Line", Order = 10, GroupName = "Visuals")]
	    public Brush EntryLine { get; set; }
	
	    [Browsable(false)]
	    public string EntryLineSerializable
	    {
	        get { return Serialize.BrushToString(EntryLine); }
	        set { EntryLine = Serialize.StringToBrush(value); }
	    }
	    #endregion
	}
}

#region NinjaScript generated code. Neither change nor remove.

namespace NinjaTrader.NinjaScript.Indicators
{
	public partial class Indicator : NinjaTrader.Gui.NinjaScript.IndicatorRenderBase
	{
		private AutoRewardIndicator[] cacheAutoRewardIndicator;
		public AutoRewardIndicator AutoRewardIndicator(int numberOfSwings, int lookBackBars, double targetRiskRewardRatio, double pointValue, bool stopOrder, bool showStopLoss, bool showEntryLevel)
		{
			return AutoRewardIndicator(Input, numberOfSwings, lookBackBars, targetRiskRewardRatio, pointValue, stopOrder, showStopLoss, showEntryLevel);
		}

		public AutoRewardIndicator AutoRewardIndicator(ISeries<double> input, int numberOfSwings, int lookBackBars, double targetRiskRewardRatio, double pointValue, bool stopOrder, bool showStopLoss, bool showEntryLevel)
		{
			if (cacheAutoRewardIndicator != null)
				for (int idx = 0; idx < cacheAutoRewardIndicator.Length; idx++)
					if (cacheAutoRewardIndicator[idx] != null && cacheAutoRewardIndicator[idx].NumberOfSwings == numberOfSwings && cacheAutoRewardIndicator[idx].LookBackBars == lookBackBars && cacheAutoRewardIndicator[idx].TargetRiskRewardRatio == targetRiskRewardRatio && cacheAutoRewardIndicator[idx].PointValue == pointValue && cacheAutoRewardIndicator[idx].StopOrder == stopOrder && cacheAutoRewardIndicator[idx].ShowStopLoss == showStopLoss && cacheAutoRewardIndicator[idx].ShowEntryLevel == showEntryLevel && cacheAutoRewardIndicator[idx].EqualsInput(input))
						return cacheAutoRewardIndicator[idx];
			return CacheIndicator<AutoRewardIndicator>(new AutoRewardIndicator(){ NumberOfSwings = numberOfSwings, LookBackBars = lookBackBars, TargetRiskRewardRatio = targetRiskRewardRatio, PointValue = pointValue, StopOrder = stopOrder, ShowStopLoss = showStopLoss, ShowEntryLevel = showEntryLevel }, input, ref cacheAutoRewardIndicator);
		}
	}
}

namespace NinjaTrader.NinjaScript.MarketAnalyzerColumns
{
	public partial class MarketAnalyzerColumn : MarketAnalyzerColumnBase
	{
		public Indicators.AutoRewardIndicator AutoRewardIndicator(int numberOfSwings, int lookBackBars, double targetRiskRewardRatio, double pointValue, bool stopOrder, bool showStopLoss, bool showEntryLevel)
		{
			return indicator.AutoRewardIndicator(Input, numberOfSwings, lookBackBars, targetRiskRewardRatio, pointValue, stopOrder, showStopLoss, showEntryLevel);
		}

		public Indicators.AutoRewardIndicator AutoRewardIndicator(ISeries<double> input , int numberOfSwings, int lookBackBars, double targetRiskRewardRatio, double pointValue, bool stopOrder, bool showStopLoss, bool showEntryLevel)
		{
			return indicator.AutoRewardIndicator(input, numberOfSwings, lookBackBars, targetRiskRewardRatio, pointValue, stopOrder, showStopLoss, showEntryLevel);
		}
	}
}

namespace NinjaTrader.NinjaScript.Strategies
{
	public partial class Strategy : NinjaTrader.Gui.NinjaScript.StrategyRenderBase
	{
		public Indicators.AutoRewardIndicator AutoRewardIndicator(int numberOfSwings, int lookBackBars, double targetRiskRewardRatio, double pointValue, bool stopOrder, bool showStopLoss, bool showEntryLevel)
		{
			return indicator.AutoRewardIndicator(Input, numberOfSwings, lookBackBars, targetRiskRewardRatio, pointValue, stopOrder, showStopLoss, showEntryLevel);
		}

		public Indicators.AutoRewardIndicator AutoRewardIndicator(ISeries<double> input , int numberOfSwings, int lookBackBars, double targetRiskRewardRatio, double pointValue, bool stopOrder, bool showStopLoss, bool showEntryLevel)
		{
			return indicator.AutoRewardIndicator(input, numberOfSwings, lookBackBars, targetRiskRewardRatio, pointValue, stopOrder, showStopLoss, showEntryLevel);
		}
	}
}

#endregion
