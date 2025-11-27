const predef = require('./tools/predef');
const { du, op } = require("./tools/graphics");

const LongShortTool = {
    init() {
        return { mode: 'none' };
    },

    update() {
        return { mode: 'none' };
    },

    render({ anchors, props, state }) {
        if (anchors.length < 2) {
            return { items: [], state };
        }

        const [anchor0, anchor1] = anchors;
        const { targetRiskRewardRatio, showLines, showRisk, showValues, profitColor, lossColor, neutralColor } = props;

        const a02ydistance = anchor1.y.value - anchor0.y.value;
        const profitTarget = a02ydistance * targetRiskRewardRatio;
        const yOffset = op(anchor0.y, "+", du(profitTarget))

        // Base Lines
        const items = [{
            tag: 'LineSegments',
            key: 'centreLine',
            lines: [{
                tag: 'Line',
                a: anchor0,
                b: { x: anchor1.x, y: anchor0.y },
            }],
            lineStyle: { lineWidth: 1, color: neutralColor }
        },
        {
           tag: 'LineSegments',
            key: 'lossLine',
            lines: [{
                tag: 'Line',
                a: { x: anchor0.x, y: anchor1.y },
                b: anchor1,
            }],
            lineStyle: { lineWidth: 1, color: lossColor } 
        },
        {
            tag: 'LineSegments',
            key: 'profitLine',
            lines: [{
                tag: 'Line',
                a: { x: anchor0.x, y: yOffset},
                b: { x: anchor1.x, y: yOffset },
            }],
            lineStyle: { lineWidth: 1, color: profitColor }
        }];

        if (showRisk) {
            items.push({
                tag: 'Text',
                key: 'riskLabel',
                point: { x: anchor0.x, y: anchor1.y },
                text: String(Math.abs(a02ydistance)),
                style: { fontSize: 12, fill: lossColor },
                textAlignment: 'leftMiddle',
            });
        }

        if (showValues) {
            items.push(
                {
                    tag: 'Text',
                    key: 'LossLabel',
                    point: { 
                        x: anchor1.x, 
                        y: anchor1.y
                    },
                    text: String(anchor1.y.value),
                    style: { fontSize: 12, fill: lossColor },
                    textAlignment: 'rightMiddle',
                },
                {
                    tag: 'Text',
                    key: 'RRLabel',
                    point: { x: anchor1.x, y: anchor0.y },
                    text: String(anchor0.y.value),
                    style: { fontSize: 12, fill: neutralColor },
                    textAlignment: 'rightMiddle',
                }
            );
        }

        return {
            items,
            state: state.mode === 'none' ? state : this.update()
        };
    },

    anchorRestraints({ anchors }) {
        return [
            {},
            anchors[1] ? { x: [anchors[0].x.value, anchors[0].x.value + 10000] } : {}
        ];
    },

    anchorStyles({ props }) {
        return [{ color: props.neutralColor }, { color: props.lossColor }];
    }
};

module.exports = {
    name: "RRv6",
    drawing: LongShortTool,
    description: "RRv6",
    params: {
        profitColor: predef.paramSpecs.color('#0d0'),
        lossColor: predef.paramSpecs.color('#d00'),
        neutralColor: predef.paramSpecs.color('#999'),
        showValues: predef.paramSpecs.bool(true),
        showRisk: predef.paramSpecs.bool(true),
        targetRiskRewardRatio: predef.paramSpecs.number(1, .25, 0)
    },
    minN: 2,
    maxN: 2
};