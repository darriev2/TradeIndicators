const meta = require("./tools/meta");
const predef = require("./tools/predef");
const {px, du, op} = require('./tools/graphics')

class automaticRewardCalc {
    map(d, i, history) {
        if (history.back(100) === undefined) {
            return;
        }
        // const termLength = this.props.longTerm;
        const tickSize = this.contractInfo.tickSize;
        const bullish = history.back(1).value() > (history.back(1).high() + history.back(1).low()) / 2;
        const stopOrder = this.props.stopOrder ? tickSize : 0;
        const lookBackBars = this.props.lookBackBars;
        const targetRR = this.props.targetRiskRewardRatio;

        const findLongs = () => {
            let lowsIndex = [];
            let results = [];
            const currentHigh = history.back(1).high();

            for (let i = 1; i < lookBackBars + 10; i++) {
                if (i === 1 || history.back(i).low() !== history.back(i-1).low()) {
                    lowsIndex.push({value: history.back(i).low(), index: i})
                }
            }

            for (let j = 0; j < lowsIndex.length - 1; j++) {
                const isValidLow = j === 0 
                    ? lowsIndex[j].value < lowsIndex[j+1].value
                    : lowsIndex[j].value < lowsIndex[j+1].value && lowsIndex[j].value < lowsIndex[j-1].value;

                if (isValidLow) {
                    const risk = (currentHigh - lowsIndex[j].value + tickSize + stopOrder) * targetRR;
                    const newResult = {
                        value: currentHigh + risk,
                        valueSL: lowsIndex[j].value - tickSize,
                        risk,
                        index: lowsIndex[j].index
                    };

                     // Check if we should replace the last result
                    if (results.length === 0 || newResult.risk > results[results.length - 1].risk ) {
                        results.push(newResult);
                    }

                    // Break if we have enough results
                    if (results.length === this.props.numberOfSwings) {
                        break;
                    }
                }
            }
            return results
        }

        const findShorts = () => {
            const currentLow = history.back(1).low();
            const highsIndex = [];
            const results = [];

            // Collect unique highs
            for (let i = 1; i < lookBackBars + 10; i++) {
                const currentHigh = history.back(i).high();
                if (i === 1 || currentHigh !== history.back(i-1).high()) {
                    highsIndex.push({ value: currentHigh, index: i });
                }
            }

            // Process highs
            for (let j = 0; j < highsIndex.length - 1; j++) {
                const isValidHigh = j === 0 
                    ? highsIndex[j].value > highsIndex[j+1].value
                    : highsIndex[j].value > highsIndex[j+1].value && highsIndex[j].value > highsIndex[j-1].value;

                if (isValidHigh) {
                    const risk = (highsIndex[j].value - currentLow + tickSize + stopOrder) * targetRR;
                    const newResult = {
                        value: currentLow - risk,
                        valueSL: highsIndex[j].value + tickSize,
                        risk,
                        index: highsIndex[j].index
                    };

                    // Check if we should replace the last result
                    if (results.length === 0 || newResult.risk > results[results.length - 1].risk) {
                        results.push(newResult);
                    }

                    // Break if we have enough results
                    if (results.length === this.props.numberOfSwings) {
                        break;
                    }
                }
            }
            return results;
        }

        let diffs = bullish ? findLongs() : findShorts();

        let itemss = [];
        let count = 0;
        for (const x of diffs)  {
            itemss.push({
                        tag: 'LineSegments',
                        key: Math.random().toString(36).substring(2, 8),
                        lines: [{
                            tag: 'Line',
                            a: { x: op(du(d.index()), "+", px(30+count*45)), y: du(x.value)},
                            b: { x: du(history.back(x.index).index()), y: du(x.value) },
                        }],
                        lineStyle: { lineWidth: 1, color: this.props.profitTargetLine }
                    },
                    {
                        tag: 'Text',
                        key: Math.random().toString(36).substring(2, 8),
                        text: this.props.pointValue == 1 ? String(x.risk) : "$" + Number(x.risk * this.props.pointValue).toFixed(2),
                        point: {
                            x: op(du(d.index()), "+", px(35+count*45)),
                            y: du(x.value)
                        },
                        style: { fontSize: 12, fill: this.props.profitTargetLine },
                        textAlignment: bullish ? 'rightBelow' : 'rightAbove',
                    })
            if (this.props.showStopLoss) {
                itemss.push({
                        tag: 'LineSegments',
                        key: Math.random().toString(36).substring(2, 8),
                        lines: [{
                            tag: 'Line',
                            a: { x: op(du(d.index()), "+", px(30+count*45)), y: du(x.valueSL)},
                            b: { x: du(history.back(x.index).index()), y: du(x.valueSL) },
                        }],
                        lineStyle: { lineWidth: 1, color: this.props.stopLossLine }
                    })
            }
            if (this.props.showEntryLevel) {
                itemss.push({
                        tag: 'LineSegments',
                        key: Math.random().toString(36).substring(2, 8),
                        lines: [{
                            tag: 'Line',
                            a: { x: op(du(history.back(1).index()), "-", px(10)), y: bullish ? du(history.back(1).high() + stopOrder) : du(history.back(1).low() - stopOrder)},
                            b: { x: op(du(history.back(1).index()), "+", px(10)), y: bullish ? du(history.back(1).high() + stopOrder) : du(history.back(1).low() - stopOrder)},
                        }],
                        lineStyle: { lineWidth: 1, color: this.props.entryLine }
                    })
            }
            count++
        }

        return {
            graphics: d.isLast() && {
                 items: itemss
            }
        }
    }
}


module.exports = {
    name: "autoRewardIndicator",
    description: "autoRewardIndicator",
    calculator: automaticRewardCalc,
    tags: ["autoRewardIndicator"],
    inputType: meta.InputType.BARS,
    params: {
        numberOfSwings: predef.paramSpecs.number(2, 1, 1),
        lookBackBars:predef.paramSpecs.number(25, 1, 1),
        targetRiskRewardRatio: predef.paramSpecs.number(1, .25, 0),
        pointValue: predef.paramSpecs.number(1, 0.05, 0),
        profitTargetLine: predef.paramSpecs.color("#1fb626"),
        stopLossLine: predef.paramSpecs.color("#c90505"),
        entryLine: predef.paramSpecs.color("#3d3e3d"),
        stopOrder: predef.paramSpecs.bool(false),
        showStopLoss: predef.paramSpecs.bool(false),
        showEntryLevel: predef.paramSpecs.bool(false),
    }
};
