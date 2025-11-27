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
using NinjaTrader.Gui.Tools;
using NinjaTrader.Data;
using NinjaTrader.NinjaScript;
using NinjaTrader.Core.FloatingPoint;
using NinjaTrader.NinjaScript.DrawingTools;
#endregion

//This namespace holds Indicators in this folder and is required. Do not change it. 
namespace NinjaTrader.NinjaScript.Indicators
{
	public class ZipZapSR : Indicator
	{
		public class PivotPoint
		{
		    public double Price { get; set; }
		    public int BarIndex { get; set; }
		    public int Type { get; set; }  // 1 for high pivot, -1 for low pivot
		    
		    public PivotPoint(double price, int barIndex, int type)
		    {
		        Price = price;
		        BarIndex = barIndex;
		        Type = type;
		    }
		}
        
        public class PivotZone
		{
		    public double CenterPrice { get; set; }
		    public double TopPrice { get; set; }
		    public double BottomPrice { get; set; }
		    public List<PivotPoint> MajorPivots { get; set; }
		    public List<PivotPoint> MinorPivots { get; set; }
		    
		    public PivotZone()
		    {
		        MajorPivots = new List<PivotPoint>();
		        MinorPivots = new List<PivotPoint>();
		    }
		    
		    public int TotalPivotCount => MajorPivots.Count + MinorPivots.Count;
		}
		
		private List<PivotZone> pivotZones;
		private ZigZag majorZigzag;
		private ZigZag minorZigzag;
		private DateTime lastResetDate;
		private bool runOnceMajor;
		private bool runOnceMinor;
		private bool lowUpdatedMajor;
        private bool highUpdatedMajor;
		private double lowLastMajor;
		private double highLastMajor;
		private bool lowUpdatedMinor;
        private bool highUpdatedMinor;
		private double lowLastMinor;
		private double highLastMinor;
		private List<PivotPoint> majorPivots;
		private List<PivotPoint> minorPivots;
		
		protected override void OnStateChange()
		{
			if (State == State.SetDefaults)
			{
				Description									= @"support and resistance based on multiple zigzags";
				Name										= "ZipZapSR";
				Calculate									= Calculate.OnBarClose;
				IsOverlay									= true;
				DisplayInDataBox							= true;
				DrawOnPricePanel							= true;
				DrawHorizontalGridLines						= true;
				DrawVerticalGridLines						= true;
				PaintPriceMarkers							= true;
				ScaleJustification							= NinjaTrader.Gui.Chart.ScaleJustification.Right;
				//Disable this property if your indicator requires custom values that cumulate with each new market data event. 
				//See Help Guide for additional information.
				IsSuspendedWhileInactive					= true;
				
				// ZigZag parameters
                DeviationTypeMajor = DeviationType.Points;
                DeviationValueMajor = 30;
                UseHighLowMajor = true;
				
				DeviationTypeMinor = DeviationType.Points;
                DeviationValueMinor = 15;
                UseHighLowMinor = true;
                
                // Zone parameters
                ZoneSize = 5;
                MinimumPivotsForZone = 3;
				reduceZoneSize = false;
				minZoneSize = 2.0;
				zoneMargin = 0.5;
                
                // Visual settings
                ZoneOpacity = 30;
                SupportZoneColor = Brushes.Green;
                ResistanceZoneColor = Brushes.Red;
			}
			else if (State == State.Configure)
			{
				majorPivots = new List<PivotPoint>();
                minorPivots = new List<PivotPoint>();
                pivotZones = new List<PivotZone>();
                lastResetDate = DateTime.MinValue;
				runOnceMajor = true;
		        runOnceMinor = true;
		        lowUpdatedMajor = false;
		        highUpdatedMajor = false;
		        lowUpdatedMinor = false;
		        highUpdatedMinor = false;
				lowLastMajor = 0;
		        highLastMajor = 0;
		        lowLastMinor = 0;
		        highLastMinor = 0;
			}
			else if (State == State.DataLoaded)
            {
                // Add the built-in ZigZag indicator
                majorZigzag = ZigZag(DeviationTypeMajor, DeviationValueMajor, UseHighLowMajor);
				minorZigzag = ZigZag(DeviationTypeMinor, DeviationValueMinor, UseHighLowMinor);
            }
		}

