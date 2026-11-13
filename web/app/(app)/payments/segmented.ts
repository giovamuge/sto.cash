import { cn } from "@/lib/cn"

/**
 * The design's segmented control, as classes: a track with a 2px ink rule and
 * segments that are transparent until chosen, when they turn white with a
 * hairline ring. The element differs by use (a link for a filter, a label
 * around a radio), so this is a class pair rather than a component.
 */
export const SEGMENT_TRACK =
	"inline-flex flex-wrap gap-0.5 rounded-tile border-2 border-ink bg-paper-200 p-0.5"

export function segmentClasses(
	selected: boolean,
	className?: string,
) {
	return cn(
		"rounded-row px-2.5 py-1 text-meta font-semibold no-underline hover:text-ink",
		selected && "bg-paper-50 shadow-ring",
		className,
	)
}
