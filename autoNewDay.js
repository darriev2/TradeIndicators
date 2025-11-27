const meta = require("./tools/meta");
const predef = require("./tools/predef");
const {px, du, op} = require('./tools/graphics')

class automaticNewDay {
    map(d, i, history) {
        if (history.back(100) === undefined) {
            return;
        }
        const dateString = d.date;
        const date = new Date(dateString);

        // Extract hours and minutes
        // const hours = date.getUTCHours();
        // const minutes = date.getUTCMinutes();

        const etDate = new Date(date.toLocaleString("en-US", { timeZone: "America/New_York" }));

        // Extract hours and minutes
        const hours = etDate.getHours();
        const minutes = etDate.getMinutes();
        const seconds = etDate.getSeconds();

        // Check if the time is 22:00
        const is2200 = hours === 18 && minutes === 0 && seconds === 0;

        if (!is2200) {
            return;
        }; // Output: false
        console.log(d)

        return {
            graphics: {
                 items: [{
                        tag: 'LineSegments',
                        key: Math.random().toString(36).substring(2, 8),
                        lines: [{
                            tag: 'Line',
                            a: { x: du(d.index()), y: op(du(d.value()), "-", px(1500))},
                            b: { x: du(d.index()), y: op(du(d.value()), "+", px(1500)) },
                        }],
                        lineStyle: { lineWidth: 1, color: this.props.profitTargetLine, lineStyle: "FourFour" }
                    }]
            }
        }
    }
}


module.exports = {
    name: "automaticNewDay",
    description: "automaticNewDay",
    calculator: automaticNewDay,
    tags: ["automaticNewDay"],
    inputType: meta.InputType.BARS,
    params: {
        profitTargetLine: predef.paramSpecs.color("#000000"),
    }
};