		protected override void OnBarUpdate()
		{
		    if (CurrentBar < 2 || majorZigzag == null || minorZigzag == null)
		        return;
		    
		    // Reset data at start of new trading day
		    if (Time[0].Date != lastResetDate)
		    {
		        if (lastResetDate != DateTime.MinValue)
		        {
		            Print("=== NEW DAY: " + Time[0].Date.ToShortDateString() + " ===");
		            RemoveDrawObjects();
		            majorPivots.Clear();
		            minorPivots.Clear();
					pivotZones.Clear();
		            
		            // Reset all state variables in one place
		            runOnceMajor = true;
		            runOnceMinor = true;
		            lowUpdatedMajor = false;
		            highUpdatedMajor = false;
		            lowUpdatedMinor = false;
		            highUpdatedMinor = false;
		        }
		        lastResetDate = Time[0].Date;
		        
		        // Cache initial values after reset
		        lowLastMajor = majorZigzag.ZigZagLow[0];
		        highLastMajor = majorZigzag.ZigZagHigh[0];
		        lowLastMinor = minorZigzag.ZigZagLow[0];
		        highLastMinor = minorZigzag.ZigZagHigh[0];
		        return; // Exit early on reset day
		    }
		    
		    // Cache zigzag values to avoid repeated property access
		    double currentMajorHigh = majorZigzag.ZigZagHigh[0];
		    double currentMajorLow = majorZigzag.ZigZagLow[0];
		    double currentMinorHigh = minorZigzag.ZigZagHigh[0];
		    double currentMinorLow = minorZigzag.ZigZagLow[0];
		    
		    // Handle initial detection for major zigzag
		    if (runOnceMajor)
		    {
		        if (currentMajorHigh != highLastMajor)
		        {
		            highUpdatedMajor = true;
		            runOnceMajor = false;
		        }
		        else if (currentMajorLow != lowLastMajor)
		        {
		            lowUpdatedMajor = true;
		            runOnceMajor = false;
		        }
		    }
		    
		    // Handle initial detection for minor zigzag
		    if (runOnceMinor)
		    {
		        if (currentMinorHigh != highLastMinor)
		        {
		            highUpdatedMinor = true;
		            runOnceMinor = false;
		        }
		        else if (currentMinorLow != lowLastMinor)
		        {
		            lowUpdatedMinor = true;
		            runOnceMinor = false;
		        }
		    }
		    
		    // Process major zigzag pivot updates
		    if (highUpdatedMajor && currentMajorLow != lowLastMajor)
		    {
		        majorPivots.Add(new PivotPoint(
		            currentMajorHigh, 
		            CurrentBar - majorZigzag.HighBar(0, 1, 100), 
		            1
		        ));
		        highLastMajor = currentMajorHigh;
		        highUpdatedMajor = false;
		        lowUpdatedMajor = true;
				pivotZones = CreateOptimizedZones(majorPivots, minorPivots, ZoneSize, reduceZoneSize, minZoneSize, zoneMargin);
		    }
		    else if (lowUpdatedMajor && currentMajorHigh != highLastMajor)
		    {
		        majorPivots.Add(new PivotPoint(
		            currentMajorLow, 
		            CurrentBar - majorZigzag.LowBar(0, 1, 100), 
		            -1
		        ));
		        lowLastMajor = currentMajorLow;
		        lowUpdatedMajor = false;
		        highUpdatedMajor = true;
				pivotZones = CreateOptimizedZones(majorPivots, minorPivots, ZoneSize, reduceZoneSize, minZoneSize, zoneMargin);
		    }
			
			if (highUpdatedMinor && currentMinorLow != lowLastMinor)
		    {
		        minorPivots.Add(new PivotPoint(
		            currentMinorHigh, 
		            CurrentBar - minorZigzag.HighBar(0, 1, 100), 
		            1
		        ));
		        highLastMinor = currentMinorHigh;
		        highUpdatedMinor = false;
		        lowUpdatedMinor = true;
				pivotZones = CreateOptimizedZones(majorPivots, minorPivots, ZoneSize, reduceZoneSize, minZoneSize, zoneMargin);
		    }
		    else if (lowUpdatedMinor && currentMinorHigh != highLastMinor)
		    {
		        minorPivots.Add(new PivotPoint(
		            currentMinorLow, 
		            CurrentBar - minorZigzag.LowBar(0, 1, 100), 
		            -1
		        ));
		        lowLastMinor = currentMinorLow;
		        lowUpdatedMinor = false;
		        highUpdatedMinor = true;
				pivotZones = CreateOptimizedZones(majorPivots, minorPivots, ZoneSize, reduceZoneSize, minZoneSize, zoneMargin);
		    }
			
			RemoveDrawObjects();
			for (int i = 0; i < pivotZones.Count; i++)
		    {
		        PivotZone zone = pivotZones[i];
				double actualZoneSize = zone.TopPrice - zone.BottomPrice;
		        Print(string.Format("Zone {0}: Center={1:F2}, Size={2:F2}, Major={3}, Minor={4}, Total={5}, Bottom={6}, Top={7}", 
		            i + 1, 
		            zone.CenterPrice,
		            actualZoneSize,
		            zone.MajorPivots.Count, 
		            zone.MinorPivots.Count,
		            zone.TotalPivotCount,
					zone.BottomPrice,
					zone.TopPrice));
				
				Print("Major Pivots: " + string.Join("; ", zone.MajorPivots.Select(p => p.Price)));
				Print("Major Pivots BArindex: " + string.Join("; ", zone.MajorPivots.Select(p => p.BarIndex)));
				Print("Minor Pivots: " + string.Join("; ", zone.MinorPivots.Select(p => p.Price)));
				Print("Minor Pivots Barindex: " + string.Join("; ", zone.MinorPivots.Select(p => p.BarIndex)));
				if (zone.TotalPivotCount >= MinimumPivotsForZone )
				{
					
					PivotPoint lastMajor = zone.MajorPivots.OrderByDescending(p => p.BarIndex).First();
					PivotPoint lastMinor = zone.MinorPivots.OrderByDescending(p => p.BarIndex).First();
					
					PivotPoint mostRecent = (lastMajor.BarIndex > lastMinor.BarIndex) ? lastMajor : lastMinor;
					
					bool isSupport = mostRecent.Type == -1;  // High pivot = resistance
					Brush zoneBrush = isSupport ? SupportZoneColor : ResistanceZoneColor;
		            
		            // Create semi-transparent brush
		            SolidColorBrush drawBrush = (SolidColorBrush)zoneBrush.Clone();
		            drawBrush.Opacity = ZoneOpacity / 100.0;
		            drawBrush.Freeze();
		            
		            string tag = "Zone_" + zone.CenterPrice;
		            
		            Draw.Rectangle(this, tag, false, 
		                0, zone.BottomPrice, 
		                CurrentBar, zone.TopPrice, 
		                Brushes.Transparent, drawBrush, (int)(ZoneOpacity));
				}
		    }
		}
		
