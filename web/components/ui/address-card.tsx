import { CopyButton } from "@/components/copy-button"
import { cn } from "@/lib/cn"

/**
 * The forwarding address as the thing a page is about: big, in the monospace
 * face, with its copy button beside it. `accessibleLabel` names what is
 * copied, so several copy buttons on one page do not all read "Copy".
 */
export function AddressCard({
	value,
	copy,
	copied,
	accessibleLabel,
	className,
}: {
	value: string
	copy: string
	copied: string
	accessibleLabel?: string
	className?: string
}) {
	return (
		<div
			className={cn(
				"flex flex-wrap items-center gap-x-4 gap-y-3 rounded-tile border-2 border-ink bg-paper-100 p-4",
				className,
			)}
		>
			<code className="min-w-0 flex-1 basis-60 break-all font-mono text-display-xs font-bold tracking-title">
				{value}
			</code>
			<CopyButton
				value={value}
				label={copy}
				copiedLabel={copied}
				accessibleLabel={accessibleLabel}
				variant="honey"
				size="sm"
			/>
		</div>
	)
}
