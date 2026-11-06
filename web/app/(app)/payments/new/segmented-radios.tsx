"use client"

import {
	SEGMENT_TRACK,
	segmentClasses,
} from "@/app/(app)/payments/segmented"

/**
 * A choice among a few siblings, drawn as the design's segmented control but
 * built on real radios, so the arrow keys, the form value and the screen
 * reader all work without a line of script.
 */
export function SegmentedRadios<T extends string>({
	name,
	legend,
	options,
	value,
	onChange,
}: {
	name: string
	legend: string
	options: readonly { value: T; label: string }[]
	value: T
	onChange: (value: T) => void
}) {
	return (
		<fieldset className="flex flex-wrap items-center gap-x-3 gap-y-1.5">
			<legend className="micro-label mb-1.5 float-left mr-3 sm:mb-0">
				{legend}
			</legend>
			<div className={SEGMENT_TRACK}>
				{options.map((option) => (
					<label
						key={option.value}
						className={segmentClasses(
							value === option.value,
							"cursor-pointer has-[:focus-visible]:ring-3 has-[:focus-visible]:ring-focus",
						)}
					>
						<input
							type="radio"
							name={name}
							value={option.value}
							checked={value === option.value}
							onChange={() => onChange(option.value)}
							className="sr-only"
						/>
						{option.label}
					</label>
				))}
			</div>
		</fieldset>
	)
}