		private List<PivotZone> CreateOptimizedZones(List<PivotPoint> majorPivots, List<PivotPoint> minorPivots, double zoneSize, bool reduceZoneSize = false, double minZoneSize = 0.0, double margin = 0.0)
		{
		    List<PivotZone> zones = new List<PivotZone>();
		    
		    if (majorPivots.Count == 0)
		        return zones;
		    
		    // Step 1: Sort major pivots by price
		    List<PivotPoint> sortedMajor = new List<PivotPoint>(majorPivots);
		    sortedMajor.Sort((a, b) => a.Price.CompareTo(b.Price));
		    
		    // Step 2: Group major pivots into initial zones using greedy clustering
		    List<bool> used = new List<bool>(new bool[sortedMajor.Count]);
		    
		    for (int i = 0; i < sortedMajor.Count; i++)
		    {
		        if (used[i]) continue;
		        
		        // Find all major pivots within zoneSize of current pivot
		        List<PivotPoint> candidatePivots = new List<PivotPoint> { sortedMajor[i] };
		        used[i] = true;
		        
		        for (int j = i + 1; j < sortedMajor.Count; j++)
		        {
		            if (used[j]) continue;
		            
		            // Check if pivot j can fit in a zone with all current candidates
		            double lowestPrice = candidatePivots[0].Price;
		            double highestPrice = Math.Max(candidatePivots[candidatePivots.Count - 1].Price, sortedMajor[j].Price);
		            
		            if (highestPrice - lowestPrice <= zoneSize)
		            {
		                candidatePivots.Add(sortedMajor[j]);
		                used[j] = true;
		            }
		        }
		        
		        // Step 3: Optimize zone center for these major pivots
		        PivotZone zone = OptimizeZoneForMajorPivots(candidatePivots, zoneSize);
		        zones.Add(zone);
		    }
		    
		    // Step 4: Add minor pivots to zones and optimize (but don't finalize minor pivot assignments yet)
		    foreach (PivotZone zone in zones)
		    {
		        OptimizeZoneWithMinorPivots(zone, minorPivots, zoneSize, reduceZoneSize, minZoneSize, margin);
		    }
		    
		    // Step 5: Resolve conflicts - assign each minor pivot to only one zone (the largest)
		    ResolveMinorPivotConflicts(zones);
		    
		    return zones;
		}
		
		private PivotZone OptimizeZoneForMajorPivots(List<PivotPoint> majorPivots, double zoneSize)
		{
		    PivotZone zone = new PivotZone();
		    zone.MajorPivots.AddRange(majorPivots);
		    
		    // Center the zone on the average of major pivots
		    double minPrice = majorPivots[0].Price;
		    double maxPrice = majorPivots[majorPivots.Count - 1].Price;
		    
		    zone.CenterPrice = (minPrice + maxPrice) / 2.0;
		    zone.BottomPrice = zone.CenterPrice - zoneSize / 2.0;
		    zone.TopPrice = zone.CenterPrice + zoneSize / 2.0;
		    
		    return zone;
		}
		
