"use client"

import { useRef, useState, useTransition } from "react"
import { useTranslations } from "next-intl"

import {
	removeAvatarAction,
	uploadAvatarAction,
} from "@/app/(app)/link/actions"

const SIZE = 512

/**
 * The photo on the public page. Scaled down in the browser to 512 px and
 * re-encoded as JPEG before it leaves, so a phone camera's 5 MB original
 * never travels — the same as the app does.
 */
export function AvatarField({
	hasAvatar,
	name,
}: {
	hasAvatar: boolean
	name: string
}) {
	const t = useTranslations("link.avatar")
	const messages = useTranslations()
	const input = useRef<HTMLInputElement>(null)
	const [error, setError] = useState<string | null>(null)
	const [pending, start] = useTransition()
	// The picture keeps one URL, so a new one is told apart by a counter: the
	// browser would otherwise keep showing the old bytes.
	const [version, setVersion] = useState(0)

	async function choose(file: File) {
		setError(null)
		const scaled = await scale(file)
		if (!scaled) {
			setError(t("invalid"))
			return
		}

		const form = new FormData()
		form.set(
			"avatar",
			new File([scaled], "avatar.jpg", { type: "image/jpeg" }),
		)
		start(async () => {
			const result = await uploadAvatarAction(form)
			if (result.error) {
				setError(messages(result.error))
			} else {
				setVersion((current) => current + 1)
			}
		})
	}

	function remove() {
		setError(null)
		start(async () => {
			const result = await removeAvatarAction()
			if (result.error) {
				setError(messages(result.error))
			}
		})
	}

	return (
		<div className="flex items-center gap-4">
			{hasAvatar ? (
				// eslint-disable-next-line @next/next/no-img-element -- the owner's own upload, already scaled to 512 px
				<img
					src={`/link/avatar?v=${version}`}
					alt=""
					className="h-16 w-16 shrink-0 rounded-full border-3 border-ink object-cover"
				/>
			) : (
				<span className="flex h-16 w-16 shrink-0 items-center justify-center rounded-full border-3 border-ink bg-ember text-xl font-bold text-white">
					{name.trim().charAt(0).toUpperCase()}
				</span>
			)}
			<div className="flex flex-col items-start gap-1">
				<span className="micro-label">{t("title")}</span>
				<div className="flex gap-3 text-sm font-bold">
					<button
						type="button"
						disabled={pending}
						className="text-ember underline-offset-2 hover:underline disabled:opacity-50"
						onClick={() => input.current?.click()}
					>
						{hasAvatar ? t("change") : t("add")}
					</button>
					{hasAvatar ? (
						<button
							type="button"
							disabled={pending}
							className="text-ink-700 underline-offset-2 hover:underline disabled:opacity-50"
							onClick={remove}
						>
							{t("remove")}
						</button>
					) : null}
				</div>
				{error ? (
					<p
						role="alert"
						className="text-xs font-bold text-ember-600"
					>
						{error}
					</p>
				) : null}
			</div>
			<input
				ref={input}
				type="file"
				accept="image/jpeg,image/png"
				className="hidden"
				onChange={(event) => {
					const file = event.target.files?.[0]
					event.target.value = ""
					if (file) {
						void choose(file)
					}
				}}
			/>
		</div>
	)
}

/** Centre-cropped to a square, at most 512 px a side, as JPEG. Null if it is not an image. */
async function scale(file: File): Promise<Blob | null> {
	let bitmap: ImageBitmap
	try {
		bitmap = await createImageBitmap(file)
	} catch {
		return null
	}

	const side = Math.min(bitmap.width, bitmap.height)
	const target = Math.min(SIZE, side)
	const canvas = document.createElement("canvas")
	canvas.width = target
	canvas.height = target
	const context = canvas.getContext("2d")
	if (!context) {
		return null
	}
	context.drawImage(
		bitmap,
		(bitmap.width - side) / 2,
		(bitmap.height - side) / 2,
		side,
		side,
		0,
		0,
		target,
		target,
	)
	bitmap.close()

	return new Promise((resolve) =>
		canvas.toBlob((blob) => resolve(blob), "image/jpeg", 0.85),
	)
}
