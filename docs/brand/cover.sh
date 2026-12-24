#!/usr/bin/env bash
# Renders cover.html to cover.png, with the browser the web tests use.
set -euo pipefail
cd "$(dirname "$0")/../../web"
node -e '
const { chromium } = require("@playwright/test")
const here = require("node:path").resolve("../docs/brand")
;(async () => {
	// Without the flag the browser refuses the fonts of a local file.
	const browser = await chromium.launch({ args: ["--allow-file-access-from-files"] })
	const page = await browser.newPage({ viewport: { width: 1280, height: 640 } })
	await page.goto(`file://${here}/cover.html`)
	await page.evaluate(() => document.fonts.ready)
	await page.screenshot({ path: `${here}/cover.png` })
	await browser.close()
})()'