		private void OptimizeZoneWithMinorPivots(PivotZone zone, List<PivotPoint> allMinorPivots, double zoneSize, bool reduceZoneSize, double minZoneSize, double margin)
		{
		    // Get current zone bounds based on major pivots
		    double majorMin = zone.MajorPivots.Min(p => p.Price);
		    double majorMax = zone.MajorPivots.Max(p => p.Price);
		    
		    // Create a HashSet of major pivot BarIndex values for fast lookup
		    HashSet<int> majorBarIndices = new HashSet<int>();
		    foreach (PivotPoint major in zone.MajorPivots)
		    {
		        majorBarIndices.Add(major.BarIndex);
		    }
		    
		    // Find all minor pivots that could potentially fit in a zone of this size
		    // centered anywhere that still includes all major pivots
		    double searchRangeBottom = majorMax - zoneSize; // majorMin - zoneSize + majorMax  majorMin))
		    double searchRangeTop = majorMin + zoneSize;
		    
		    List<PivotPoint> candidateMinors = new List<PivotPoint>();
		    foreach (PivotPoint minor in allMinorPivots)
		    {
		        // Skip if this minor pivot is actually a major pivot (same BarIndex)
		        if (majorBarIndices.Contains(minor.BarIndex))
		            continue;
		            
		        if (minor.Price >= searchRangeBottom && minor.Price <= searchRangeTop)
		        {
		            candidateMinors.Add(minor);
		        }
		    }
		    
		    if (candidateMinors.Count == 0)
		    {
		        // No minor pivots to optimize for
		        if (reduceZoneSize)
		        {
		            // Reduce zone to exactly fit major pivots + margin, but respect minimum
		            double naturalSize = majorMax - majorMin;
		            double sizeWithMargin = naturalSize + (2 * margin);
		            double effectiveSize = Math.Max(Math.Min(sizeWithMargin, zoneSize), minZoneSize);
		            
		            zone.CenterPrice = (majorMin + majorMax) / 2.0;
		            zone.BottomPrice = zone.CenterPrice - effectiveSize / 2.0;
		            zone.TopPrice = zone.CenterPrice + effectiveSize / 2.0;
		        }
		        return;
		    }
		    
		    // Find the most recent pivot (highest BarIndex) among all pivots in zone
		    int mostRecentBarIndex = int.MinValue;
		    int mostRecentPivotType = 0;
		    
		    // Check major pivots
		    foreach (PivotPoint major in zone.MajorPivots)
		    {
		        if (major.BarIndex > mostRecentBarIndex)
		        {
		            mostRecentBarIndex = major.BarIndex;
		            mostRecentPivotType = major.Type;
		        }
		    }
		    
		    // Calculate all pivots that will be in the zone (major + candidate minors)
		    List<PivotPoint> allZonePivots = new List<PivotPoint>(zone.MajorPivots);
		    
		    // First pass: find which minors will fit and update most recent pivot
		    foreach (PivotPoint minor in candidateMinors)
		    {
		        if (minor.Price >= searchRangeBottom && minor.Price <= searchRangeTop)
		        {
		            allZonePivots.Add(minor);
		            if (minor.BarIndex > mostRecentBarIndex)
		            {
		                mostRecentBarIndex = minor.BarIndex;
		                mostRecentPivotType = minor.Type;
		            }
		        }
		    }
		    
		    // Find the price range of all pivots that will be in this zone
		    double allPivotsMin = allZonePivots.Min(p => p.Price);
		    double allPivotsMax = allZonePivots.Max(p => p.Price);
		    
		    // Calculate optimal center based on most recent pivot type
		    double optimalCenter;
		    
		    if (reduceZoneSize)
		    {
		        // When reducing zone size, we'll handle positioning after adding margin
		        // For now, just center on pivots
		        optimalCenter = (allPivotsMin + allPivotsMax) / 2.0;
		    }
		    else
		    {
		        // When NOT reducing zone size, apply small 0.5pt margin to positioning
		        double fixedMargin = 0.5;
		        
		        if (mostRecentPivotType == 1) // Pivot High - move zone high but leave margin
		        {
		            // Position zone so its bottom is slightly below the lowest pivot
		            optimalCenter = (allPivotsMin - fixedMargin) + zoneSize / 2.0;
		        }
		        else if (mostRecentPivotType == -1) // Pivot Low - move zone low but leave margin
		        {
		            // Position zone so its top is slightly above the highest pivot
		            optimalCenter = (allPivotsMax + fixedMargin) - zoneSize / 2.0;
		        }
		        else // Fallback
		        {
		            optimalCenter = (allPivotsMin + allPivotsMax) / 2.0;
		        }
		    }
		    
		    // Verify all pivots still fit (they should by design, but safety check)
		    double optimalBottom = optimalCenter - zoneSize / 2.0;
		    double optimalTop = optimalCenter + zoneSize / 2.0;
		    
		    if (allPivotsMin < optimalBottom || allPivotsMax > optimalTop)
		    {
		        // Fallback: center on all pivots if positioning failed
		        optimalCenter = (allPivotsMin + allPivotsMax) / 2.0;
		        optimalBottom = optimalCenter - zoneSize / 2.0;
		        optimalTop = optimalCenter + zoneSize / 2.0;
		    }
		    
		    // Update zone with optimized position
		    zone.CenterPrice = optimalCenter;
		    zone.BottomPrice = optimalBottom;
		    zone.TopPrice = optimalTop;
		    
		    // Step 5: If reduceZoneSize is enabled, shrink zone to fit pivots + margin
		    if (reduceZoneSize)
		    {
		        // First, determine which pivots will be in the zone by checking against current bounds
		        List<PivotPoint> includedMinors = new List<PivotPoint>();
		        foreach (PivotPoint minor in candidateMinors)
		        {
		            if (minor.Price >= zone.BottomPrice && minor.Price <= zone.TopPrice)
		            {
		                includedMinors.Add(minor);
		            }
		        }
		        
		        // Recalculate min/max including all pivots that fit in current zone
		        double finalMin = zone.MajorPivots.Min(p => p.Price);
		        double finalMax = zone.MajorPivots.Max(p => p.Price);
		        
		        if (includedMinors.Count > 0)
		        {
		            finalMin = Math.Min(finalMin, includedMinors.Min(p => p.Price));
		            finalMax = Math.Max(finalMax, includedMinors.Max(p => p.Price));
		        }
		        
		        // Calculate natural zone size based on pivot spread
		        double naturalZoneSize = finalMax - finalMin;
		        
		        // Add margin above and below
		        double sizeWithMargin = naturalZoneSize + (2 * margin);
		        
		        // Enforce minimum zone size and maximum (original zoneSize)
		        double effectiveZoneSize = Math.Max(Math.Min(sizeWithMargin, zoneSize), minZoneSize);
		        
		        // Adjust zone based on most recent pivot type
		        if (mostRecentPivotType == 1) // Pivot High - keep zone high (bottom anchored)
		        {
		            // Anchor at bottom with margin below lowest pivot
		            zone.BottomPrice = finalMin - margin;
		            zone.TopPrice = zone.BottomPrice + effectiveZoneSize;
		            
		            // Verify all pivots still fit - if not, shift zone up
		            if (zone.TopPrice < finalMax + margin)
		            {
		                // Not enough room, need to shift to fit the highest pivot
		                zone.TopPrice = finalMax + margin;
		                zone.BottomPrice = zone.TopPrice - effectiveZoneSize;
		                
		                // Final check: ensure lowest pivot still fits
		                if (zone.BottomPrice > finalMin)
		                {
		                    // Can't fit with both margins - prioritize fitting all pivots
		                    zone.BottomPrice = finalMin;
		                    zone.TopPrice = finalMax;
		                    if (zone.TopPrice - zone.BottomPrice < minZoneSize)
		                    {
		                        // Expand to minimum, centered
		                        zone.CenterPrice = (finalMin + finalMax) / 2.0;
		                        zone.BottomPrice = zone.CenterPrice - minZoneSize / 2.0;
		                        zone.TopPrice = zone.CenterPrice + minZoneSize / 2.0;
		                    }
		                }
		            }
		            
		            zone.CenterPrice = (zone.BottomPrice + zone.TopPrice) / 2.0;
		        }
		        else if (mostRecentPivotType == -1) // Pivot Low - keep zone low (top anchored)
		        {
		            // Anchor at top with margin above highest pivot
		            zone.TopPrice = finalMax + margin;
		            zone.BottomPrice = zone.TopPrice - effectiveZoneSize;
		            
		            // Verify all pivots still fit - if not, shift zone down
		            if (zone.BottomPrice > finalMin - margin)
		            {
		                // Not enough room, need to shift to fit the lowest pivot
		                zone.BottomPrice = finalMin - margin;
		                zone.TopPrice = zone.BottomPrice + effectiveZoneSize;
		                
		                // Final check: ensure highest pivot still fits
		                if (zone.TopPrice < finalMax)
		                {
		                    // Can't fit with both margins - prioritize fitting all pivots
		                    zone.TopPrice = finalMax;
		                    zone.BottomPrice = finalMin;
		                    if (zone.TopPrice - zone.BottomPrice < minZoneSize)
		                    {
		                        // Expand to minimum, centered
		                        zone.CenterPrice = (finalMin + finalMax) / 2.0;
		                        zone.BottomPrice = zone.CenterPrice - minZoneSize / 2.0;
		                        zone.TopPrice = zone.CenterPrice + minZoneSize / 2.0;
		                    }
		                }
		            }
		            
		            zone.CenterPrice = (zone.BottomPrice + zone.TopPrice) / 2.0;
		        }
		        else // Center on actual pivot range with margin
		        {
		            zone.BottomPrice = finalMin - margin;
		            zone.TopPrice = finalMax + margin;
		            
		            double currentSize = zone.TopPrice - zone.BottomPrice;
		            
		            // Adjust if doesn't match effective size
		            if (currentSize < effectiveZoneSize)
		            {
		                double deficit = effectiveZoneSize - currentSize;
		                zone.BottomPrice -= deficit / 2.0;
		                zone.TopPrice += deficit / 2.0;
		            }
		            else if (currentSize > effectiveZoneSize)
		            {
		                // This shouldn't happen since effectiveZoneSize is capped at zoneSize
		                // But if it does, reduce margins proportionally
		                double excess = currentSize - effectiveZoneSize;
		                zone.BottomPrice += excess / 2.0;
		                zone.TopPrice -= excess / 2.0;
		            }
		            
		            zone.CenterPrice = (zone.BottomPrice + zone.TopPrice) / 2.0;
		        }
		    }
		    
		    // FINAL STEP: Add minor pivots based on FINAL zone bounds
		    // Clear any previously added minors and re-add based on final bounds
		    zone.MinorPivots.Clear();
		    foreach (PivotPoint minor in candidateMinors)
		    {
		        if (minor.Price >= zone.BottomPrice && minor.Price <= zone.TopPrice)
		        {
		            zone.MinorPivots.Add(minor);
		        }
		    }
		}
		
