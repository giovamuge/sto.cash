import { cn } from "@/lib/cn"
import type {
	EmailConnectionState,
	PaymentStatus,
} from "@/lib/api/types"

/**
 * Status is never colour alone: each badge also carries its own text, so it
 * still reads for anyone who cannot distinguish the fills.
 *
 * The fills follow the domain rather than a traffic-light convention: settled
 * is moss, waiting is plain paper, anything asking for a person is ember, and
 * anything closed without settling is ink.
 */
const PAYMENT_TONE: Record<PaymentStatus, string> = {
	Pending: "bg-paper-50 text-ink",
	Paid: "bg-moss text-paper-50",
	Failed: "bg-ember-600 text-paper-50",
	Expired: "bg-ink text-paper-100",
	NeedsReview: "bg-ember-600 text-paper-50",
}

const CONNECTION_TONE: Record<EmailConnectionState, string> = {
	Pending: "bg-paper-50 text-ink",
	Connected: "bg-moss text-paper-50",
	Disconnected: "bg-ink text-paper-100",
}

export function Badge({
	children,
	className,
}: {
	children: React.ReactNode
	className?: string
}) {
	return (
		<span
			className={cn(
				"inline-block whitespace-nowrap rounded-full border-2 border-ink px-2 py-0.5 text-[9px] font-bold tracking-[0.02em]",
				className,
			)}
		>
			{children}
		</span>
	)
}

export function PaymentStatusBadge({
	status,
	label,
}: {
	status: PaymentStatus
	label: string
}) {
	return (
		<Badge className={PAYMENT_TONE[status]}>
			{label.toUpperCase()}
		</Badge>
	)
}

export function ConnectionStateBadge({
	state,
	label,
}: {
	state: EmailConnectionState
	label: string
}) {
	return (
		<Badge
			className={cn(
				"px-2.5 py-[3px] text-[10px]",
				CONNECTION_TONE[state],
			)}
		>
			{label.toUpperCase()}
		</Badge>
	)
}

/** The small chip naming a source inside an account row. */
export function SourceChip({
	name,
	state,
	label,
}: {
	name: string
	state: EmailConnectionState
	label: string
}) {
	return (
		<span className="inline-flex items-center gap-1.5 rounded-full border-2 border-ink bg-paper-50 px-2.5 py-1 text-[11px] font-bold">
			{name}
			<span
				className={cn(
					"rounded-full px-1.5 py-px text-[9px]",
					CONNECTION_TONE[state],
				)}
			>
				{label.toUpperCase()}
			</span>
		</span>
	)
}
