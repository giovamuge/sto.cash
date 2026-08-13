import { cn } from "@/lib/cn"
import type {
	EmailConnectionState,
	PaymentStatus,
} from "@/lib/api/types"

/**
 * Status is never colour alone: each badge also carries its own text, so it
 * still reads for anyone who cannot distinguish the fills.
 */
const PAYMENT_TONE: Record<PaymentStatus, string> = {
	Pending: "bg-golden-bell-200",
	Paid: "bg-green-300",
	Failed: "bg-red-300",
	Expired: "bg-neutral-200",
	NeedsReview: "bg-orange-300",
}

const CONNECTION_TONE: Record<EmailConnectionState, string> = {
	Pending: "bg-golden-bell-200",
	Connected: "bg-green-300",
	Disconnected: "bg-neutral-200",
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
				"inline-block border-2 border-black px-2 py-0.5 text-xs font-bold",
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
	return <Badge className={PAYMENT_TONE[status]}>{label}</Badge>
}

export function ConnectionStateBadge({
	state,
	label,
}: {
	state: EmailConnectionState
	label: string
}) {
	return <Badge className={CONNECTION_TONE[state]}>{label}</Badge>
}