		private void ResolveMinorPivotConflicts(List<PivotZone> zones)
		{
		    // Build a dictionary of which zones each minor pivot belongs to
		    Dictionary<int, List<int>> minorPivotToZones = new Dictionary<int, List<int>>();
		    
		    for (int zoneIdx = 0; zoneIdx < zones.Count; zoneIdx++)
		    {
		        foreach (PivotPoint minor in zones[zoneIdx].MinorPivots)
		        {
		            if (!minorPivotToZones.ContainsKey(minor.BarIndex))
		            {
		                minorPivotToZones[minor.BarIndex] = new List<int>();
		            }
		            minorPivotToZones[minor.BarIndex].Add(zoneIdx);
		        }
		    }
		    
		    // Find conflicts (minor pivots in multiple zones)
		    foreach (var kvp in minorPivotToZones)
		    {
		        int minorBarIndex = kvp.Key;
		        List<int> zoneIndices = kvp.Value;
		        
		        // If this minor pivot is in more than one zone, we have a conflict
		        if (zoneIndices.Count > 1)
		        {
		            // Find the zone with the most total pivots (excluding this minor pivot)
		            int bestZoneIdx = -1;
		            int maxPivotCount = -1;
		            
		            foreach (int zoneIdx in zoneIndices)
		            {
		                // Count pivots excluding the conflicted one
		                int totalCount = zones[zoneIdx].MajorPivots.Count + zones[zoneIdx].MinorPivots.Count - 1;
		                
		                if (totalCount > maxPivotCount)
		                {
		                    maxPivotCount = totalCount;
		                    bestZoneIdx = zoneIdx;
		                }
		            }
		            
		            // Remove this minor pivot from all zones except the best one
		            foreach (int zoneIdx in zoneIndices)
		            {
		                if (zoneIdx != bestZoneIdx)
		                {
		                    zones[zoneIdx].MinorPivots.RemoveAll(p => p.BarIndex == minorBarIndex);
		                }
		            }
		        }
		    }
		}
		
       
		#region Properties
        
