import type { ReactNode } from "react"
import { getTranslations } from "next-intl/server"

import { cn } from "@/lib/cn"
import type { ConnectStep } from "@/lib/mailboxes/resolve-step"

/** One step of the flow: its number and title, and what it asks when active. */
export async function StepRow({
	name,
	index,
	done,
	active,
	last,
	children,
}: {
	name: ConnectStep
	index: number
	done: boolean
	active: boolean
	last: boolean
	/** The step itself, shown only while it is the active one. */
	children: ReactNode
}) {
	const t = await getTranslations("connect")

	return (
		<li
			aria-current={active ? "step" : undefined}
			className={cn(
				"flex gap-3.5 pb-1 pt-4",
				!last && "border-b-1.5 border-paper-300",
			)}
		>
			<span
				aria-hidden="true"
				className={cn(
					"flex h-7.5 w-7.5 shrink-0 items-center justify-center rounded-full border-2 border-ink text-meta font-bold",
					done && "bg-moss",
					active && "bg-honey",
					!done && !active && "bg-paper-50",
				)}
			>
				{done ? "✓" : index + 1}
			</span>
			<div className="min-w-0 flex-1 pb-3.5">
				<h2
					className={cn(
						"text-title font-bold",
						!active && "text-ink-600",
					)}
				>
					{active
						? t(`steps.${name}.title`)
						: t(`steps.${name}.label`)}
				</h2>
				{active ? (
					<p className="text-meta text-ink-600">
						{t(`steps.${name}.subtitle`)}
					</p>
				) : null}
				{active ? (
					<div className="mt-3">{children}</div>
				) : null}
			</div>
		</li>
	)
}
