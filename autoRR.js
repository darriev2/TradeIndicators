const meta = require("./tools/meta");
const predef = require("./tools/predef");

class p2fDeadSimpleReversal {
    map(d, i, history) {
        if (history.back(100) === undefined) {
            return;
        }

        // const termLength = this.props.longTerm;
        const tickSize = this.contractInfo.tickSize;
        const bullish = history.back(1).value() > (history.back(1).high() + history.back(1).low()) / 2;


        const findDiffsLong = (j, results) => {
            if (j > 50) {
                return [undefined, undefined];
            }
            if (results.length == 2) {
                if (results[0] == results[1]) {
                    results.pop()
                    return findDiffsLong(j, results)
                }
                if (results[0] > results[1]) {
                    return [results[0], undefined]
                }
                return results
            }
            const currentLow = history.back(j).low();
            const currentHigh = history.back(j).high();
            const prevLow = history.back(j + 1).low();

            if ( j === 1) {
                if (currentLow <= prevLow) {
                    results.push((currentHigh - currentLow) * this.props.targetRiskRewardRatio + tickSize + currentHigh)

                }
            } else {
                const nextLow = history.back(j - 1).low();
                if (nextLow >= currentLow && prevLow >= currentLow) {
                    results.push((history.back(1).high() - currentLow) * this.props.targetRiskRewardRatio + tickSize + history.back(1).high())
                }
            }
            return findDiffsLong(j + 1, results)
        }

        const findDiffsShort = (j, results) => {
            if (j > 50) {
                return [undefined, undefined];
            }
            if (results.length == 2) {
                if (results[0] == results[1]) {
                    results.pop()
                    return findDiffsLong(j, results)
                }
                if (results[0] < results[1]) {
                    return [results[0], undefined]
                }
                return results
            }
            const currentLow = history.back(j).low();
            const currentHigh = history.back(j).high();
            const prevHigh = history.back(j + 1).high();

            if ( j === 1) {
                if (currentHigh >= prevHigh) {
                    results.push(currentLow - (currentHigh - currentLow) * this.props.targetRiskRewardRatio - tickSize)
                }
            } else {
                const nextHigh = history.back(j - 1).high();
                if (nextHigh <= currentHigh && prevHigh <= currentHigh) {
                    results.push(history.back(1).low() - (currentHigh - history.back(1).low()) * this.props.targetRiskRewardRatio - tickSize)
                }
            }
            return findDiffsShort(j + 1, results)
        }

        let diffs = bullish ? findDiffsLong(1, []) : findDiffsShort(1, [])

        return {shortDiff: diffs[0],
                longDiff: diffs[1]}
    }
}


module.exports = {
    name: "autoRR",
    description: "autoRR",
    calculator: p2fDeadSimpleReversal,
    tags: ["autoRR"],
    inputType: meta.InputType.BARS,
    params: {
        //longTerm: predef.paramSpecs.period(10),
        targetRiskRewardRatio: predef.paramSpecs.number(1, .25, 0)
    },
    plots: {
        shortDiff: { title: "shortDiff" },
        longDiff: { title: "longDiff" },
    },
     plotter: [
        predef.plotters.singleline("shortDiff"),
        predef.plotters.singleline("longDiff"),
    ],
    schemeStyles: {
        light: {
            shortDiff: predef.styles.plot({
                color: "#ff7e33"
            }),
            longDiff: predef.styles.plot({
                color: "#f7a474"
            })
        }
    },
};
