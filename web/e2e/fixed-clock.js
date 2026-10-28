// Preloaded into the Next server (NODE_OPTIONS=--require) so "2 hours ago" and
// every formatted date render the same on every run. The clock still ticks,
// from FIXED_NOW, so nothing waiting on elapsed time stalls.
const fixed = Date.parse(
	process.env.FIXED_NOW ?? "2026-10-20T10:00:00Z",
)
const RealDate = Date
const offset = fixed - RealDate.now()

class ShiftedDate extends RealDate {
	constructor(...args) {
		if (args.length === 0) {
			super(RealDate.now() + offset)
		} else {
			super(...args)
		}
	}

	static now() {
		return RealDate.now() + offset
	}
}

globalThis.Date = ShiftedDate
