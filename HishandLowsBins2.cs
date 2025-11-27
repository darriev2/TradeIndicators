//
// Copyright (C) 2024, NinjaTrader LLC <www.ninjatrader.com>.
// NinjaTrader reserves the right to modify or overwrite this NinjaScript component with each release.
//
#region Using declarations
using System;
using System.Collections;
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
#endregion

// This namespace holds indicators in this folder and is required. Do not change it.
namespace NinjaTrader.NinjaScript.Indicators
{
	/// <summary>
	/// Plots the open, high, low, mid, average close, and price distribution from the session starting on the current day.
	/// </summary>
	public class highLowBins2 : Indicator
	{
		private DateTime			currentDate			=	Core.Globals.MinDate;
		private double				currentOpen			=	double.MinValue;
		private double				currentHigh			=	double.MinValue;
		private double				currentLow			=	double.MaxValue;
		private double				currentMid			=	double.NaN;
		private double				currentHigh2		=	double.MinValue;
		private double				currentLow2			=	double.MaxValue;
		private double				currentHigh2mid		=	double.MinValue;
		private double				currentLow2mid		=	double.MaxValue;
		private double				sumOfCloses			=	0.0;
		private int					closeCount			=	0;
		private double				averageClose		=	double.NaN;
		private DateTime			lastDate			= 	Core.Globals.MinDate;
		private SessionIterator		sessionIterator;
		// private Hashtable			priceBins			=	new Hashtable();
		private bool				showLow				= true;
		private bool				showHigh			= true;
		private bool				showOpen			= true;
		private bool				showMid				= true;
		private bool				showAverageClose	= true;
		private bool 				show2x				= true;
		private bool 				show2xmid			= true;
		private TimeSpan			tsExitTime			= new TimeSpan(23, 59, 59); // Default to start of day
		private TimeSpan			tsExitTime2			= new TimeSpan(15, 25, 0); // Default to end of day
		private int					textOffset			= 2; // Offset for text labels

		[NinjaScriptProperty]
		[Display(Name="Show Low", Order=1, GroupName="Plot Settings")]
		public bool ShowLow
		{
			get { return showLow; }
			set { showLow = value; }
		}

		[NinjaScriptProperty]
		[Display(Name="Show High", Order=2, GroupName="Plot Settings")]
		public bool ShowHigh
		{
			get { return showHigh; }
			set { showHigh = value; }
		}

		[NinjaScriptProperty]
		[Display(Name="Show Open", Order=3, GroupName="Plot Settings")]
		public bool ShowOpen
		{
			get { return showOpen; }
			set { showOpen = value; }
		}

		[NinjaScriptProperty]
		[Display(Name="Show Mid", Order=4, GroupName="Plot Settings")]
		public bool ShowMid
		{
			get { return showMid; }
			set { showMid = value; }
		}

		[NinjaScriptProperty]
		[Display(Name="Show Average Close", Order=5, GroupName="Plot Settings")]
		public bool ShowAverageClose
		{
			get { return showAverageClose; }
			set { showAverageClose = value; }
		}
		
		[NinjaScriptProperty]
		[Display(Name="Show 2x range", Order=6, GroupName="Plot Settings")]
		public bool Show2x
		{
			get { return show2x; }
			set { show2x = value; }
		}
		
		[NinjaScriptProperty]
		[Display(Name="Show 2x range midline", Order=7, GroupName="Plot Settings")]
		public bool Show2xmid
		{
			get { return show2xmid; }
			set { show2x = value; }
		}

		[NinjaScriptProperty]
		[Display(Name="Trading Session End Time", Order=1, GroupName="Session Filtering")]
		public TimeSpan TSEndTime
		{
			get { return tsExitTime; }
			set { tsExitTime = value; }
		}

		[NinjaScriptProperty]
		[Display(Name="Trading Session Start Time (Optional)", Order=2, GroupName="Session Filtering")]
		public TimeSpan TSEndTime2
		{
			get { return tsExitTime2; }
			set { tsExitTime2 = value; }
		}