        [NinjaScriptProperty]
        [Display(Name = "Deviation Type Major", Order = 1, GroupName = "ZigZag Parameters")]
        public DeviationType DeviationTypeMajor { get; set; }
        
        [NinjaScriptProperty]
        [Range(0.1, double.MaxValue)]
        [Display(Name = "Deviation Value Major", Order = 2, GroupName = "ZigZag Parameters")]
        public double DeviationValueMajor { get; set; }
        
        [NinjaScriptProperty]
        [Display(Name = "Use High/Low Major", Order = 3, GroupName = "ZigZag Parameters")]
        public bool UseHighLowMajor { get; set; }
		
		[NinjaScriptProperty]
        [Display(Name = "Deviation Type Minor", Order = 4, GroupName = "ZigZag Parameters")]
        public DeviationType DeviationTypeMinor { get; set; }
        
        [NinjaScriptProperty]
        [Range(0.1, double.MaxValue)]
        [Display(Name = "Deviation Value Minor", Order = 5, GroupName = "ZigZag Parameters")]
        public double DeviationValueMinor { get; set; }
        
        [NinjaScriptProperty]
        [Display(Name = "Use High/Low Minor", Order = 6, GroupName = "ZigZag Parameters")]
        public bool UseHighLowMinor { get; set; }
        
