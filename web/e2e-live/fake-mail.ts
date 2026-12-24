import { createServer } from "node:net"

type Mail = { to: string; text: string }

/**
 * A mail server that accepts everything and delivers nothing: what the worker
 * would have sent, to whom, readable by the test.
 */
export function startFakeMail() {
	const mails: Mail[] = []
	const server = createServer((socket) => {
		let to = ""
		let data: string[] | null = null
		let rest = ""
		const say = (line: string) => socket.write(`${line}\r\n`)
		say("220 fake")
		// The client may hang up as soon as it has said goodbye.
		socket.on("error", () => socket.destroy())
		socket.on("data", (chunk) => {
			const lines = (rest + chunk.toString("utf8")).split(
				"\r\n",
			)
			rest = lines.pop()!
			for (const line of lines) {
				if (data) {
					if (line !== ".") {
						data.push(line)
						continue
					}
					mails.push({ to, text: bodyOf(data) })
					data = null
					say("250 ok")
				} else if (/^EHLO/i.test(line)) {
					say("250-fake")
					say("250 AUTH PLAIN")
				} else if (/^AUTH/i.test(line)) {
					say("235 ok")
				} else if (/^RCPT/i.test(line)) {
					to = line.match(/<(.*)>/)![1]!
					say("250 ok")
				} else if (/^DATA/i.test(line)) {
					data = []
					say("354 go on")
				} else {
					say(/^QUIT/i.test(line) ? "221 bye" : "250 ok")
				}
			}
		})
	})
	server.listen(Number(process.env.LIVE_MAIL_PORT), "127.0.0.1")
	return { mails, server }
}

/** The text of a one-part message, whichever way it was encoded. */
function bodyOf(lines: string[]) {
	const gap = lines.indexOf("")
	const head = lines.slice(0, gap).join("\n")
	const body = lines.slice(gap + 1)
	if (/^content-transfer-encoding: base64/im.test(head)) {
		return Buffer.from(body.join(""), "base64").toString("utf8")
	}
	return /^content-transfer-encoding: quoted/im.test(head)
		? body.join("\n").replace(/=\n/g, "")
		: body.join("\n")
}