		[NinjaScriptProperty]
		[Display(Name="Text Label Offset", Order=1, GroupName="Text Settings")]
		public int TextOffset
		{
			get { return textOffset; }
			set { textOffset = Math.Max(1, value); }
		}

		protected override void OnStateChange()
		{
			if (State == State.SetDefaults)
			{
				Description					= "Plots the open, high, low, mid, average close, and price distribution from the session starting on the current day.";
				Name						= "highLowBins2";
				IsAutoScale					= false;
				DrawOnPricePanel			= true; // Changed to true to draw text on the price panel
				IsOverlay					= true;
				IsSuspendedWhileInactive	= true;
				BarsRequiredToPlot			= 0;
				tsExitTime			= new TimeSpan(23, 59, 59); // Default to start of day
		        tsExitTime2			= new TimeSpan(15, 25, 0);

				AddPlot(new Stroke(Brushes.Red,	DashStyleHelper.Dash, 2), PlotStyle.Square, "Open");
				AddPlot(new Stroke(Brushes.SeaGreen,	DashStyleHelper.Dash, 2), PlotStyle.Square, "High");
				AddPlot(new Stroke(Brushes.SeaGreen,	DashStyleHelper.Dash, 2), PlotStyle.Square, "Low");
				AddPlot(new Stroke(Brushes.Blue,		DashStyleHelper.Dash, 2), PlotStyle.Square, "Mid");
				AddPlot(new Stroke(Brushes.Magenta,		DashStyleHelper.Dash, 2), PlotStyle.Square, "Avg Close");
				AddPlot(new Stroke(Brushes.Black,		DashStyleHelper.Dash, 2), PlotStyle.Square, "2x High");
				AddPlot(new Stroke(Brushes.Black,		DashStyleHelper.Dash, 2), PlotStyle.Square, "2x Low");
				AddPlot(new Stroke(Brushes.Orange,		DashStyleHelper.Dash, 2), PlotStyle.Square, "2x High mid");
				AddPlot(new Stroke(Brushes.Orange,		DashStyleHelper.Dash, 2), PlotStyle.Square, "2x Low mid");
			}
			else if (State == State.Configure)
			{
				currentDate			= Core.Globals.MinDate;
				currentOpen			= double.MinValue;
				currentHigh			= double.MinValue;
				currentLow			= double.MaxValue;
				currentMid			= double.NaN;
				sumOfCloses			= 0.0;
				closeCount			= 0;
				averageClose		= double.NaN;
				lastDate			= Core.Globals.MinDate;
				// priceBins			= new Hashtable();
			}
			else if (State == State.DataLoaded)
			{
				sessionIterator = new SessionIterator(Bars);
			}
			else if (State == State.Historical)
			{
				if (!Bars.BarsType.IsIntraday)
				{
					Draw.TextFixed(this, "NinjaScriptInfo", "This indicator only works on intraday charts.", TextPosition.BottomRight);
					Log("highLowBins: This indicator only works on intraday charts.", LogLevel.Error);
				}
			}
		}