        [NinjaScriptProperty]
        [Range(1, double.MaxValue)]
        [Display(Name = "Zone Size (Points)", Order = 1, GroupName = "Zone Parameters")]
        public double ZoneSize { get; set; }
        
        [NinjaScriptProperty]
        [Range(2, int.MaxValue)]
        [Display(Name = "Minimum Pivots for Zone", Order = 2, GroupName = "Zone Parameters")]
        public int MinimumPivotsForZone { get; set; }
		
		[NinjaScriptProperty]
        [Display(Name = "Reduce Zone Size", Order = 3, GroupName = "Zone Parameters")]
        public bool reduceZoneSize { get; set; }
		
		[NinjaScriptProperty]
		[Range(0.1, double.MaxValue)]
        [Display(Name = "Minimum Zone Size", Order = 4, GroupName = "Zone Parameters")]
        public double minZoneSize { get; set; }
		
		[NinjaScriptProperty]
		[Range(0.0, double.MaxValue)]
        [Display(Name = "Zone Margin", Order = 5, GroupName = "Zone Parameters")]
        public double zoneMargin { get; set; }
        
        [NinjaScriptProperty]
        [Range(0, 100)]
        [Display(Name = "Zone Opacity (%)", Order = 1, GroupName = "Visual Settings")]
        public int ZoneOpacity { get; set; }
        
        [NinjaScriptProperty]
        [XmlIgnore]
        [Display(Name = "Support Zone Color", Order = 2, GroupName = "Visual Settings")]
        public Brush SupportZoneColor { get; set; }
        
        [Browsable(false)]
        public string SupportZoneColorSerializable
        {
            get { return Serialize.BrushToString(SupportZoneColor); }
            set { SupportZoneColor = Serialize.StringToBrush(value); }
        }
        
        [NinjaScriptProperty]
        [XmlIgnore]
        [Display(Name = "Resistance Zone Color", Order = 3, GroupName = "Visual Settings")]
        public Brush ResistanceZoneColor { get; set; }
        
        [Browsable(false)]
        public string ResistanceZoneColorSerializable
        {
            get { return Serialize.BrushToString(ResistanceZoneColor); }
            set { ResistanceZoneColor = Serialize.StringToBrush(value); }
        }
        
        #endregion
	}
}

#region NinjaScript generated code. Neither change nor remove.

namespace NinjaTrader.NinjaScript.Indicators
{
	public partial class Indicator : NinjaTrader.Gui.NinjaScript.IndicatorRenderBase
	{
		private ZipZapSR[] cacheZipZapSR;
		public ZipZapSR ZipZapSR(DeviationType deviationTypeMajor, double deviationValueMajor, bool useHighLowMajor, DeviationType deviationTypeMinor, double deviationValueMinor, bool useHighLowMinor, double zoneSize, int minimumPivotsForZone, bool reduceZoneSize, double minZoneSize, double zoneMargin, int zoneOpacity, Brush supportZoneColor, Brush resistanceZoneColor)
		{
			return ZipZapSR(Input, deviationTypeMajor, deviationValueMajor, useHighLowMajor, deviationTypeMinor, deviationValueMinor, useHighLowMinor, zoneSize, minimumPivotsForZone, reduceZoneSize, minZoneSize, zoneMargin, zoneOpacity, supportZoneColor, resistanceZoneColor);
		}

		public ZipZapSR ZipZapSR(ISeries<double> input, DeviationType deviationTypeMajor, double deviationValueMajor, bool useHighLowMajor, DeviationType deviationTypeMinor, double deviationValueMinor, bool useHighLowMinor, double zoneSize, int minimumPivotsForZone, bool reduceZoneSize, double minZoneSize, double zoneMargin, int zoneOpacity, Brush supportZoneColor, Brush resistanceZoneColor)
		{
			if (cacheZipZapSR != null)
				for (int idx = 0; idx < cacheZipZapSR.Length; idx++)
					if (cacheZipZapSR[idx] != null && cacheZipZapSR[idx].DeviationTypeMajor == deviationTypeMajor && cacheZipZapSR[idx].DeviationValueMajor == deviationValueMajor && cacheZipZapSR[idx].UseHighLowMajor == useHighLowMajor && cacheZipZapSR[idx].DeviationTypeMinor == deviationTypeMinor && cacheZipZapSR[idx].DeviationValueMinor == deviationValueMinor && cacheZipZapSR[idx].UseHighLowMinor == useHighLowMinor && cacheZipZapSR[idx].ZoneSize == zoneSize && cacheZipZapSR[idx].MinimumPivotsForZone == minimumPivotsForZone && cacheZipZapSR[idx].reduceZoneSize == reduceZoneSize && cacheZipZapSR[idx].minZoneSize == minZoneSize && cacheZipZapSR[idx].zoneMargin == zoneMargin && cacheZipZapSR[idx].ZoneOpacity == zoneOpacity && cacheZipZapSR[idx].SupportZoneColor == supportZoneColor && cacheZipZapSR[idx].ResistanceZoneColor == resistanceZoneColor && cacheZipZapSR[idx].EqualsInput(input))
						return cacheZipZapSR[idx];
			return CacheIndicator<ZipZapSR>(new ZipZapSR(){ DeviationTypeMajor = deviationTypeMajor, DeviationValueMajor = deviationValueMajor, UseHighLowMajor = useHighLowMajor, DeviationTypeMinor = deviationTypeMinor, DeviationValueMinor = deviationValueMinor, UseHighLowMinor = useHighLowMinor, ZoneSize = zoneSize, MinimumPivotsForZone = minimumPivotsForZone, reduceZoneSize = reduceZoneSize, minZoneSize = minZoneSize, zoneMargin = zoneMargin, ZoneOpacity = zoneOpacity, SupportZoneColor = supportZoneColor, ResistanceZoneColor = resistanceZoneColor }, input, ref cacheZipZapSR);
		}
	}
}

