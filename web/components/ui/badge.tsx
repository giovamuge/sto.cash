import { cn } from "@/lib/cn"
import type {
	EmailConnectionState,
	PaymentStatus,
} from "@/lib/api/types"
import type { BankStatus } from "@/lib/mailboxes/bank-status"

/**
 * Status is never colour alone: a state is an 8px dot with an ink rim followed
 * by its label, so it still reads for anyone who cannot distinguish the fills.
 *
 * The fills follow the domain rather than a traffic-light convention: settled
 * is moss, waiting is honey, anything asking for a person is the review red,
 * and anything closed without settling is grey or ink.
 */
export type StatusTone =
	"paid" | "pending" | "review" | "closed" | "failed"

const DOT_TONE: Record<StatusTone, string> = {
	paid: "bg-moss",
	pending: "bg-honey",
	review: "bg-ember-dot",
	closed: "bg-paper-500",
	failed: "bg-ink",
}

const PAYMENT_TONE: Record<PaymentStatus, StatusTone> = {
	Pending: "pending",
	Paid: "paid",
	Failed: "failed",
	Expired: "closed",
	NeedsReview: "review",
}

const CONNECTION_TONE: Record<EmailConnectionState, StatusTone> = {
	Pending: "pending",
	Connected: "paid",
	Disconnected: "closed",
}

const BANK_TONE: Record<BankStatus, StatusTone> = {
	setup: "pending",
	waiting: "pending",
	receiving: "paid",
	disconnected: "closed",
}

/** The dot alone, for a row that prints its label elsewhere. */
export function StatusDot({
	tone,
	className,
}: {
	tone: StatusTone
	className?: string
}) {
	return (
		<span
			aria-hidden="true"
			className={cn(
				"inline-block h-2 w-2 shrink-0 rounded-full border-1.5 border-ink",
				DOT_TONE[tone],
				className,
			)}
		/>
	)
}

/** A dot and a label: how every state in the console is written. */
export function StatusLabel({
	tone,
	children,
	className,
}: {
	tone: StatusTone
	children: React.ReactNode
	className?: string
}) {
	return (
		<span
			className={cn(
				"inline-flex items-center gap-1.5 whitespace-nowrap text-meta font-bold text-ink",
				className,
			)}
		>
			<StatusDot tone={tone} />
			{children}
		</span>
	)
}

/** A small bordered pill for a count or a plain tag; colour comes from the caller. */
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
				"inline-block whitespace-nowrap rounded-full border-2 border-ink px-2.5 py-0.5 text-meta font-bold",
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
		<StatusLabel tone={PAYMENT_TONE[status]}>{label}</StatusLabel>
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
		<StatusLabel tone={CONNECTION_TONE[state]}>
			{label}
		</StatusLabel>
	)
}

export function BankStatusBadge({
	status,
	label,
}: {
	status: BankStatus
	label: string
}) {
	return <StatusLabel tone={BANK_TONE[status]}>{label}</StatusLabel>
}
