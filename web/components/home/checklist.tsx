import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { Panel } from "@/app/(app)/payments/panel"
import { resendVerificationAction } from "@/app/(auth)/actions"
import { SubmitButton } from "@/components/submit-button"
import { textActionClasses } from "@/components/ui/form-rows"
import { RowIcon } from "@/components/ui/section-parts"
import type { Todo, TodoId } from "@/lib/home/todo"

const MARK: Record<
	TodoId,
	{ glyph: string; tone: "honey" | "moss" | "violet" | "tangerine" }
> = {
	verifyEmail: { glyph: "@", tone: "honey" },
	account: { glyph: "+", tone: "moss" },
	mailbox: { glyph: "@", tone: "violet" },
	recognition: { glyph: "↻", tone: "tangerine" },
	link: { glyph: "/", tone: "honey" },
}

/**
 * What the owner has not set up yet, one row per missing thing, each with the
 * place it is fixed. The caller renders it only when something is missing.
 */
export async function Checklist({ todo }: { todo: Todo }) {
	const t = await getTranslations("home")

	return (
		<Panel labelledBy="todo-title">
			<div className="flex flex-wrap items-center justify-between gap-2.5 py-3">
				<h2 id="todo-title" className="text-title font-bold">
					{t("todoTitle")}
				</h2>
				<span className="text-meta font-bold text-ink-600">
					{t("todoProgress", {
						done: todo.done,
						total: todo.total,
					})}
				</span>
			</div>
			<ul>
				{todo.missing.map((item) => {
					const mark = MARK[item.id]
					return (
						<li
							key={item.id}
							className="grid grid-cols-[34px_minmax(0,1fr)_auto] items-center gap-3 border-t-1.5 border-paper-300 py-2.5"
						>
							<RowIcon tone={mark.tone}>
								{mark.glyph}
							</RowIcon>
							<div className="min-w-0">
								<div className="text-lead font-bold">
									{t(`todo.${item.id}.title`, {
										count: item.count,
									})}
								</div>
								<div className="text-meta text-ink-600">
									{t(
										item.resume
											? "todo.mailbox.resumeHint"
											: `todo.${item.id}.hint`,
									)}
								</div>
							</div>
							{item.href ? (
								<Link
									href={item.href}
									className={textActionClasses}
								>
									{t(
										item.resume
											? "todo.mailbox.resume"
											: `todo.${item.id}.action`,
									)}{" "}
									›
								</Link>
							) : (
								<form
									action={resendVerificationAction}
								>
									<SubmitButton
										variant="ghost"
										size="xs"
										className="text-meta"
									>
										{t("todo.verifyEmail.action")}{" "}
										›
									</SubmitButton>
								</form>
							)}
						</li>
					)
				})}
			</ul>
		</Panel>
	)
}