namespace NinjaTrader.NinjaScript.MarketAnalyzerColumns
{
	public partial class MarketAnalyzerColumn : MarketAnalyzerColumnBase
	{
		public Indicators.ZipZapSR ZipZapSR(DeviationType deviationTypeMajor, double deviationValueMajor, bool useHighLowMajor, DeviationType deviationTypeMinor, double deviationValueMinor, bool useHighLowMinor, double zoneSize, int minimumPivotsForZone, bool reduceZoneSize, double minZoneSize, double zoneMargin, int zoneOpacity, Brush supportZoneColor, Brush resistanceZoneColor)
		{
			return indicator.ZipZapSR(Input, deviationTypeMajor, deviationValueMajor, useHighLowMajor, deviationTypeMinor, deviationValueMinor, useHighLowMinor, zoneSize, minimumPivotsForZone, reduceZoneSize, minZoneSize, zoneMargin, zoneOpacity, supportZoneColor, resistanceZoneColor);
		}

		public Indicators.ZipZapSR ZipZapSR(ISeries<double> input , DeviationType deviationTypeMajor, double deviationValueMajor, bool useHighLowMajor, DeviationType deviationTypeMinor, double deviationValueMinor, bool useHighLowMinor, double zoneSize, int minimumPivotsForZone, bool reduceZoneSize, double minZoneSize, double zoneMargin, int zoneOpacity, Brush supportZoneColor, Brush resistanceZoneColor)
		{
			return indicator.ZipZapSR(input, deviationTypeMajor, deviationValueMajor, useHighLowMajor, deviationTypeMinor, deviationValueMinor, useHighLowMinor, zoneSize, minimumPivotsForZone, reduceZoneSize, minZoneSize, zoneMargin, zoneOpacity, supportZoneColor, resistanceZoneColor);
		}
	}
}

namespace NinjaTrader.NinjaScript.Strategies
{
	public partial class Strategy : NinjaTrader.Gui.NinjaScript.StrategyRenderBase
	{
		public Indicators.ZipZapSR ZipZapSR(DeviationType deviationTypeMajor, double deviationValueMajor, bool useHighLowMajor, DeviationType deviationTypeMinor, double deviationValueMinor, bool useHighLowMinor, double zoneSize, int minimumPivotsForZone, bool reduceZoneSize, double minZoneSize, double zoneMargin, int zoneOpacity, Brush supportZoneColor, Brush resistanceZoneColor)
		{
			return indicator.ZipZapSR(Input, deviationTypeMajor, deviationValueMajor, useHighLowMajor, deviationTypeMinor, deviationValueMinor, useHighLowMinor, zoneSize, minimumPivotsForZone, reduceZoneSize, minZoneSize, zoneMargin, zoneOpacity, supportZoneColor, resistanceZoneColor);
		}

		public Indicators.ZipZapSR ZipZapSR(ISeries<double> input , DeviationType deviationTypeMajor, double deviationValueMajor, bool useHighLowMajor, DeviationType deviationTypeMinor, double deviationValueMinor, bool useHighLowMinor, double zoneSize, int minimumPivotsForZone, bool reduceZoneSize, double minZoneSize, double zoneMargin, int zoneOpacity, Brush supportZoneColor, Brush resistanceZoneColor)
		{
			return indicator.ZipZapSR(input, deviationTypeMajor, deviationValueMajor, useHighLowMajor, deviationTypeMinor, deviationValueMinor, useHighLowMinor, zoneSize, minimumPivotsForZone, reduceZoneSize, minZoneSize, zoneMargin, zoneOpacity, supportZoneColor, resistanceZoneColor);
		}
	}
}

#endregion