		protected override void OnBarUpdate()
		{
			if (!Bars.BarsType.IsIntraday) return;

			lastDate 		= currentDate;
			currentDate 	= sessionIterator.GetTradingDay(Time[0]);

			if (lastDate != currentDate)
			{
				currentOpen		= Open[0];
				currentHigh		= High[0];
				currentLow		= Low[0];
				sumOfCloses		= Close[0];
				closeCount		= 1;
				// priceBins 		= new Hashtable(); // Clear price bins for the new session
			}
			else
			{
				if ((Time[0].TimeOfDay >= tsExitTime || Time[0].TimeOfDay <= tsExitTime2))
				{
					currentHigh		= Math.Max(currentHigh, High[0]);
					currentLow		= Math.Min(currentLow, Low[0]);
					sumOfCloses		+= Close[0];
					closeCount++;

					// Calculate the rounded price key
				}
			}
			
			double highlowdiff = (currentHigh - currentLow);
			currentHigh2	= currentHigh + highlowdiff;
			currentLow2		= currentLow - highlowdiff;
			currentHigh2mid	= currentHigh + highlowdiff / 2;
			currentLow2mid	= currentLow - highlowdiff / 2;

			currentMid = (currentHigh + currentLow) / 2.0;
			averageClose = closeCount > 0 ? sumOfCloses / closeCount : double.NaN;
			
//			if (closeCount > 2 )
//			{
//				if (High[1] >= High[0] && High[1] >= High[2] )
//				{
//					double priceKeyDouble = Math.Ceiling(High[1] * 0.2) * 5;
//					int priceKey = (int)priceKeyDouble;
//					// Update the count in the hashtable
//					if (priceBins.ContainsKey(priceKey))
//					{
//						priceBins[priceKey] = (int)priceBins[priceKey] + 1;
//					}
//					else
//					{
//						priceBins.Add(priceKey, 1);
//					}
//				}
//				if (Low[1] <= Low[0] && Low[1] <= Low[2] )
//				{
//					double priceKeyDouble = Math.Ceiling(Low[1] * 0.2) * 5;
//					int priceKey = (int)priceKeyDouble;
//					// Update the count in the hashtable
//					if (priceBins.ContainsKey(priceKey))
//					{
//						priceBins[priceKey] = (int)priceBins[priceKey] + 1;
//					}
//					else
//					{
//						priceBins.Add(priceKey, 1);
//					}
//				}
//			}
			
//			double priceKeyDouble = Math.Ceiling(Close[0] * 0.2) * 5;
//			int priceKey = (int)priceKeyDouble;

//			// Update the count in the hashtable
//			if (priceBins.ContainsKey(priceKey))
//			{
//				priceBins[priceKey] = (int)priceBins[priceKey] + 1;
//			}
//			else
//			{
//				priceBins.Add(priceKey, 1);
//			}
			//COUNT BULL AND BEAR BARS OVERALL AND IN LAST X BARS
			// Bars.BarsSinceNewTradingDay
			

			if (ShowOpen)
				Values[0][0] = currentOpen;
			else
				Values[0][0] = double.NaN;

			if (ShowHigh)
				Values[1][0] = currentHigh;
			else
				Values[1][0] = double.NaN;

			if (ShowLow)
				Values[2][0] = currentLow;
			else
				Values[2][0] = double.NaN;

			if (ShowMid)
				Values[3][0] = currentMid;
			else
				Values[3][0] = double.NaN;

			if (ShowAverageClose)
				Values[4][0] = averageClose;
			else
				Values[4][0] = double.NaN;
			
			if (Show2x)
			{	Values[5][0] = currentHigh2;
				Values[6][0] = currentLow2;
			}
			else
			{
				Values[5][0] = double.NaN;
				Values[6][0] = double.NaN;
			}
			
			if (Show2xmid)
			{	Values[7][0] = currentHigh2mid;
				Values[8][0] = currentLow2mid;
			}
			else
			{
				Values[7][0] = double.NaN;
				Values[8][0] = double.NaN;
			}

			// Draw the price distribution text labels
//			DrawPriceDistribution();
		}

//		private void DrawPriceDistribution()
//		{
//			RemoveDrawObject("PriceDistribution"); // Remove previous drawings

//			foreach (DictionaryEntry entry in priceBins)
//			{
//				int priceLevel = (int)entry.Key;
//				int count = (int)entry.Value;
//				string text = string.Format("{0}: {1}", count, priceLevel);

//				Draw.Text(this, "PriceDistribution" + priceLevel, text, 0, priceLevel);
//			}
//		}
	}
}

#region NinjaScript generated code. Neither change nor remove.

namespace NinjaTrader.NinjaScript.Indicators
{
	public partial class Indicator : NinjaTrader.Gui.NinjaScript.IndicatorRenderBase
	{
		private highLowBins2[] cachehighLowBins2;
		public highLowBins2 highLowBins2(bool showLow, bool showHigh, bool showOpen, bool showMid, bool showAverageClose, bool show2x, bool show2xmid, TimeSpan tSEndTime, TimeSpan tSEndTime2, int textOffset)
		{
			return highLowBins2(Input, showLow, showHigh, showOpen, showMid, showAverageClose, show2x, show2xmid, tSEndTime, tSEndTime2, textOffset);
		}

