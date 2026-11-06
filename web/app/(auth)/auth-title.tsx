/** The card's `<h1>` and the line under it, as the sign-in and sign-up designs set them. */
export function AuthTitle({
	title,
	subtitle,
}: {
	title: string
	subtitle?: string
}) {
	return (
		<div>
			<h1 className="text-display-sm font-bold tracking-display">
				{title}
			</h1>
			{subtitle ? (
				<p className="mt-0.5 text-body text-ink-600">
					{subtitle}
				</p>
			) : null}
		</div>
	)
}
