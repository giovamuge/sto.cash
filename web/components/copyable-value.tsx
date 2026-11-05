import { CopyButton } from "@/components/copy-button"
import { cn } from "@/lib/cn"

/**
 * A value to be copied by hand or by button — an address, a code, a marker —
 * in the monospace face, with its Copy button beside it.
 *
 * - `chip`: inline, shrink-wrapped to the value;
 * - `row`: a tinted bar across the column, for the value a step is about;
 * - `plain`: no frame, for a value that already sits in a panel of its own.
 *
 * `accessibleLabel` names what is copied ("Copy forwarding address"), so
 * several of these on one page do not all read "Copy".
 */
const VARIANTS = {
	chip: {
		Box: "span",
		box: "inline-flex max-w-full items-center gap-2 rounded-tile border-2 border-ink bg-paper-200 px-2 py-1",
		code: "min-w-0 break-all font-mono text-xs font-bold",
	},
	row: {
		Box: "div",
		box: "flex flex-wrap items-center gap-2 rounded-tile border-2 border-ink bg-paper-200 p-2.5",
		code: "min-w-0 flex-1 break-all font-mono text-body font-bold",
	},
	plain: {
		Box: "div",
		box: "flex flex-wrap items-center gap-2",
		code: "min-w-0 flex-1 break-all font-mono text-sm font-bold",
	},
} as const

export function CopyableValue({
	value,
	copy,
	copied,
	accessibleLabel,
	variant = "chip",
	className,
}: {
	value: string
	/** The button's words: "Copy" and its confirmation. */
	copy: string
	copied: string
	accessibleLabel?: string
	variant?: keyof typeof VARIANTS
	className?: string
}) {
	const { Box, box, code } = VARIANTS[variant]

	return (
		<Box className={cn(box, className)}>
			<code className={code}>{value}</code>
			<CopyButton
				value={value}
				label={copy}
				copiedLabel={copied}
				accessibleLabel={accessibleLabel}
				size="xs"
			/>
		</Box>
	)
}