		public highLowBins2 highLowBins2(ISeries<double> input, bool showLow, bool showHigh, bool showOpen, bool showMid, bool showAverageClose, bool show2x, bool show2xmid, TimeSpan tSEndTime, TimeSpan tSEndTime2, int textOffset)
		{
			if (cachehighLowBins2 != null)
				for (int idx = 0; idx < cachehighLowBins2.Length; idx++)
					if (cachehighLowBins2[idx] != null && cachehighLowBins2[idx].ShowLow == showLow && cachehighLowBins2[idx].ShowHigh == showHigh && cachehighLowBins2[idx].ShowOpen == showOpen && cachehighLowBins2[idx].ShowMid == showMid && cachehighLowBins2[idx].ShowAverageClose == showAverageClose && cachehighLowBins2[idx].Show2x == show2x && cachehighLowBins2[idx].Show2xmid == show2xmid && cachehighLowBins2[idx].TSEndTime == tSEndTime && cachehighLowBins2[idx].TSEndTime2 == tSEndTime2 && cachehighLowBins2[idx].TextOffset == textOffset && cachehighLowBins2[idx].EqualsInput(input))
						return cachehighLowBins2[idx];
			return CacheIndicator<highLowBins2>(new highLowBins2(){ ShowLow = showLow, ShowHigh = showHigh, ShowOpen = showOpen, ShowMid = showMid, ShowAverageClose = showAverageClose, Show2x = show2x, Show2xmid = show2xmid, TSEndTime = tSEndTime, TSEndTime2 = tSEndTime2, TextOffset = textOffset }, input, ref cachehighLowBins2);
		}
	}
}

namespace NinjaTrader.NinjaScript.MarketAnalyzerColumns
{
	public partial class MarketAnalyzerColumn : MarketAnalyzerColumnBase
	{
		public Indicators.highLowBins2 highLowBins2(bool showLow, bool showHigh, bool showOpen, bool showMid, bool showAverageClose, bool show2x, bool show2xmid, TimeSpan tSEndTime, TimeSpan tSEndTime2, int textOffset)
		{
			return indicator.highLowBins2(Input, showLow, showHigh, showOpen, showMid, showAverageClose, show2x, show2xmid, tSEndTime, tSEndTime2, textOffset);
		}

		public Indicators.highLowBins2 highLowBins2(ISeries<double> input , bool showLow, bool showHigh, bool showOpen, bool showMid, bool showAverageClose, bool show2x, bool show2xmid, TimeSpan tSEndTime, TimeSpan tSEndTime2, int textOffset)
		{
			return indicator.highLowBins2(input, showLow, showHigh, showOpen, showMid, showAverageClose, show2x, show2xmid, tSEndTime, tSEndTime2, textOffset);
		}
	}
}

namespace NinjaTrader.NinjaScript.Strategies
{
	public partial class Strategy : NinjaTrader.Gui.NinjaScript.StrategyRenderBase
	{
		public Indicators.highLowBins2 highLowBins2(bool showLow, bool showHigh, bool showOpen, bool showMid, bool showAverageClose, bool show2x, bool show2xmid, TimeSpan tSEndTime, TimeSpan tSEndTime2, int textOffset)
		{
			return indicator.highLowBins2(Input, showLow, showHigh, showOpen, showMid, showAverageClose, show2x, show2xmid, tSEndTime, tSEndTime2, textOffset);
		}

		public Indicators.highLowBins2 highLowBins2(ISeries<double> input , bool showLow, bool showHigh, bool showOpen, bool showMid, bool showAverageClose, bool show2x, bool show2xmid, TimeSpan tSEndTime, TimeSpan tSEndTime2, int textOffset)
		{
			return indicator.highLowBins2(input, showLow, showHigh, showOpen, showMid, showAverageClose, show2x, show2xmid, tSEndTime, tSEndTime2, textOffset);
		}
	}
}

#endregion
